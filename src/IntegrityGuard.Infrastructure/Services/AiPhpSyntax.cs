using Devsense.PHP.Errors;
using Devsense.PHP.Syntax;
using Devsense.PHP.Syntax.Ast;
using Devsense.PHP.Text;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiPhpSyntax
{
    private sealed class Errors : IErrorSink<Span>
    {
        public bool Failed { get; private set; }
        public int Position { get; private set; }
        public void Error(Span span, ErrorInfo info, params string[] args) { if(!Failed)Position=span.Start;Failed=true; }
    }
    public static SourceUnit Parse(string code)
    {
        var errors = new Errors();
        var unit = CodeSourceUnit.ParseCode(code, "approved.php", errors: errors);
        if (errors.Failed || unit.Ast == null)
        {
            var position=Math.Clamp(errors.Position,0,code.Length);var prefix=code[..position];
            var line=1+prefix.Count(c=>c=='\n');var column=position-(prefix.LastIndexOf('\n')+1)+1;
            throw new InvalidDataException($"PHP syntax could not be parsed at excerpt-relative line {line}, column {column}.");
        }
        return unit;
    }

    public sealed class Facts : TreeVisitor
    {
        public List<DirectFcnCall> Calls { get; } = [];
        public List<ValueAssignEx> Assignments { get; } = [];
        public HashSet<string> Variables { get; } = [];
        public override void VisitDirectFcnCall(DirectFcnCall x) { Calls.Add(x); base.VisitDirectFcnCall(x); }
        public override void VisitDirectVarUse(DirectVarUse x) { Variables.Add(x.VarName.Value); base.VisitDirectVarUse(x); }
        public override void VisitValueAssignEx(ValueAssignEx x) { Assignments.Add(x); base.VisitValueAssignEx(x); }
    }
    public static Facts Read(SourceUnit source) { var facts = new Facts(); facts.VisitElement(source.Ast); return facts; }
    private sealed class SemanticText : TreeVisitor
    {
        public System.Text.StringBuilder Text {get;}=new();
        public override void VisitElement(ILangElement element)
        {
            if(element==null){Text.Append("null");return;}
            if(element is EncapsedExpression){base.VisitElement(element);return;}
            Text.Append(element is Expression expression?expression.Operation.ToString():element.GetType().Name).Append('[');
            Text.Append(element switch {
                StringLiteral s=>System.Text.Json.JsonSerializer.Serialize(s.Value),
                DirectVarUse v=>v.VarName.Value,
                DirectFcnCall c=>c.SimpleName.Value,
                LongIntLiteral n=>n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                DoubleLiteral n=>n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                BoolLiteral b=>b.Value.ToString(), _=>""
            });
            base.VisitElement(element);Text.Append(']');
        }
    }
    public static string Canonical(SourceUnit source){var visitor=new SemanticText();visitor.VisitElement(source.Ast);return visitor.Text.ToString();}
    private static string? Variable(Expression? expression) => expression is DirectVarUse { IsMemberOf: null } variable ? variable.VarName.Value : null;
    private static StringLiteral? Literal(Expression expression) => expression is EncapsedExpression wrapped ? Literal(wrapped.Expression) : expression as StringLiteral;
    private static bool Call(DirectFcnCall call, string name, string? receiver = null) =>
        call.SimpleName.Value.Equals(name, StringComparison.OrdinalIgnoreCase)
        && (receiver == null ? call.IsMemberOf == null : Variable(call.IsMemberOf) == receiver);
    private static Expression[] Args(DirectFcnCall call) => call.CallSignature.Parameters.Select(p => p.Expression).ToArray();

    // Only a single, straight-line prepared/bind/execute sequence is recognized.
    // This establishes the shown query's parameter binding, not global safety.
    public static bool HasBoundQuery(SourceUnit source)
    {
        var statements = source.Ast.Statements;
        var flow = statements.Select(EffectiveExpression).ToArray();
        var expressions = flow.Select(f=>f.Expression).ToArray();
        var facts = Read(source);
        if (facts.Calls.Any(c => Call(c,"mysqli_query") || Call(c,"mysqli_multi_query")
            || c.IsMemberOf!=null && c.SimpleName.Value.ToLowerInvariant() is "query" or "multi_query" or "real_query" or "exec")) return false;
        for (var i = 0; i + 2 < expressions.Length; i++)
        {
            if (expressions[i] is not ValueAssignEx { LValue: DirectVarUse stmt, RValue: DirectFcnCall prepare }
                || stmt.IsMemberOf!=null || Variable(prepare.IsMemberOf)==null || !prepare.SimpleName.Value.Equals("prepare",StringComparison.OrdinalIgnoreCase)
                || Args(prepare) is not [var query]) continue;
            StringLiteral? sql = Literal(query);
            if (sql == null && Variable(query) is { } queryName)
                sql = i>0 && expressions[i-1] is ValueAssignEx assignment && Variable(assignment.LValue)==queryName ? Literal(assignment.RValue) : null;
            if (sql == null || !sql.Value.Contains('?')) continue;
            var next=i+1;
            if(next<expressions.Length && flow[next].GuardedVariable==stmt.VarName.Value) next++;
            if(next+1>=expressions.Length || expressions[next] is not DirectFcnCall bind || !Call(bind,"bind_param",stmt.VarName.Value)
                || expressions[next+1] is not DirectFcnCall execute || !Call(execute,"execute",stmt.VarName.Value)) continue;
            var args = Args(bind);
            if (args.Length < 2 || Literal(args[0]) is not { } types || types.Value.Length != args.Length-1 || types.Value.Any(c=>!"sidb".Contains(c))
                || sql.Value.Count(c=>c=='?') != args.Length-1 || args.Skip(1).Any(a=>Variable(a)==null)) continue;
            return true;
        }
        return false;
    }

    // A recognized throw-only guard cannot mutate the statement or skip binding
    // and continue. Unknown control flow breaks the recognized straight-line chain.
    private static (Expression? Expression,string? GuardedVariable) EffectiveExpression(Statement statement)
    {
        if(statement is ExpressionStmt expression) return (expression.Expression,null);
        if(statement is not IfStmt conditional || conditional.Conditions.Else!=null
            || conditional.Conditions.Statement is not BlockStmt {Statements:[ExpressionStmt {Expression:ThrowEx}]} ) return (null,null);
        if(conditional.Conditions.Condition is UnaryEx {Expr:DirectFcnCall execute} unary
            && unary.Operation.ToString()=="LogicNegation") return (execute,null);
        if(conditional.Conditions.Condition is BinaryEx binary && binary.Operation.ToString() is "Identical" or "Equal"
            && binary.LeftExpr is DirectVarUse guardVariable && binary.RightExpr is BoolLiteral {Value:false}) return (null,guardVariable.VarName.Value);
        return (null,null);
    }

    public static bool HasConstructedSqlWithoutExecution(SourceUnit source)
    {
        var facts=Read(source);
        if(facts.Calls.Any(c=>c.SimpleName.Value.ToLowerInvariant() is "prepare" or "query" or "exec" or "execute" or "mysqli_query" or "mysqli_prepare" or "mysqli_stmt_execute" or "pg_query" or "sqlite_query"))return false;
        return facts.Assignments.Any(a=>
        {
            var parts=new List<(string? Text,string? Variable)>();
            return Parts(a.RValue,parts) && parts.Any(p=>p.Variable!=null)
                && parts.Any(p=>p.Text!=null && Regex.IsMatch(p.Text,@"\b(?:SELECT|INSERT|UPDATE|DELETE)\b",RegexOptions.IgnoreCase));
        });
    }

    public static string? ParameterizedProposal(string code)
    {
        var source = Parse(code);
        var statements = source.Ast.Statements;
        var facts = Read(source);
        if (facts.Calls.Count(c=>Call(c,"mysqli_query")) != 1) return null;
        for (var i = 0; i+1 < statements.Length; i++)
        {
            if (statements[i] is not ExpressionStmt { Expression: ValueAssignEx { LValue: DirectVarUse queryVariable } queryAssignment } queryStatement
                || queryVariable.IsMemberOf != null
                || statements[i+1] is not ExpressionStmt { Expression: ValueAssignEx { LValue: DirectVarUse resultVariable, RValue: DirectFcnCall queryCall } } resultStatement
                || resultVariable.IsMemberOf != null || !Call(queryCall,"mysqli_query")
                || Args(queryCall) is not [var connection, var queryArgument]
                || Variable(connection) is not { } connectionName || Variable(queryArgument) != queryVariable.VarName.Value) continue;
            var parts = new List<(string? Text,string? Variable)>();
            if (!Parts(queryAssignment.RValue, parts) || parts.Count < 3 || parts[0].Text is not { } first
                || !Regex.IsMatch(first,@"\ASELECT\s",RegexOptions.IgnoreCase)) continue;
            var sql = first;
            var parameters = new List<string>();
            var supported = true;
            for (var p = 1; p < parts.Count; p+=2)
            {
                if (p+1 >= parts.Count || parts[p].Variable is not { } variable || parts[p+1].Text is not { } tail
                    || !sql.EndsWith("'",StringComparison.Ordinal) || !tail.StartsWith("'",StringComparison.Ordinal)) { supported=false; break; }
                sql = sql[..^1] + "?" + tail[1..]; parameters.Add(variable);
            }
            if (!supported || parameters.Count==0 || sql.Count(c=>c=='?')!=parameters.Count) continue;
            // Only request-string inputs with an explicit empty-string fallback are
            // covered. Do not silently change numeric/null/application-specific semantics.
            if(parameters.Any(name=>!RequestString(facts,name,queryStatement.Span.Start))) continue;
            if(i+2>=statements.Length || statements[i+2] is not IfStmt consumer) continue;
            if (consumer.Conditions.Condition is not { } condition) continue;
            var conditionText = code.Substring(condition.Span.Start, Math.Max(0, condition.Span.End - condition.Span.Start));
            var countsRows = facts.Calls.Any(c=>Call(c,"mysqli_num_rows") && Args(c) is [var argument]
                && Variable(argument)==resultVariable.VarName.Value && c.Span.Start>=condition.Span.Start && c.Span.End<=condition.Span.End)
                || Regex.IsMatch(conditionText, @"\$" + Regex.Escape(resultVariable.VarName.Value) + @"\s*->\s*num_rows\b");
            if(!countsRows) continue;
            var stmt = "integrityGuardStatement";
            while(facts.Variables.Contains(stmt)) stmt += "_";
            var error="integrityGuardDatabaseError";
            while(facts.Variables.Contains(error)) error += "_";
            var newline = code.Contains("\r\n",StringComparison.Ordinal)?"\r\n":"\n";
            var start = queryStatement.Span.Start; var end=resultStatement.Span.End;
            var lineStart = code.LastIndexOf('\n',Math.Max(0,start-1))+1;
            var indent = Regex.Match(code[lineStart..start],@"^[ \t]*").Value;
            var q="$"+queryVariable.VarName.Value; var r="$"+resultVariable.VarName.Value; var s="$"+stmt;
            var lines = new[] {
                q+" = "+Quote(sql)+";",
                r+" = false;", s+" = null;", "try {",
                "    if ("+string.Join(" || ",parameters.Select(p=>"!is_string($"+p+")"))+") { throw new \\InvalidArgumentException('Invalid query parameter.'); }",
                "    "+s+" = $"+connectionName+"->prepare("+q+");",
                "    if ("+s+" === false) { throw new \\RuntimeException('Database statement could not be prepared.'); }",
                "    if (!"+s+"->bind_param("+Quote(new string('s',parameters.Count))+", "+string.Join(", ",parameters.Select(p=>"$"+p))+")) { throw new \\RuntimeException('Database parameters could not be bound.'); }",
                "    if (!"+s+"->execute()) { throw new \\RuntimeException('Database statement could not be executed.'); }",
                "    "+r+" = "+s+"->get_result();",
                "} catch (\\Throwable $"+error+") {", "    "+r+" = false;",
                "} finally {", "    if ("+s+" !== null && "+s+" !== false) { "+s+"->close(); }", "}"
            };
            // Keep the existing consumer; guard a failed result before it reaches num_rows.
            var guarded=condition is BinaryEx binary && binary.LeftExpr is DirectVarUse guard
                && guard.IsMemberOf==null && guard.VarName.Value==resultVariable.VarName.Value && binary.Operation.ToString() is "And" or "LogicalAnd";
            var updated=guarded?code:code[..condition.Span.Start]+r+" && ("+code[condition.Span.Start..condition.Span.End]+")"+code[condition.Span.End..];
            var proposal=updated[..start]+string.Join(newline+indent,lines)+updated[end..];
            Parse(proposal);
            return proposal;
        }
        return null;
    }

    private static string Quote(string value)=>"'"+value.Replace("\\","\\\\").Replace("'","\\'")+"'";
    private static bool RequestString(Facts facts,string name,int before)
    {
        var writes=facts.Assignments.Where(a=>Variable(a.LValue)==name).ToArray();
        return writes is [var write] && write.Span.Start<before
            && write.RValue is BinaryEx binary && binary.Operation.ToString()=="Coalesce" && binary.RightExpr is StringLiteral {Value:""}
            && binary.LeftExpr is ItemUse {Array:DirectVarUse request,Index:StringLiteral}
            && request.IsMemberOf==null && request.VarName.Value is "_POST" or "_GET" or "_REQUEST";
    }
    private static bool Parts(Expression expression,List<(string? Text,string? Variable)> parts)
    {
        if(expression is EncapsedExpression encapsed) return Parts(encapsed.Expression,parts);
        if(expression is StringLiteral literal) { parts.Add((literal.Value,null));return true; }
        if(expression is DirectVarUse {IsMemberOf:null} variable) { parts.Add((null,variable.VarName.Value));return true; }
        if(expression is ConcatEx concat) return concat.Expressions.All(e=>Parts(e,parts));
        if(expression is BinaryEx binary && binary.Operation.ToString()=="Concat") return Parts(binary.LeftExpr,parts)&&Parts(binary.RightExpr,parts);
        return false;
    }
}

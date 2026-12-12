using Acornima;
using Acornima.Ast;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static class AiJavaScriptSyntax
{
    public static Node Parse(string code)
    {
        try { return new Parser().ParseScript(code); }
        catch (ParseErrorException) { return new Parser().ParseModule(code); }
    }

    public static IEnumerable<Node> Walk(Node node)
    {
        yield return node;
        foreach (var child in node.ChildNodes)
            foreach (var descendant in Walk(child)) yield return descendant;
    }

    public static bool HtmlAssignment(AssignmentExpression assignment) =>
        assignment.Left is MemberExpression member && Property(member) is "innerHTML" or "outerHTML";

    public static string? Property(MemberExpression member) => member.Computed
        ? (member.Property as StringLiteral)?.Value : (member.Property as Identifier)?.Name;

    public static bool StaticText(Expression expression) => expression switch
    {
        StringLiteral => true,
        TemplateLiteral template => template.Expressions.Count == 0,
        BinaryExpression binary when binary.Operator.ToString() == "Addition" => StaticText(binary.Left) && StaticText(binary.Right),
        _ => false
    };

    public static int DynamicHtmlSinks(Node tree) => Walk(tree).Count(node => node switch
    {
        AssignmentExpression a when a.Left is MemberExpression m && Property(m) is "innerHTML" or "outerHTML" or "srcdoc" => !StaticText(a.Right),
        CallExpression c when c.Callee is MemberExpression m && Property(m)=="insertAdjacentHTML" => c.Arguments.Count>1 && !StaticText(c.Arguments[1]),
        CallExpression c when c.Callee is MemberExpression m && Property(m) is "write" or "writeln" or "createContextualFragment" or "html" => c.Arguments.Any(a=>!StaticText(a)),
        _ => false
    });

    public static string Canonical(Node tree)
    {
        var result = new StringBuilder();
        foreach (var node in Walk(tree))
        {
            result.Append(node.TypeText).Append(':');
            result.Append(node switch
            {
                Identifier id => id.Name,
                StringLiteral literal => JsonSerializer.Serialize(literal.Value),
                NumericLiteral literal => literal.Raw,
                BinaryExpression binary => binary.Operator.ToString(),
                AssignmentExpression assignment => assignment.Operator.ToString(),
                UnaryExpression unary => unary.Operator.ToString(),
                TemplateElement element => JsonSerializer.Serialize(element.Value.Cooked),
                BooleanLiteral literal => literal.Value.ToString(),
                MemberExpression member => member.Computed.ToString(),
                _ => ""
            }).Append('|');
        }
        return result.ToString();
    }

    // Bounded transform: one standalone HTML assignment with one literal, non-active
    // outer element and a dynamic text value. No HTML fragment parsing or arbitrary
    // sanitizer inference. Everything outside the statement is copied verbatim.
    public static string? TextElementProposal(string code)
    {
        var tree = Parse(code);
        if(DynamicHtmlSinks(tree)!=1) return null;
        var statements = Walk(tree).OfType<ExpressionStatement>()
            .Where(s => s.Expression is AssignmentExpression a && HtmlAssignment(a) && !StaticText(a.Right)).ToArray();
        if (statements.Length != 1) return null;
        var statement = statements[0];
        var assignment = (AssignmentExpression)statement.Expression;
        if (assignment.Operator.ToString() != "Assignment" || assignment.Left is not MemberExpression member
            || Property(member) != "innerHTML" || member.Object is not Identifier receiver) return null;
        // Avoid turning an unbraced if/loop body or expression into several statements.
        var parent = Walk(tree).FirstOrDefault(n => n.ChildNodes.Any(c => ReferenceEquals(c, statement)));
        if (parent is not (BlockStatement or Acornima.Ast.Program)) return null;
        var pieces = new List<(string? Text, Expression? Expression)>();
        if (!Parts(assignment.Right, pieces)) return null;
        if (pieces.Count < 3 || pieces[0].Text is not { } opening || pieces[^1].Text is not { } closing) return null;
        var match = Regex.Match(opening, "\\A<(?<tag>span|strong|b|em|i|p)(?<attrs>(?: [a-zA-Z-]+=\"[^\"<>]*\")*)>(?<prefix>[^<>]*)\\z");
        if (!match.Success || closing != "</" + match.Groups["tag"].Value + ">") return null;
        var attributes = Regex.Matches(match.Groups["attrs"].Value, " ([a-zA-Z-]+)=\"([^\"]*)\"");
        if (attributes.Any(a => a.Groups[1].Value is not ("class" or "id") && !a.Groups[1].Value.StartsWith("data-", StringComparison.Ordinal))) return null;
        if (attributes.Any(a=>a.Groups[2].Value.Contains('&')) || attributes.Select(a=>a.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=attributes.Count) return null;
        if (match.Groups["prefix"].Value.Contains('&') || pieces.Skip(1).SkipLast(1).Any(p => p.Text?.IndexOfAny(['<','>','&']) >= 0)) return null;
        var name = "integrityGuardTextElement";
        var identifiers = Walk(tree).OfType<Identifier>().Select(i => i.Name).ToHashSet();
        while (identifiers.Contains(name)) name += "_";
        var lineStart = code.LastIndexOf('\n', Math.Max(0, statement.Start - 1)) + 1;
        var indentation = Regex.Match(code[lineStart..statement.Start],@"^[ \t]*").Value;
        var newline = code.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = new List<string> { $"const {name} = document.createElement({JsonSerializer.Serialize(match.Groups["tag"].Value)});" };
        foreach (Match attribute in attributes)
            lines.Add($"{name}.setAttribute({JsonSerializer.Serialize(attribute.Groups[1].Value)}, {JsonSerializer.Serialize(attribute.Groups[2].Value)});");
        var text = new List<string> { JsonSerializer.Serialize(match.Groups["prefix"].Value) };
        foreach (var piece in pieces.Skip(1).SkipLast(1))
        {
            if (piece.Expression is { } expression)
            {
                // Only simple reads; preserve evaluation/coercion order without adding
                // getter/call side effects before creating the element.
                if (expression is not Identifier) return null;
                text.Add("(" + code[expression.Start..expression.End] + ")");
            }
            else text.Add(JsonSerializer.Serialize(piece.Text));
        }
        lines.Add($"{name}.textContent = {string.Join(" + ", text)};");
        lines.Add($"{receiver.Name}.replaceChildren({name});");
        var proposed = code[..statement.Start] + string.Join(newline + indentation, lines) + code[statement.End..];
        Parse(proposed); // Never return a syntactically invalid transformation.
        return proposed;
    }

    private static bool Parts(Expression expression, List<(string? Text, Expression? Expression)> parts)
    {
        if (expression is StringLiteral literal) { parts.Add((literal.Value, null)); return true; }
        if (expression is BinaryExpression binary && binary.Operator.ToString() == "Addition")
            return binary.Right is not BinaryExpression && Parts(binary.Left, parts) && Parts(binary.Right, parts);
        if (expression is TemplateLiteral template)
        {
            for (var i = 0; i < template.Quasis.Count; i++)
            {
                parts.Add((template.Quasis[i].Value.Cooked, null));
                if (i < template.Expressions.Count) parts.Add((null, template.Expressions[i]));
            }
            return true;
        }
        if (expression is Identifier) { parts.Add((null, expression)); return true; }
        return false;
    }
}

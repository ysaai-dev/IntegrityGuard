using IntegrityGuard.Application.Interfaces;

namespace IntegrityGuard.Infrastructure.Services;

/// <summary>Guidance from already approved fields only; no filesystem traversal or inferred project state.</summary>
public static class AiRepairGuidance
{
    public static bool NeedsBehaviorContract(IEnumerable<AiFindingField> fields)
    {
        var items=fields.ToArray();
        if(items.Any(f=>f.Name=="Behavior to preserve" && !string.IsNullOrWhiteSpace(f.Value)))return false;
        var code=items.FirstOrDefault(f=>f.Name=="Code excerpt")?.Value??"";
        var claim=string.Join(" ",items.Where(f=>f.Name is "Title" or "Rule" or "Description" or "Vulnerability type").Select(f=>f.Value));
        return claim.Contains("prototype",StringComparison.OrdinalIgnoreCase)
            || claim.Contains("CWE-1321",StringComparison.OrdinalIgnoreCase)
            || code.Contains("Object.assign",StringComparison.Ordinal);
    }

    public static IReadOnlyList<string> ContextChecklist(IEnumerable<AiFindingField> fields)
    {
        var items=fields.ToArray();
        var code=items.FirstOrDefault(f=>f.Name=="Code excerpt")?.Value??"";
        var claim=string.Join(" ",items.Where(f=>f.Name is "Title" or "Rule" or "Description").Select(f=>f.Value));
        var result=new List<string>();
        if(string.IsNullOrWhiteSpace(code))result.Add("Include the current affected function or page and the exact scanner match; a finding title alone cannot identify a safe replacement.");
        if(items.Any(f=>f.Value.Contains("[Additional code omitted",StringComparison.Ordinal)||f.Value.Contains("[Excerpt shortened",StringComparison.Ordinal)))
            result.Add("The snapshot is truncated. In Related code, include the complete affected function and its relevant caller, within the field limit.");
        if(claim.Contains("SQL",StringComparison.OrdinalIgnoreCase))
            result.Add("For SQL: show the database API/driver, query execution and result consumer, with credentials removed. Preserve query results and error behavior.");
        if(claim.Contains("XSS",StringComparison.OrdinalIgnoreCase)||claim.Contains("cross-site",StringComparison.OrdinalIgnoreCase))
            result.Add("For output: say whether the value should be plain text or permitted HTML, and include the output element, form and relevant event/caller.");
        if(claim.Contains("prototype",StringComparison.OrdinalIgnoreCase)||claim.Contains("CWE-1321",StringComparison.OrdinalIgnoreCase)
            ||code.Contains("Object.assign",StringComparison.Ordinal))
            result.Add("For a preferences merge: in Behavior to preserve, paste a bounded JSON contract with additionalProperties:false, partialUpdates:true, and each allowed property as a string enum or integer minimum/maximum. Example: {\"additionalProperties\":false,\"partialUpdates\":true,\"properties\":{\"mode\":{\"enum\":[\"compact\",\"wide\"]},\"limit\":{\"type\":\"integer\",\"minimum\":1,\"maximum\":100}}}. Do not guess keys.");
        result.Add("Behavior to preserve: describe normal inputs and expected outputs, forms/routes that must remain, and the expected failure response. Use examples without customer data.");
        result.Add("Project details: provide only known runtime/framework and dependency versions. Leave unknown fields blank; do not guess or include secrets.");
        return result;
    }

    public static IReadOnlyList<string> TestPlan(string original)
    {
        var source=AiCodeGeneration.ExtractCode(original).Code;
        var items=new List<string>{"Functional checks: assert normal input/output, empty and non-ASCII values, invalid input and failure behavior. A command merely exiting zero is not meaningful evidence."};
        if(source.Contains("<form",StringComparison.OrdinalIgnoreCase))items.Add("Exercise form rendering and submission; preserve named inputs, method/action, defaults and navigation links.");
        if(source.Contains("SELECT",StringComparison.OrdinalIgnoreCase))items.Add("Exercise matching/no-match query results and database failures; use an isolated test database and preserve the query's intended wildcard behavior.");
        items.Add("Attack check: reproduce the specific reported attack on the original copy, then assert it is blocked on the candidate. A failed original command without YAI_ATTACK_REPRODUCED is not reproduction.");
        items.Add("Targeted rescan: invoke the reporting tool for the affected rule/file, inspect its result and emit YAI_FINDING_CLEARED only when that exact issue is absent.");
        items.Add("Custom project tools work for any language. Missing tools or unselected checks remain Not run; no model or syntax result substitutes for project evidence.");
        return items;
    }
}

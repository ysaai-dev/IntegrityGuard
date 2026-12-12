using System.Text.Json;
using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static partial class AiReviewedFixes
{
    // A complete simple merge function plus an explicit caller-supplied contract.
    // No property names, value ranges or intended semantics are inferred from the finding title.
    private static ReviewedFix? JavaScriptValidatedMerge(ReviewedFixInput input)
    {
        if (!Ext(input, "js", "mjs", "cjs") || !Is(input, "CWE-1321") || !input.WholeFile
            || input.BehaviorContract is not { Length: > 0 and <= 1200 } contract || input.Code.Contains("__igMerge")) return null;
        var shape = Find(input.Code, @"\A(?:\s|//[^\n]*(?:\n|$))*function\s+(?<f>[A-Za-z_$][\w$]*)\s*\(\s*(?<t>[A-Za-z_$][\w$]*)\s*,\s*(?<v>[A-Za-z_$][\w$]*)\s*\)\s*\{\s*(?<assign>Object\.assign\(\s*\k<t>\s*,\s*\k<v>\s*\)\s*;)\s*return\s+\k<t>\s*;\s*\}\s*\z");
        if (!shape.Success || shape.Groups["t"].Value == shape.Groups["v"].Value) return null;
        List<string> validators = [];
        try
        {
            using var doc = JsonDocument.Parse(contract, new JsonDocumentOptions { MaxDepth = 6 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 3
                || !root.TryGetProperty("additionalProperties", out var additional) || additional.ValueKind != JsonValueKind.False
                || !root.TryGetProperty("partialUpdates", out var partial) || partial.ValueKind != JsonValueKind.True
                || !root.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object) return null;
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in properties.EnumerateObject())
            {
                if (!names.Add(property.Name) || names.Count > 24 || property.Name.Length is 0 or > 64
                    || property.Name is "__proto__" or "constructor" or "prototype" || property.Value.ValueKind != JsonValueKind.Object) return null;
                var rule = property.Value; string condition;
                if (rule.TryGetProperty("enum", out var values) && rule.EnumerateObject().Count() == 1
                    && values.ValueKind == JsonValueKind.Array && values.GetArrayLength() is > 0 and <= 16
                    && values.EnumerateArray().All(x => x.ValueKind == JsonValueKind.String && x.GetString()!.Length <= 64))
                    condition = $"{values.GetRawText()}.includes(__igMergeValue)";
                else if (rule.EnumerateObject().Count() == 3 && rule.TryGetProperty("type", out var type) && type.GetString() == "integer"
                    && rule.TryGetProperty("minimum", out var lo) && lo.TryGetInt64(out var min)
                    && rule.TryGetProperty("maximum", out var hi) && hi.TryGetInt64(out var max)
                    && min >= -9007199254740991 && max <= 9007199254740991 && min <= max)
                    condition = $"Number.isSafeInteger(__igMergeValue) && __igMergeValue >= {min} && __igMergeValue <= {max}";
                else return null;
                validators.Add($"case {JsonSerializer.Serialize(property.Name)}: __igMergeValid = {condition}; break;");
            }
            if (names.Count == 0) return null;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException) { return null; }
        var t = shape.Groups["t"].Value; var v = shape.Groups["v"].Value;
        var guard = $$"""
        if ({{t}} === null || typeof {{t}} !== 'object' || Array.isArray({{t}}) ||
            {{v}} === null || typeof {{v}} !== 'object' || Array.isArray({{v}})) throw new TypeError('Expected plain objects');
          for (const __igMergeObject of [{{t}}, {{v}}]) {
            const __igMergeProto = Object.getPrototypeOf(__igMergeObject);
            if (__igMergeProto !== null && __igMergeProto !== Object.prototype) throw new TypeError('Expected plain objects');
          }
          const __igMergeKeys = Reflect.ownKeys({{v}});
          for (const __igMergeKey of __igMergeKeys) {
            const __igMergeDescriptor = Object.getOwnPropertyDescriptor({{v}}, __igMergeKey);
            if (typeof __igMergeKey !== 'string' || !Object.hasOwn(__igMergeDescriptor, 'value') || !__igMergeDescriptor.enumerable)
              throw new TypeError('Expected own enumerable data properties');
            const __igMergeValue = __igMergeDescriptor.value;
            let __igMergeValid = false;
            switch (__igMergeKey) {
              {{string.Join("\n      ", validators)}}
              default: throw new TypeError('Unsupported key');
            }
            if (!__igMergeValid) throw new TypeError('Invalid value');
            const __igMergeTargetDescriptor = Object.getOwnPropertyDescriptor({{t}}, __igMergeKey);
            if (__igMergeTargetDescriptor ? !Object.hasOwn(__igMergeTargetDescriptor, 'value') || !__igMergeTargetDescriptor.writable : !Object.isExtensible({{t}}))
              throw new TypeError('Target cannot accept this update');
          }
          for (const __igMergeKey of __igMergeKeys) {
            const __igMergeValue = Object.getOwnPropertyDescriptor({{v}}, __igMergeKey).value;
            if (Object.hasOwn({{t}}, __igMergeKey)) Object.defineProperty({{t}}, __igMergeKey, {value: __igMergeValue});
            else Object.defineProperty({{t}}, __igMergeKey, {value: __igMergeValue, writable: true, enumerable: true, configurable: true});
          }
        """;
        return new(Splice(input.Code, shape.Groups["assign"], guard),
            "The caller-supplied property contract is checked completely before any values are copied. Unknown keys, prototype keys, invalid values and unsupported property descriptors are rejected with TypeError. Own data properties are updated directly, avoiding inherited setters. Valid partial and empty updates retain the same target object. No schema was inferred from the scanner title.",
            ["The supplied contract accurately describes the application's allowed partial updates. Requires ES2022 Object.hasOwn and ordinary plain data objects, not proxies or concurrent mutation.", "This recipe supports only the complete simple Object.assign-and-return function. It does not validate other application entry points."],
            ["Check every allowed value and boundary, empty updates, and return-object identity.", "Reject unknown/prototype keys and invalid values without changing the target, including a valid field followed by an invalid field.", "Check accessors, non-writable targets and supported runtime before deployment; rescan the relevant finding."]);
    }
}

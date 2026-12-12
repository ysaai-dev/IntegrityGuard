using System.Text.RegularExpressions;
using IntegrityGuard.Application.Recommendations;

namespace IntegrityGuard.Infrastructure.Services;

public static partial class AiReviewedFixes
{
    private static readonly (string Key, string Attribute, string Line)[] CloudAttributes =
    [
        ("aws-db-instance-no-logging", "enabled_cloudwatch_logs_exports", "  enabled_cloudwatch_logs_exports = [\"postgresql\"]"),
        ("AWS-0077", "backup_retention_period", "  backup_retention_period = 7"),
        ("backup retention", "backup_retention_period", "  backup_retention_period = 7"),
        ("AWS-0080", "storage_encrypted", "  storage_encrypted = true"),
        ("encryption has not been enabled", "storage_encrypted", "  storage_encrypted = true"),
        ("AWS-0133", "performance_insights_enabled", "  performance_insights_enabled = true\n  performance_insights_kms_key_id = var.performance_insights_kms_key_id"),
        ("Performance Insights", "performance_insights_enabled", "  performance_insights_enabled = true\n  performance_insights_kms_key_id = var.performance_insights_kms_key_id"),
        ("AWS-0176", "iam_database_authentication_enabled", "  iam_database_authentication_enabled = true"),
        ("IAM Database Authentication", "iam_database_authentication_enabled", "  iam_database_authentication_enabled = true"),
        ("AWS-0177", "deletion_protection", "  deletion_protection = true"),
        ("Deletion Protection", "deletion_protection", "  deletion_protection = true")
    ];

    // password: "literal" in a config file → the key stays, the value is emptied.
    private static ReviewedFix? ConfigSecretValuesCleared(ReviewedFixInput input)
    {
        if (!Is(input, "CWE-798") || input.Extension is not ("yml" or "yaml" or "ini" or "env" or "cfg" or "conf" or "properties" or "toml")) return null;
        var removed = ConfigSecretValues.Redact(input.Code);
        if (removed is null) return null;
        return new(removed.Code,
            VulnerabilityGuidance.ClearedSecretExplanation(string.Join(", ", removed.Keys)) + " Other settings are unchanged.",
            ["The application overrides these keys at runtime (for example, environment variables or a secret store layered over this file). If it only reads this file, add that configuration source before applying.",
             "The removed values were exposed: rotate them. They also remain in backups and version-control history."],
            ["Supply the values through the environment or secret store on a test copy; confirm the application starts and uses them.",
             "Run with the values missing; confirm the application fails clearly instead of using an empty secret.",
             "Confirm the file no longer contains the old values, then use Verify fix."]);
    }

    // A cloud resource is missing the attribute the rule names. Insert that attribute; leave every other line.
    private static ReviewedFix? CloudResourceAttribute(ReviewedFixInput input)
    {
        if (input.Extension is not ("tf" or "hcl")) return null;
        var text = input.Rule + "\n" + input.Claim;
        var wanted = CloudAttributes.FirstOrDefault(item => text.Contains(item.Key, StringComparison.OrdinalIgnoreCase));
        if (wanted.Attribute is null || input.Code.Contains(wanted.Attribute, StringComparison.Ordinal)) return null;
        var resource = Find(input.Code, @"resource\s+""aws_db_instance""\s+""[^""\n]+""\s*\{");
        if (!resource.Success) return null;
        var close = resource.Index + resource.Length - 1;
        var depth = 0;
        for (var i = close; i < input.Code.Length; i++)
        {
            if (input.Code[i] == '{') depth++;
            else if (input.Code[i] == '}' && --depth == 0) { close = i; break; }
        }
        if (close <= resource.Index) return null;
        var code = input.Code[..close] + wanted.Line + "\n" + input.Code[close..];
        return new(code,
            $"Set {wanted.Attribute} on the database instance. The rule reports that this attribute is missing; the rest of the resource, including any credential, is unchanged.",
            ["The value is the minimum this check accepts. Raise the retention period, or narrow the log exports, if your operations standard requires it."],
            ["Run terraform validate on a copy.", "Re-run the scanner and confirm this rule is gone.", "Use Verify fix."]);
    }

    // ENV or ARG stores a secret in an image layer. Remove that instruction and say how the application still receives the value.
    private static ReviewedFix? DockerfileSecretRemoved(ReviewedFixInput input)
    {
        if (!Regex.IsMatch(input.Code, @"(?m)^[ \t]*FROM\b")) return null;
        var aboutSecret = Is(input, "CWE-798")
            || input.Rule.Contains("DS-0031", StringComparison.OrdinalIgnoreCase)
            || input.Claim.Contains("build-arg", StringComparison.OrdinalIgnoreCase)
            || input.Claim.Contains("secret env", StringComparison.OrdinalIgnoreCase);
        if (!aboutSecret) return null;
        var names = new List<string>();
        var code = Regex.Replace(input.Code, @"(?m)^[ \t]*(?:ENV|ARG)[ \t]+(?<name>[A-Za-z_][A-Za-z0-9_]*)[ \t]*=[ \t]*\S.*(?:\r?\n)?", match =>
        {
            var name = match.Groups["name"].Value;
            if (!Regex.IsMatch(name, @"api[_-]?key|secret|passw(?:or)?d|token|private[_-]?key|access[_-]?key|credential", RegexOptions.IgnoreCase))
                return match.Value;
            names.Add(name);
            return $"# {name} is not stored in this image. Supply it when the container starts, from outside this file.\n";
        });
        if (names.Count == 0) return null;
        var listed = string.Join(", ", names.Distinct());
        return new(code,
            $"Removed {listed} from the Dockerfile. That ENV or ARG stores the value in an image layer, and a later line that unsets it does not erase the value from the image history. Removing the line stops the leak, and it also leaves the application without the value, so the application will fail until you supply {listed} from outside this file. Do not put it back with ENV, ARG, or COPY.\n\nIf a build command needs the value only while the image is built, use a secret mount for that RUN and do not keep it: RUN --mount=type=secret,id={names[0].ToLowerInvariant()} and docker build --secret. The secret mount is not saved in a layer.\n\nIf the running application needs {listed}, leave this file without it. When you start the container, mount a secret file that is not part of the image, or set {listed} in the host or orchestrator environment. Rotate the old value, then use Verify fix.",
            ["The application reads this value when it starts, from the environment or from a file mounted at that time.",
             "The old value was in the image. Rotate it. It can also remain in earlier builds and in the registry."],
            [$"Start a test container with {listed} supplied from outside and confirm the application starts.",
             $"Start it without {listed} and confirm it fails clearly instead of using a value baked into the image.",
             "Build the image and confirm the Dockerfile no longer contains the old value, then use Verify fix."]);
    }

    // A missing USER instruction means the image process runs as root. Insert one non-root user and leave the other lines.
    private static ReviewedFix? DockerfileNonRootUser(ReviewedFixInput input)
    {
        if (!input.Rule.Contains("missing-user", StringComparison.OrdinalIgnoreCase)
            && !input.Claim.Contains("missing-user", StringComparison.OrdinalIgnoreCase)) return null;
        if (!Regex.IsMatch(input.Code, @"(?m)^[ \t]*FROM\b") || Regex.IsMatch(input.Code, @"(?im)^[ \t]*USER\b")) return null;
        var command = Regex.Match(input.Code, @"(?m)^(?<indent>[ \t]*)CMD\b");
        var code = command.Success
            ? input.Code.Remove(command.Index, command.Length).Insert(command.Index, command.Groups["indent"].Value + "USER nobody\n" + command.Value)
            : input.Code.TrimEnd() + "\nUSER nobody\n";
        return new(code,
            "Added USER nobody before the container command so the process does not run as root. The image, packages, secrets and command are unchanged.",
            ["nobody must be able to read the files it needs, and it must not require a root-only port."],
            ["Build the image and confirm the config scan no longer reports a missing user.", "Use Verify fix."]);
    }

    // Dockerfile with no HEALTHCHECK → one instruction, without editing the other lines.
    private static ReviewedFix? DockerfileHealthcheck(ReviewedFixInput input)
    {
        if (!input.Rule.Contains("DS-0026", StringComparison.OrdinalIgnoreCase) && !input.Claim.Contains("HEALTHCHECK", StringComparison.OrdinalIgnoreCase)) return null;
        if (!Regex.IsMatch(input.Code, @"(?m)^[ \t]*FROM\b") || Regex.IsMatch(input.Code, @"(?im)^[ \t]*HEALTHCHECK\b")) return null;
        return new(input.Code.TrimEnd() + "\nHEALTHCHECK CMD [\"true\"]\n",
            "Added a HEALTHCHECK instruction. The image, command, user and environment lines are unchanged.",
            ["Replace true with a command that actually checks this process, once you know which request proves it is healthy."],
            ["Build the image and confirm docker inspect shows a healthcheck.", "Use Verify fix."]);
    }
}

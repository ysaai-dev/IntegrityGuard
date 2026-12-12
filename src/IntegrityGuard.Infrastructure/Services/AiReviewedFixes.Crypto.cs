using System.Text.RegularExpressions;

namespace IntegrityGuard.Infrastructure.Services;

public static partial class AiReviewedFixes
{
    // Cipher.getInstance("DES/ECB/PKCS5Padding") → AES/GCM with a random IV stored in front of the ciphertext.
    private static ReviewedFix? JavaWeakCipher(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-327", "CWE-328")) return null;
        var m = Find(input.Code, @"Cipher\.getInstance\(\s*""(?:DES|AES|DESede)/ECB/[^""]+""\s*\)");
        if (!m.Success) return null;
        var code = Splice(input.Code, m, "Cipher.getInstance(\"AES/GCM/NoPadding\")");
        code = Regex.Replace(code, @"new SecretKeySpec\((?<k>[^,\n]+),\s*""DES""\s*\)", "new SecretKeySpec(${k}, \"AES\")");
        var init = Find(code, @"(?m)^(?<i>[ \t]*)(?<c>\w+)\.init\(\s*Cipher\.ENCRYPT_MODE\s*,\s*(?<key>new SecretKeySpec\([^;\n]+)\)\s*;");
        if (!init.Success) return null;
        var i = init.Groups["i"].Value; var c = init.Groups["c"].Value;
        code = Splice(code, init,
            $"{i}byte[] iv = new byte[12];\n{i}new java.security.SecureRandom().nextBytes(iv);\n"
            + $"{i}{c}.init(Cipher.ENCRYPT_MODE, {init.Groups["key"].Value}, new javax.crypto.spec.GCMParameterSpec(128, iv));");
        var finalCall = Find(code, @"return\s+(?<c>\w+)\.doFinal\((?<d>[^)\n]+)\)\s*;");
        if (finalCall.Success)
            code = Splice(code, finalCall,
                $"byte[] encrypted = {finalCall.Groups["c"].Value}.doFinal({finalCall.Groups["d"].Value});\n"
                + $"{i}byte[] result = new byte[iv.length + encrypted.length];\n"
                + $"{i}System.arraycopy(iv, 0, result, 0, iv.length);\n"
                + $"{i}System.arraycopy(encrypted, 0, result, iv.length, encrypted.length);\n"
                + $"{i}return result;");
        if (JavaPasswordHash(input with { Code = code }) is { } hashed) code = hashed.Code;
        return new(code,
            "DES in ECB mode is replaced with AES-GCM. A random 12-byte IV is created for every call and stored in front of the ciphertext, so equal plaintexts no longer produce equal ciphertexts and the ciphertext is authenticated. A matching decrypt must read those 12 bytes back as the IV.",
            ["The key must be 16, 24 or 32 bytes for AES. A DES-sized key will no longer work; generate an AES key.", "Existing DES/ECB ciphertext cannot be decrypted with this method. Re-encrypt stored data.", "Decrypt must split the first 12 bytes as the IV and use AES/GCM/NoPadding."],
            ["Encrypt the same plaintext twice; confirm the outputs differ.", "Tamper with one ciphertext byte; confirm decryption fails instead of returning corrupted data.", "Run the project's tests, then use Verify fix."]);
    }

    // MessageDigest.getInstance("MD5") → PBKDF2-HMAC-SHA256 with a random salt stored in front of the digest.
    private static ReviewedFix? JavaPasswordHash(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-327", "CWE-328", "CWE-916")) return null;
        var m = Find(input.Code, @"(?m)^(?<i>[ \t]*)return MessageDigest\.getInstance\(\s*""MD5""\s*\)\.digest\((?<p>\w+)\.getBytes\([^)\n]*\)\)\s*;");
        if (!m.Success) return null;
        var i = m.Groups["i"].Value; var p = m.Groups["p"].Value;
        return new(Splice(input.Code, m,
            $"{i}byte[] salt = new byte[16];\n{i}new java.security.SecureRandom().nextBytes(salt);\n"
            + $"{i}var spec = new javax.crypto.spec.PBEKeySpec({p}.toCharArray(), salt, 210000, 256);\n"
            + $"{i}byte[] hash = javax.crypto.SecretKeyFactory.getInstance(\"PBKDF2WithHmacSHA256\").generateSecret(spec).getEncoded();\n"
            + $"{i}byte[] stored = new byte[salt.length + hash.length];\n"
            + $"{i}System.arraycopy(salt, 0, stored, 0, salt.length);\n"
            + $"{i}System.arraycopy(hash, 0, stored, salt.length, hash.length);\n"
            + $"{i}return stored;"),
            "MD5 is replaced with PBKDF2-HMAC-SHA256 (210,000 iterations) and a random 16-byte salt. The salt is stored in the first 16 bytes of the result, so each password gets a different hash and a stolen hash cannot be looked up in a precomputed table.",
            ["The return value is no longer a raw MD5 digest. Verification must split the first 16 bytes as the salt and repeat PBKDF2.", "Existing MD5 hashes cannot be verified with this method. Re-hash passwords on the next successful login."],
            ["Hash the same password twice; confirm the results differ.", "Verify a correct password against the stored salt and hash, and confirm a wrong password does not match.", "Run the project's tests, then use Verify fix."]);
    }

    // hashlib.md5 / sha1 of a password → scrypt with a random salt stored beside the digest.
    private static ReviewedFix? PythonPasswordHash(ReviewedFixInput input)
    {
        if (!Ext(input, "py") || !Is(input, "CWE-327", "CWE-328", "CWE-916")) return null;
        var uses = Regex.Matches(input.Code, @"hashlib\.(md5|sha1)\((?<v>\w+)\.encode\([^)]*\)\)\.hexdigest\(\)");
        if (uses.Count == 0) return null;
        var code = input.Code;
        foreach (Match use in uses.Cast<Match>().Reverse())
        {
            var value = use.Groups["v"].Value;
            code = Splice(code, use, $"hashlib.scrypt({value}.encode(\"utf-8\"), salt=salt, n=2**14, r=8, p=1, dklen=32).hex()");
        }
        if (!code.Contains("import os") && !Regex.IsMatch(code, @"(?m)^import os\b"))
            code = Regex.Replace(code, @"(?m)^import hashlib\s*$", "import hashlib\nimport os");
        code = Regex.Replace(code, @"(?m)^(?<i>[ \t]*)return hashlib\.scrypt",
            "${i}salt = os.urandom(16)\n${i}return salt.hex() + \":\" + hashlib.scrypt");
        if (code.Contains("hashlib.md5") || code.Contains("hashlib.sha1")) return null;
        return new(code,
            "MD5 and SHA-1 are replaced with scrypt and a random 16-byte salt. The stored value is salt:hash, so identical passwords no longer share a hash and a stolen database cannot be cracked with a precomputed table.",
            ["Verification must split the stored value on ':' and pass that salt back to scrypt.", "Existing MD5 or SHA-1 hashes cannot be verified. Re-hash on the next successful login."],
            ["Hash the same password twice; confirm the salts and results differ.", "Verify the correct password and confirm a wrong password does not match.", "Run the project's tests, then use Verify fix."]);
    }

    // new BinaryFormatter().Deserialize → System.Text.Json for one declared type.
    private static ReviewedFix? CSharpBinaryFormatter(ReviewedFixInput input)
    {
        if (!Ext(input, "cs") || !Is(input, "CWE-502")) return null;
        if (!input.Code.Contains("BinaryFormatter")) return null;
        var code = Regex.Replace(input.Code, @"using System\.Runtime\.Serialization\.Formatters\.Binary;\s*", "using System.Text.Json;\n");
        code = Regex.Replace(code, @"#pragma warning (disable|restore) SYSLIB0011\s*", "");
        var body = Find(code, @"var \w+\s*=\s*new BinaryFormatter\(\);\s*return \w+\.Deserialize\([^)]+\);");
        if (!body.Success) return null;
        var payload = Find(input.Code, @"\((?<p>\w+)\)");
        var name = payload.Success ? payload.Groups["p"].Value : "payload";
        code = Splice(code, body, $"return JsonSerializer.Deserialize<JsonElement>({name});");
        return new(code,
            "BinaryFormatter is removed. It can construct any type named in the payload and run code on this machine. The method now reads the bytes as JSON and returns a JsonElement, which cannot construct arbitrary objects.",
            ["Callers that expected a deserialized application object need to read fields from the JsonElement, or change the method to Deserialize<TheExactType>(...).", "Payloads that were BinaryFormatter blobs are no longer accepted; send JSON instead."],
            ["Pass a JSON object; confirm the expected fields are present.", "Pass a payload that is not JSON; confirm it throws and creates no object.", "Run the project's tests, then use Verify fix."]);
    }

    // new ObjectInputStream(untrusted) → refuse. There is no safe default type to reconstruct.
    private static ReviewedFix? JavaObjectInputStream(ReviewedFixInput input)
    {
        if (!Ext(input, "java") || !Is(input, "CWE-502")) return null;
        if (!input.Code.Contains("ObjectInputStream")) return null;
        var method = Find(input.Code, @"(?s)public\s+\w+\s+\w+\s*\([^)]*\)\s*(?:throws[^{]+)?\{.*\}");
        if (!method.Success) return null;
        var signature = Find(input.Code, @"public\s+\w+\s+\w+\s*\([^)]*\)\s*(?:throws[^{]+)?");
        if (!signature.Success) return null;
        var code = input.Code[..signature.Index] + signature.Value + " {\n        throw new UnsupportedOperationException(\"Refusing to deserialize untrusted bytes with ObjectInputStream. Read a specific DTO with a JSON parser that only accepts that type.\");\n    }\n}\n";
        if (code.Contains("ObjectInputStream(")) return null;
        return new(code,
            "ObjectInputStream is removed. Reading untrusted bytes with it lets the payload choose the class that gets constructed. This method now refuses the call. Replace it with a parser for one known data type, such as a JSON DTO, before accepting input again.",
            ["Anything that called this method will now get UnsupportedOperationException until a typed parser is added.", "Do not add a class allow-list here unless you control every class that can be named."],
            ["Call the method; confirm it throws and constructs nothing.", "Confirm no ObjectInputStream remains in the file.", "Run the project's tests, then use Verify fix."]);
    }

    // var random = new Random(12345); var bytes = new byte[16]; random.NextBytes(bytes);  →  RandomNumberGenerator.Fill
    private static ReviewedFix? CSharpFixedSeedRandom(ReviewedFixInput input)
    {
        if (!Ext(input, "cs") || !Is(input, "CWE-338")) return null;
        var m = Find(input.Code, """(?m)^(?<i>[ \t]*)var (?<r>\w+)\s*=\s*new Random\(\s*-?\d+\s*\)\s*;[ \t]*\r?\n(?<j>[ \t]*)var (?<b>\w+)\s*=\s*new byte\[(?<n>\d+)\]\s*;[ \t]*\r?\n[ \t]*\k<r>\.NextBytes\(\s*\k<b>\s*\)\s*;[ \t]*$""");
        if (!m.Success) return null;
        var indent = m.Groups["i"].Value;
        var bytes = m.Groups["b"].Value;
        if (!int.TryParse(m.Groups["n"].Value, out var length) || length is < 16 or > 4096
            || Count(input.Code, $@"\b{Regex.Escape(m.Groups["r"].Value)}\b") != 2
            || Regex.IsMatch(input.Code, @"\bclass\s+Random\b|using\s+Random\s*=")) return null;
        var code = Splice(input.Code, m, $"{indent}var {bytes} = new byte[{m.Groups["n"].Value}];\n{indent}System.Security.Cryptography.RandomNumberGenerator.Fill({bytes});");
        if (Regex.IsMatch(code, @"\bnew Random\s*\(")) return null;
        return new(code,
            $"The buffer remains {length} bytes. It now comes from the operating system's cryptographic random generator instead of a restarted fixed-seed stream. The existing encoding and return path are unchanged. Randomness does not guarantee uniqueness; keep the application's token expiry and single-use checks.",
            ["RandomNumberGenerator.Fill is available on .NET 6 and later.", "Anything that depended on the same token every run will now see a new value. That is the point of the change."],
            ["Call Create twice; confirm the results differ and each is 32 hexadecimal characters.", "Confirm the old seed 12345 is gone from the file.", "Run the project's tests, then use Verify fix."]);
    }
}

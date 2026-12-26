using System.Text.Json;
using WingsToLight.Contracts.SliceV1;
// Positive fixture interoperability only: optional presence/unknown rejection needs raw validation.
static void Match(JsonElement a, JsonElement b, string path)
{
    if (a.ValueKind != b.ValueKind) throw new Exception("kind " + path);
    switch (a.ValueKind)
    {
        case JsonValueKind.Object:
            foreach (var p in a.EnumerateObject())
            {
                if (!b.TryGetProperty(p.Name, out var x)) throw new Exception("missing " + path + "." + p.Name);
                Match(p.Value, x, path + "." + p.Name);
            }
            break;
        case JsonValueKind.Array:
            if (a.GetArrayLength() != b.GetArrayLength()) throw new Exception("length " + path);
            for (int i = 0; i < a.GetArrayLength(); i++) Match(a[i], b[i], path + "[" + i + "]");
            break;
        case JsonValueKind.Number:
            if (a.GetInt64() != b.GetInt64()) throw new Exception("integer " + path);
            break;
        case JsonValueKind.String:
            if (a.GetString() != b.GetString()) throw new Exception("string " + path);
            break;
    }
}
using var doc = JsonDocument.Parse(File.ReadAllText(args[0]));
int n = 0;
foreach (var f in doc.RootElement.EnumerateArray())
{
    var name = f.GetProperty("type").GetString();
    var type = typeof(SessionBootstrapRequest).Assembly.GetType("WingsToLight.Contracts.SliceV1." + name, true)!;
    var value = f.GetProperty("value");
    var dto = JsonSerializer.Deserialize(value.GetRawText(), type) ?? throw new Exception(name);
    var roundtrip = JsonSerializer.SerializeToElement(dto, type);
    Match(value, roundtrip, name!);
    n++;
}
Console.WriteLine($"PASS {n} positive C# DTO fixture reads (not raw validation, Unity IL2CPP or wire serializer)");

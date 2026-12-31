using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Sill;

sealed class Settings
{
    public static readonly string Dir = Environment.GetEnvironmentVariable("SILL_DATA") is { Length: > 0 } d
        ? d : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Sill");
    static readonly string FilePath = Path.Combine(Dir, "settings.json");
    readonly JsonObject d;

    Settings(JsonObject d) { this.d = d; }

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath) && JsonNode.Parse(File.ReadAllText(FilePath)) is JsonObject o) return new Settings(o);
        }
        catch { }
        return new Settings(new JsonObject());
    }

    void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, d.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, FilePath, true);
        }
        catch { }
    }

    public bool Has(string k) => d.ContainsKey(k);
    public bool Bool(string k) => d[k] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
    public double? Num(string k) => d[k] is JsonValue v && v.TryGetValue<double>(out var x) ? x : null;
    public string? Str(string k) => d[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public void Set(string k, bool v) { d[k] = v; Save(); }
    public void Set(string k, double v) { d[k] = v; Save(); }
    public void Set(string k, string v) { d[k] = v; Save(); }
    public void Remove(string k) { if (d.Remove(k)) Save(); }
}

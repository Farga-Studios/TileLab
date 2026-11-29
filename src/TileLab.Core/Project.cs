using System.Text.Json;
using System.Text.Json.Serialization;

namespace TileLab.Core;

public sealed record Asset(string Id, string Path, string Group = "default", string Category = "sprite",
    int Width = 0, int Height = 0, string? Sha256 = null, double[]? Pivot = null,
    int[]? SourceRect = null, Dictionary<string, string>? Channels = null, string? ImportKey = null, int[]? Offset = null);
public sealed record Frame(string Region, int DurationMs);
public sealed record Animation(string Id, Frame[] Frames);
public sealed record Profile(int[] MaxSize, bool PowerOfTwo, int Padding, int Extrude, bool Trim, bool Rotate);
public sealed record Filters(string[] Include, string[] Exclude)
{
    public static Filters All => new(["**/*.png"], []);
}
public sealed record Project(string Format, int SchemaVersion, Asset[] Assets,
    Dictionary<string, Profile>? Profiles = null, Animation[]? Animations = null,
    Filters? Filters = null, Dictionary<string, JsonElement>? Extensions = null)
{
    public static Project Empty => new("tilelab.project", 1, []);
    public void Validate()
    {
        if (Format != "tilelab.project" || SchemaVersion != 1 || Assets is null || Assets.Length > 65536)
            throw new InvalidDataException("Formato, versión o catálogo inválido.");
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in Assets)
        {
            if (a is null || string.IsNullOrWhiteSpace(a.Id) || !ids.Add(a.Id.Normalize()) ||
                a.Offset is { Length: not 2 } || a.ImportKey is not null && !Relative(a.ImportKey) ||
                !Relative(a.Path) || string.IsNullOrWhiteSpace(a.Group) || string.IsNullOrWhiteSpace(a.Category) ||
                a.Pivot is not null && (a.Pivot.Length != 2 || !a.Pivot.All(double.IsFinite)) ||
                a.Width < 0 || a.Height < 0 || a.Sha256 is not null && (a.Sha256.Length != 64 || !a.Sha256.All(Uri.IsHexDigit)) ||
                a.Channels?.Values.Any(p => !Relative(p)) == true)
                throw new InvalidDataException($"Recurso inválido o identificador duplicado: {a?.Id}");
            if (a.SourceRect is { } r && (r.Length != 4 || r[0] < 0 || r[1] < 0 || r[2] <= 0 || r[3] <= 0 ||
                (long)r[0] + r[2] > a.Width || (long)r[1] + r[3] > a.Height))
                throw new InvalidDataException($"Rectángulo fuera de la fuente: {a.Id}");
        }
        var clips = new HashSet<string>(StringComparer.Ordinal);
        foreach (var clip in Animations ?? [])
            if (clip is null || string.IsNullOrWhiteSpace(clip.Id) || !clips.Add(clip.Id) ||
                clip.Frames is not { Length: > 0 } || clip.Frames.Any(f => f is null || f.DurationMs <= 0 || !ids.Contains(f.Region)))
                throw new InvalidDataException("Animación o referencia inválida.");
        foreach (var p in Profiles?.Values.AsEnumerable() ?? [])
            if (p is null || p.MaxSize is not [> 0, > 0] || p.Padding < 0 || p.Extrude < 0 || p.Extrude > p.Padding)
                throw new InvalidDataException("Perfil inválido.");
        if (Filters is not null && (Filters.Include is null || Filters.Exclude is null ||
            Filters.Include.Concat(Filters.Exclude).Any(string.IsNullOrWhiteSpace)))
            throw new InvalidDataException("Filtro inválido.");
    }
    public static bool Relative(string? path) => !string.IsNullOrWhiteSpace(path) && !path.Contains('\\') &&
        !path.Contains(':') && path.Split('/').All(s => s.Length > 0 && s != "." && s != "..");
}
public static class ProjectJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    public static Project Read(ReadOnlySpan<byte> bytes)
    {
        var value = JsonSerializer.Deserialize<Project>(bytes, Options) ?? throw new InvalidDataException("Proyecto vacío.");
        value.Validate();
        return value;
    }
    public static byte[] Write(Project project)
    {
        project.Validate();
        return JsonSerializer.SerializeToUtf8Bytes(project, Options);
    }
}

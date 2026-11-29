using System.Text.Json;
using TileLab.Core;

namespace TileLab.Infrastructure;

public static class SpriteImport
{
    public static async Task<Project> Read(Project project, string projectFile, string manifest, CancellationToken token)
    {
        using var doc = JsonDocument.Parse(await ProjectStore.ReadLimited(manifest, 16 * 1024 * 1024, token));
        var data = doc.RootElement;
        var version = data.GetProperty("schema_version").GetInt32();
        var root = Path.GetDirectoryName(Path.GetFullPath(manifest))!;
        var catalog = new Catalog(projectFile);
        var assets = new List<Asset>();
        var clips = new List<Animation>();
        if (Path.GetFileName(manifest).Equals("sprites.json", StringComparison.OrdinalIgnoreCase) && version == 1)
        {
            var sheet = data.GetProperty("sheet_id").GetGuid().ToString("N");
            var sources = new Dictionary<string, Asset>(StringComparer.Ordinal);
            foreach (var frame in data.GetProperty("frames").EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                var file = frame.GetProperty("file").GetString();
                if (!Project.Relative(file)) throw new InvalidDataException("Ruta SpriteLab inválida.");
                if (!sources.TryGetValue(file!, out var asset))
                    sources[file!] = asset = await catalog.ReadAsset(Path.Combine(root, file!), sheet, "frame", "default", token);
                double[]? pivot = frame.TryGetProperty("anchor_x", out var x) && x.ValueKind == JsonValueKind.Number
                    ? [x.GetDouble(), frame.GetProperty("anchor_y").GetDouble()] : null;
                assets.Add(asset with
                {
                    Id = sheet + "/" + Int(frame, "cell"),
                    Pivot = pivot,
                    SourceRect = [Int(frame, "x"), Int(frame, "y"), Int(frame, "width"), Int(frame, "height")]
                });
            }
            if (data.TryGetProperty("animations", out var animations) && animations.ValueKind == JsonValueKind.Array)
                foreach (var clip in animations.EnumerateArray())
                    foreach (var track in clip.GetProperty("tracks").EnumerateArray())
                        clips.Add(new(clip.GetProperty("id").GetString() + "/" + track.GetProperty("direction").GetString(),
                            track.GetProperty("frames").EnumerateArray().Select(f => new Frame(sheet + "/" + Int(f, "cell"), checked((int)Math.Max(1, Math.Round(f.GetProperty("duration_ms").GetDouble(), MidpointRounding.AwayFromZero))))).ToArray()));
        }
        else if (Path.GetFileName(manifest).Equals("project.spritelab.json", StringComparison.OrdinalIgnoreCase) && version is 1 or 7)
        {
            var cells = new Dictionary<Guid, string>();
            foreach (var sheet in data.GetProperty("assets").EnumerateArray())
            {
                var id = sheet.GetProperty("id").GetGuid().ToString("N");
                var a = await catalog.ReadAsset(Path.Combine(root, "sources", id + ".png"), id, "sheet", "default", token);
                if (!string.Equals(a.Sha256, sheet.GetProperty("sha256").GetString(), StringComparison.OrdinalIgnoreCase) ||
                    a.Width != Int(sheet, "width") || a.Height != Int(sheet, "height"))
                    throw new InvalidDataException($"Fuente SpriteLab modificada: {id}");
                assets.Add(a);
                if (sheet.TryGetProperty("cell_width", out var cw) && cw.ValueKind == JsonValueKind.Number)
                {
                    int w = cw.GetInt32(), h = Int(sheet, "cell_height");
                    if (w <= 0 || h <= 0 || a.Width % w != 0 || a.Height % h != 0 || (long)(a.Width / w) * (a.Height / h) > 65536 - assets.Count)
                        throw new InvalidDataException("Cuadrícula SpriteLab inválida.");
                    var anchors = Points(sheet, "anchors"); var offsets = Points(sheet, "offsets");
                    for (int cell = 0; cell < a.Width / w * (a.Height / h); cell++)
                    {
                        token.ThrowIfCancellationRequested();
                        var pivot = anchors.GetValueOrDefault(cell);
                        assets.Add(a with
                        {
                            Id = id + "/" + cell,
                            Category = "frame",
                            SourceRect = [cell % (a.Width / w) * w, cell / (a.Width / w) * h, w, h],
                            Pivot = pivot == null ? null : [pivot[0], pivot[1]],
                            Offset = offsets.GetValueOrDefault(cell)
                        });
                    }
                }
            }
            if (version == 7)
            {
                var animation = data.GetProperty("animation_data");
                foreach (var f in animation.GetProperty("frames").EnumerateArray())
                    cells.Add(f.GetProperty("id").GetGuid(), f.GetProperty("sheet_id").GetGuid().ToString("N") + "/" + Int(f, "cell"));
                foreach (var clip in animation.GetProperty("clips").EnumerateArray())
                    foreach (var track in clip.GetProperty("tracks").EnumerateArray())
                    {
                        var fps = track.TryGetProperty("fps", out var rate) && rate.ValueKind == JsonValueKind.Number ? rate.GetInt32() : 8;
                        if (fps <= 0) throw new InvalidDataException("FPS inválidos.");
                        var times = track.TryGetProperty("durations_ms", out var ds) && ds.ValueKind == JsonValueKind.Array ? ds.EnumerateArray().ToArray() : [];
                        var frames = track.GetProperty("frame_ids").EnumerateArray().Select((f, i) => new Frame(cells[f.GetGuid()],
                            i < times.Length && times[i].ValueKind == JsonValueKind.Number ? times[i].GetInt32() : (int)Math.Round(1000d / fps))).ToArray();
                        clips.Add(new(clip.GetProperty("id").GetString() + "/" + track.GetProperty("direction").GetString(), frames));
                    }
            }
        }
        else throw new InvalidDataException("Versión SpriteLab sin compatibilidad verificada. Usa la exportación sprites.json v1.");
        var next = project with
        {
            Assets = project.Assets.Concat(assets).OrderBy(a => a.Id, StringComparer.Ordinal).ToArray(),
            Animations = (project.Animations ?? []).Concat(clips).ToArray()
        };
        next.Validate();
        return next;
    }
    private static Dictionary<int, int[]> Points(JsonElement sheet, string key) =>
        sheet.TryGetProperty(key, out var items) && items.ValueKind == JsonValueKind.Array
            ? items.EnumerateArray().ToDictionary(f => Int(f, "cell"), f => new[] { Int(f, "x"), Int(f, "y") }) : [];
    private static int Int(JsonElement item, string key) => item.GetProperty(key).GetInt32();
}

using System.Text.Json;
using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Atlas compartidos. El anclaje de cada pose mantiene los pies en el suelo.</summary>
internal static class WizardSprites
{
    public const int Columns = WizardDirectionalAtlas.Columns, Rows = WizardDirectionalAtlas.Rows;
    public const int Poses = WizardDirectionalAtlas.Poses, Directions = WizardDirectionalAtlas.Directions;
    internal const int SourceColumns = 4, SourceRows = 4;
    private static readonly Dictionary<WizardType, Atlas> Cache = [];
    private static readonly Dictionary<WizardType, Atlas> Sources = [];
    private static readonly Dictionary<WizardType, WizardAtlasJobs.Job> Pending = [];
    private static AtlasSpec[]? _specs;
    private static Shader? _shader;

    internal sealed record FrameSpec(float AnchorX, float AnchorY);
    internal sealed record AtlasSpec(WizardType Type, string Texture, int Width, int Height, float PixelSize,
        FrameSpec[] Frames, FrameSpec[]? CastOrigins = null, FrameSpec[][]? EyeAnchors = null);
    internal sealed record Atlas(Texture2D Texture, AtlasSpec Spec, AtlasSpec SourceSpec, Texture2D SourceTexture)
    {
        internal bool Directional => Spec.Frames.Length == Directions * Poses;
        public Vector2 Offset(int frame) => WizardSprites.Offset(Spec, frame);
    }

    public static Atlas Load(WizardType type)
    {
        if (Cache.TryGetValue(type, out var cached)) return cached;
        Request(type);
        return LoadSource(type);
    }

    internal static void Request(WizardType type)
    {
        if (Cache.ContainsKey(type)) return;
        if (!Pending.ContainsKey(type))
            Pending.Add(type, WizardAtlasJobs.Enqueue(() =>
            {
                var source = LoadSource(type);
                using var pixels = source.SourceTexture.GetImage()
                    ?? throw new InvalidDataException($"No se pudo leer el atlas de {type}.");
                return WizardDirectionalAtlas.Capture(pixels, source.SourceSpec, source.SourceSpec.CastOrigins!,
                    type == WizardType.Balanced ? WizardOutfitParts.Load().StaffAnchors(default) : null);
            }, (texture, spec) =>
            {
                var source = Sources[type];
                Cache.Add(type, new(texture, spec, source.SourceSpec, source.SourceTexture));
            }));
    }

    // Los retratos no necesitan generar 96 celdas de combate para mostrar una sola vista.
    internal static Atlas LoadSource(WizardType type)
    {
        if (Sources.TryGetValue(type, out var cached)) return cached;
        _specs ??= JsonSerializer.Deserialize<AtlasSpec[]>(Godot.FileAccess.GetFileAsString("res://Assets/Wizards/atlases.json"))
            ?? throw new InvalidDataException("Falta el índice de sprites de magos.");
        var spec = _specs.Single(s => s.Type == type);
        ValidateSource(spec);
        Texture2D original;
        if (type == WizardType.Balanced)
        {
            var parts = WizardOutfitParts.Load();
            spec = spec with { CastOrigins = parts.CastOrigins(default) };
            using var pixels = parts.Assemble(spec, default);
            original = ImageTexture.CreateFromImage(pixels);
        }
        else
        {
            var source = ResourceLoader.Load<Texture2D>(spec.Texture)
                ?? throw new InvalidDataException($"No se pudo cargar {spec.Texture}.");
            original = source;
        }
        cached = new(original, spec, spec, original); Sources.Add(type, cached);
        return cached;
    }

    internal static bool PreparationReady()
    {
        bool ready = true;
        foreach (var type in Enum.GetValues<WizardType>())
        {
            Request(type);
            Pending.GetValueOrDefault(type)?.ThrowIfFailed();
            ready &= Cache.ContainsKey(type);
        }
        return ready;
    }

    internal static int FrameColumns(AtlasSpec spec) => spec.Frames.Length == Directions * Poses ? Columns : SourceColumns;
    internal static int FrameRows(AtlasSpec spec) => spec.Frames.Length == Directions * Poses ? Rows : SourceRows;
    internal static Vector2 Offset(AtlasSpec spec, int frame) => new(
        spec.Width / (FrameColumns(spec) * 2f) - spec.Frames[frame].AnchorX,
        spec.Frames[frame].AnchorY - spec.Height / (FrameRows(spec) * 2f));

    private static void ValidateSource(AtlasSpec spec)
    {
        if (spec.Width <= 0 || spec.Height <= 0 || spec.Frames.Length != SourceColumns * SourceRows ||
            !float.IsFinite(spec.PixelSize) || spec.PixelSize <= 0 ||
            spec.Frames.Any(p => p == null || !float.IsFinite(p.AnchorX) || !float.IsFinite(p.AnchorY) ||
                p.AnchorX < 0 || p.AnchorY < 0 || p.AnchorX > spec.Width / (float)SourceColumns || p.AnchorY > spec.Height / (float)SourceRows) ||
            spec.CastOrigins is not { Length: SourceRows } origins || origins.Any(p => p == null ||
                !float.IsFinite(p.AnchorX) || !float.IsFinite(p.AnchorY) || p.AnchorX < 0 || p.AnchorY < 0 ||
                p.AnchorX >= spec.Width / (float)SourceColumns || p.AnchorY >= spec.Height / (float)SourceRows))
            throw new InvalidDataException($"Atlas de mago inválido: {spec.Type}.");
        if (spec.EyeAnchors is not { Length: SourceColumns * SourceRows } eyes ||
            eyes.Where((p, i) => p == null || p.Length != (i / SourceColumns == 2 ? 0 : i / SourceColumns == 0 ? 2 : 1)).Any() ||
            eyes.Any(p => p.Any(e => e == null || !float.IsFinite(e.AnchorX) || !float.IsFinite(e.AnchorY) ||
                e.AnchorX < 0 || e.AnchorY < 0 || e.AnchorX >= spec.Width / (float)SourceColumns || e.AnchorY >= spec.Height / (float)SourceRows)))
            throw new InvalidDataException($"Anclajes de ojos inválidos: {spec.Type}.");
    }

    public static ShaderMaterial Material(Texture2D texture, int team)
    {
        _shader ??= ResourceLoader.Load<Shader>("res://Assets/Wizards/team-cloth.gdshader")
            ?? throw new InvalidDataException("Falta el shader de colores de equipo.");
        var material = new ShaderMaterial { Shader = _shader };
        SetTexture(material, texture);
        material.SetShaderParameter("team_color", team == 0 ? Ui.Blue : Ui.Red);
        return material;
    }

    public static void SetTexture(ShaderMaterial material, Texture2D texture)
    {
        using var value = Variant.From(texture);
        material.SetShaderParameter("atlas", value);
    }

    public static void ClearCache()
    {
        WizardAtlasJobs.Clear();
        WizardOutfitCache.Clear();
        foreach (var atlas in Cache.Values) atlas.Texture.Dispose();
        foreach (var atlas in Sources.Values) atlas.SourceTexture.Dispose();
        Cache.Clear(); Sources.Clear(); Pending.Clear();
        WizardOutfitParts.ClearCache();
        _shader?.Dispose(); _shader = null;
    }

}

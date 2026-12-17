using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>La composición y sus pruebas comparten el mismo recurso de Godot.
/// Todas las llamadas al motor se hacen antes de enviar los píxeles al trabajador.</summary>
internal sealed class WizardOutfitParts
{
    private static WizardOutfitParts? _loaded;
    private readonly GodotObject _wardrobe;

    private WizardOutfitParts()
    {
        var script = GD.Load<GDScript>("res://Menus/Equipment/WornGear.gd")
            ?? throw new InvalidDataException("Falta el compositor de equipo.");
        _wardrobe = script.New().AsGodotObject()
            ?? throw new InvalidDataException("No se pudo crear el compositor de equipo.");
        if (!_wardrobe.Call("setup").AsBool())
        {
            _wardrobe.Dispose();
            throw new InvalidDataException("El atlas de equipo tiene piezas o anclajes incompletos.");
        }
    }

    internal static WizardOutfitParts Load() => _loaded ??= new();

    internal WizardSprites.FrameSpec[] StaffAnchors(WizardLook look)
    {
        var points = _wardrobe.Call("tips", (int)look.Type, look.Tiers, look.Families).AsVector2Array();
        if (points.Length != WizardSprites.SourceRows * WizardSprites.SourceColumns ||
            points.Any(p => !float.IsFinite(p.X) || !float.IsFinite(p.Y)))
            throw new InvalidDataException("Anclajes del arma incompletos.");
        return points.Select(p => new WizardSprites.FrameSpec(p.X, p.Y)).ToArray();
    }

    internal static WizardSprites.FrameSpec[] CastFrames(WizardSprites.FrameSpec[] points) =>
        Enumerable.Range(0, WizardSprites.SourceRows).Select(row => points[row * WizardSprites.SourceColumns + 3]).ToArray();

    internal WizardSprites.FrameSpec[] CastOrigins(WizardLook look) => CastFrames(StaffAnchors(look));

    internal Image Assemble(WizardSprites.AtlasSpec atlas, WizardLook look)
    {
        var image = _wardrobe.Call("compose", (int)look.Type, look.Tiers, look.Families, look.Stages).AsGodotObject() as Image
            ?? throw new InvalidDataException("No se pudo formar el atlas de equipo.");
        if (image.GetWidth() == atlas.Width && image.GetHeight() == atlas.Height) return image;
        image.Dispose();
        throw new InvalidDataException("Las piezas no corresponden al atlas del mago.");
    }

    internal static void ClearCache()
    {
        _loaded?._wardrobe.Dispose();
        _loaded = null;
    }
}

/// <summary>Conmuta textura y anclajes juntos cuando la apariencia compartida está lista.</summary>
internal sealed class WizardOutfitTexture : IDisposable
{
    private readonly bool _directional;
    internal WizardOutfitTexture(bool directional = true) { _directional = directional; }
    private ImageTexture? _texture;
    private WizardLook _painted;
    private WizardSprites.AtlasSpec? _paintedSpec;
    private WizardOutfitCache.Lease? _displayed, _pending;
    internal WizardSprites.AtlasSpec Spec { get; private set; } = null!;
    private readonly Dictionary<int, ArrayMesh> _eyeMeshes = [];
    internal int Revision { get; private set; }
    internal int Frame(int direction, int pose) =>
        (Spec.Frames.Length == WizardSprites.Directions * WizardSprites.Poses ? direction : WizardDirectionalAtlas.SourceRow(direction))
            * WizardSprites.Poses + pose;

    internal int EyeCount(int frame) => Spec.EyeAnchors![frame].Length;

    internal ArrayMesh EyeMesh(WizardSprites.Atlas atlas, int frame)
    {
        if (ReferenceEquals(Spec, atlas.Spec)) return MythicEyeVisuals.Mesh(atlas, frame);
        if (_eyeMeshes.TryGetValue(frame, out var cached)) return cached;
        return _eyeMeshes[frame] = MythicEyeVisuals.CreateMesh(Spec, atlas.SourceSpec.PixelSize, frame);
    }

    private void ClearEyeMeshes()
    { foreach (var mesh in _eyeMeshes.Values) mesh.Dispose(); _eyeMeshes.Clear(); }

    internal Texture2D Get(WizardSprites.Atlas atlas, WizardLook outfit)
    {
        if (_directional) return GetDirectional(atlas, outfit);
        if (outfit == default) return Display(atlas.SourceTexture, atlas.SourceSpec);
        if (outfit != _painted)
        {
            var parts = WizardOutfitParts.Load();
            var spec = outfit.Source(atlas);
            using var source = parts.Assemble(spec, outfit);
            if (_texture == null) _texture = ImageTexture.CreateFromImage(source);
            else _texture.Update(source);
            _painted = outfit;
            _paintedSpec = spec with { CastOrigins = parts.CastOrigins(outfit) };
        }
        return Display(_texture!, _paintedSpec!);
    }

    private Texture2D GetDirectional(WizardSprites.Atlas atlas, WizardLook look)
    {
        if (look == default)
        {
            _pending?.Dispose(); _pending = null;
            _displayed?.Dispose(); _displayed = null;
            return Display(atlas.Texture, atlas.Spec);
        }
        if (_displayed?.Value.Outfit == look)
        { _pending?.Dispose(); _pending = null; }
        else if (_pending?.Value.Outfit != look)
        { _pending?.Dispose(); _pending = WizardOutfitCache.Acquire(look); }
        if (_pending?.Value.Ready == true)
        {
            _displayed?.Dispose(); _displayed = _pending; _pending = null;
        }
        if (_pending != null)
        {
            var (texture, spec) = _pending.Value.Preview();
            _displayed?.Dispose(); _displayed = null;
            return Display(texture, spec);
        }
        return Display(_displayed!.Value.Texture!, _displayed.Value.Spec!);
    }

    private Texture2D Display(Texture2D texture, WizardSprites.AtlasSpec spec)
    {
        if (!ReferenceEquals(Spec, spec)) { ClearEyeMeshes(); Spec = spec; Revision++; }
        return texture;
    }

    public void Dispose()
    {
        _texture?.Dispose(); _texture = null;
        _pending?.Dispose(); _pending = null;
        _displayed?.Dispose(); _displayed = null;
        ClearEyeMeshes(); _paintedSpec = null;
        _painted = default;
        Revision++;
    }
}

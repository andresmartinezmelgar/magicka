using System.Text.Json;
using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Recortes de las piezas y su posición en cada pose del mago Equilibrado.</summary>
internal sealed class WizardOutfitParts
{
    private const string Index = "res://Assets/Wizards/balanced-parts.json";
    // El cuerpo necesita el atlas base. Cada una de las cuatro ranuras puede usar otro atlas.
    private const int FamilyCacheLimit = 4;
    private static WizardOutfitParts? _loaded;
    private static readonly EquipmentSlot[] Slots = [EquipmentSlot.Boots, EquipmentSlot.Chest, EquipmentSlot.Hat, EquipmentSlot.Weapon];
    private readonly Dictionary<string, (Image Pixels, long LastUse)> _pixels = new(StringComparer.Ordinal);
    private long _lastUse;
    private readonly Specification _spec;
    private readonly Dictionary<(EquipmentSlot, EquipmentFamily?), Piece> _pieces;

    private sealed record Region(int X, int Y, int Width, int Height, int AtX, int AtY);
    private sealed record GripOffset(int X, int Y);
    private sealed record Piece(EquipmentSlot Slot, EquipmentFamily? Family, Region?[] Frames,
        WizardSprites.FrameSpec[]? CastOrigins = null, GripOffset[]? GripOffsets = null, string? Texture = null);
    private sealed record Specification(string Texture, int Width, int Height, Region?[] Body, Piece[] Pieces);

    private WizardOutfitParts(Specification spec)
    {
        _spec = spec;
        _pieces = spec.Pieces.ToDictionary(p => (p.Slot, p.Family));
        if (Slots.Any(slot => !_pieces.ContainsKey((slot, null))))
            throw new InvalidDataException("Faltan piezas base del mago Equilibrado.");
        ValidateFrames(spec.Body);
        foreach (var piece in spec.Pieces)
        {
            ValidateFrames(piece.Frames);
            if (piece.Slot == EquipmentSlot.Weapon && piece.CastOrigins?.Length != WizardSprites.SourceRows)
                throw new InvalidDataException("Faltan anclajes de lanzamiento del arma.");
            if (piece.GripOffsets is { } grips && grips.Length != piece.Frames.Length)
                throw new InvalidDataException("Faltan posiciones de la mano para las poses del pecho.");
        }
    }

    internal static WizardOutfitParts Load()
    {
        if (_loaded != null) return _loaded;
        var spec = JsonSerializer.Deserialize<Specification>(Godot.FileAccess.GetFileAsString(Index))
            ?? throw new InvalidDataException("Falta el índice de piezas del mago Equilibrado.");
        return _loaded = new(spec);
    }

    private Image Pixels(string path)
    {
        if (_pixels.TryGetValue(path, out var cached))
        {
            _pixels[path] = (cached.Pixels, ++_lastUse);
            return cached.Pixels;
        }
        var pixels = new Image();
        try
        {
            if (pixels.LoadWebpFromBuffer(Godot.FileAccess.GetFileAsBytes(path)) != Error.Ok)
                throw new InvalidDataException($"No se pudo cargar {path}.");
            pixels.Convert(Image.Format.Rgba8);
            int width = pixels.GetWidth(), height = pixels.GetHeight();
            if (path == _spec.Texture) ValidateSource(_spec.Body, width, height);
            foreach (var piece in _spec.Pieces)
                if ((piece.Texture ?? _spec.Texture) == path) ValidateSource(piece.Frames, width, height);
            if (path != _spec.Texture && _pixels.Count(p => p.Key != _spec.Texture) >= FamilyCacheLimit)
            {
                var oldest = _pixels.Where(p => p.Key != _spec.Texture).MinBy(p => p.Value.LastUse);
                _pixels.Remove(oldest.Key);
                oldest.Value.Pixels.Dispose();
            }
            _pixels.Add(path, (pixels, ++_lastUse));
            return pixels;
        }
        catch { pixels.Dispose(); throw; }
    }

    private void ValidateFrames(Region?[] frames)
    {
        if (frames.Length != WizardSprites.SourceColumns * WizardSprites.SourceRows)
            throw new InvalidDataException("Número incorrecto de poses para una pieza del mago.");
        foreach (var region in frames)
            if (region != null && (region.Width <= 0 || region.Height <= 0 ||
                region.X < 0 || region.Y < 0 ||
                region.AtX < 0 || region.AtY < 0 || region.AtX + region.Width > _spec.Width || region.AtY + region.Height > _spec.Height))
                throw new InvalidDataException("Recorte de pieza fuera del atlas del mago.");
    }

    private static void ValidateSource(Region?[] frames, int width, int height)
    {
        foreach (var r in frames)
            if (r != null && (r.X > width - r.Width || r.Y > height - r.Height))
                throw new InvalidDataException("Recorte de pieza fuera de la textura de origen.");
    }

    internal IEnumerable<EquipmentFamily> Families(EquipmentSlot slot) =>
        EquipmentCatalogue.FocusedFamilies.Where(family => _pieces.ContainsKey((slot, family)));

    private EquipmentFamily? Supported(EquipmentSlot slot, EquipmentFamily? family) =>
        _pieces.ContainsKey((slot, family)) ? family : null;

    internal EquipmentOutfit Normalize(EquipmentOutfit outfit) => new(
        Supported(EquipmentSlot.Boots, outfit.Boots), Supported(EquipmentSlot.Hat, outfit.Hat),
        Supported(EquipmentSlot.Chest, outfit.Chest), Supported(EquipmentSlot.Weapon, outfit.Weapon));

    internal WizardSprites.FrameSpec[] CastOrigins(EquipmentOutfit outfit)
    {
        var origins = _pieces[(EquipmentSlot.Weapon, outfit.Weapon)].CastOrigins!;
        var grips = _pieces[(EquipmentSlot.Chest, outfit.Chest)].GripOffsets;
        if (grips == null) return origins;
        return origins.Select((point, row) =>
        {
            var grip = grips[row * WizardSprites.SourceColumns + 3];
            return new WizardSprites.FrameSpec(point.AnchorX + grip.X, point.AnchorY + grip.Y);
        }).ToArray();
    }

    internal WizardSprites.FrameSpec[] StaffAnchors(EquipmentOutfit outfit)
    {
        var weapon = _pieces[(EquipmentSlot.Weapon, outfit.Weapon)];
        var grips = _pieces[(EquipmentSlot.Chest, outfit.Chest)].GripOffsets;
        var cast = CastOrigins(outfit);
        return weapon.Frames.Select((region, frame) =>
        {
            if (frame % WizardSprites.Poses == 3) return cast[frame / WizardSprites.Poses];
            if (region == null) return cast[frame / WizardSprites.Poses];
            return new WizardSprites.FrameSpec(region.AtX - frame % WizardSprites.SourceColumns * (_spec.Width / (float)WizardSprites.SourceColumns)
                + region.Width * .5f + (grips?[frame].X ?? 0),
                region.AtY - frame / WizardSprites.SourceColumns * (_spec.Height / (float)WizardSprites.SourceRows)
                + Math.Min(20, region.Height * .1f) + (grips?[frame].Y ?? 0));
        }).ToArray();
    }

    internal Image Assemble(WizardSprites.AtlasSpec atlas, EquipmentOutfit outfit)
    {
        if (atlas.Width != _spec.Width || atlas.Height != _spec.Height)
            throw new InvalidDataException("El tamaño de las piezas no coincide con el atlas del mago.");
        var image = Image.CreateEmpty(atlas.Width, atlas.Height, false, Image.Format.Rgba8);
        try
        {
            image.Fill(Colors.Transparent);
            var chest = _pieces[(EquipmentSlot.Chest, outfit.Chest)];
            // El arma se dibuja detrás de la mano. Cada ranura aporta una única pieza.
            Paint(image, _pieces[(EquipmentSlot.Weapon, outfit.Weapon)], chest.GripOffsets);
            Paint(image, _pieces[(EquipmentSlot.Boots, outfit.Boots)]);
            Paint(image, chest);
            Paint(image, _spec.Body, _spec.Texture);
            Paint(image, _pieces[(EquipmentSlot.Hat, outfit.Hat)]);
            return image;
        }
        catch { image.Dispose(); throw; }
    }

    private void Paint(Image image, Piece piece, GripOffset[]? grips = null) =>
        Paint(image, piece.Frames, piece.Texture ?? _spec.Texture, grips);

    private void Paint(Image image, Region?[] frames, string texture, GripOffset[]? grips = null)
    {
        var pixels = Pixels(texture);
        for (int i = 0; i < frames.Length; i++)
            if (frames[i] is { } r)
            {
                var grip = grips?[i];
                image.BlendRect(pixels, new Rect2I(r.X, r.Y, r.Width, r.Height),
                    new Vector2I(r.AtX + (grip?.X ?? 0), r.AtY + (grip?.Y ?? 0)));
            }
    }

    internal static void ClearCache()
    {
        if (_loaded != null)
            foreach (var entry in _loaded._pixels.Values) entry.Pixels.Dispose();
        _loaded = null;
    }
}

/// <summary>Conmuta textura y anclajes juntos cuando la apariencia compartida está lista.</summary>
internal sealed class WizardOutfitTexture : IDisposable
{
    private readonly bool _directional;
    internal WizardOutfitTexture(bool directional = true) { _directional = directional; }
    private ImageTexture? _texture;
    private EquipmentOutfit _requested, _painted;
    private bool _custom;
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

    internal Texture2D Get(WizardSprites.Atlas atlas, EquipmentOutfit outfit)
    {
        if (_directional) return GetDirectional(atlas, outfit);
        if (atlas.Spec.Type != WizardType.Balanced)
        {
            _requested = default;
            _custom = false;
            return Display(atlas.SourceTexture, atlas.SourceSpec);
        }
        if (_requested == outfit) return Display(_custom ? _texture! : atlas.SourceTexture,
            _custom ? _paintedSpec! : atlas.SourceSpec);

        var parts = WizardOutfitParts.Load();
        var look = parts.Normalize(outfit);
        if (look != default && look != _painted)
        {
            using var source = parts.Assemble(atlas.SourceSpec, look);
            if (_texture == null) _texture = ImageTexture.CreateFromImage(source);
            else _texture.Update(source);
            _painted = look; _paintedSpec = atlas.SourceSpec with { CastOrigins = parts.CastOrigins(look) };
        }
        _custom = look != default;
        _requested = outfit;
        return Display(_custom ? _texture! : atlas.SourceTexture, _custom ? _paintedSpec! : atlas.SourceSpec);
    }

    private Texture2D GetDirectional(WizardSprites.Atlas atlas, EquipmentOutfit outfit)
    {
        var look = atlas.Spec.Type == WizardType.Balanced ? WizardOutfitParts.Load().Normalize(outfit) : default;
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
        // Mientras se genera, conservar un conjunto coherente de arte, pies, ojos y báculo.
        return _displayed != null ? Display(_displayed.Value.Texture!, _displayed.Value.Spec!)
            : Display(atlas.Texture, atlas.Spec);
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
        _requested = _painted = default;
        _custom = false; Revision++;
    }
}

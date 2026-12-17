using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Comparte los giros por apariencia; conserva solo dos apariencias sin usuarios.</summary>
internal static class WizardOutfitCache
{
    private const int UnusedLimit = 2;
    private static readonly Dictionary<WizardLook, Entry> Entries = [];
    private static long _lastUse;

    internal sealed class Entry(WizardLook outfit)
    {
        internal readonly WizardLook Outfit = outfit;
        internal WizardAtlasJobs.Job Job = null!;
        internal ImageTexture? Texture;
        internal WizardSprites.AtlasSpec? Spec;
        internal int Users;
        internal long LastUse;
        internal bool Ready => Texture != null;
        private WizardDirectionalAtlas.Input? _source;
        private ImageTexture? _preview;
        private WizardSprites.AtlasSpec? _previewSpec;

        // Una sola composición por aspecto. Si el giro aún no está listo,
        // mostrar sus 16 poses fuente con el arma y los anclajes ya cambiados.
        internal WizardDirectionalAtlas.Input Capture()
        {
            if (_source != null) return _source;
            var parts = WizardOutfitParts.Load();
            var spec = WizardSprites.LoadSource(Outfit.Type).SourceSpec;
            using var source = parts.Assemble(spec, Outfit);
            var anchors = parts.StaffAnchors(Outfit);
            return _source = WizardDirectionalAtlas.Capture(source, spec, WizardOutfitParts.CastFrames(anchors), anchors);
        }

        internal (Texture2D, WizardSprites.AtlasSpec) Preview()
        {
            if (_preview == null)
            {
                var input = Capture();
                _previewSpec = input.Spec with { CastOrigins = input.CastOrigins };
                using var image = Image.CreateFromData(input.Spec.Width, input.Spec.Height, false, Image.Format.Rgba8, input.Pixels);
                _preview = ImageTexture.CreateFromImage(image);
            }
            return (_preview, _previewSpec!);
        }
        internal void DiscardPreview()
        {
            _source = null;
            _preview?.Dispose(); _preview = null; _previewSpec = null;
        }
        internal void Commit(ImageTexture texture, WizardSprites.AtlasSpec spec)
        {
            Texture = texture; Spec = spec;
            // El Sprite conserva la referencia nativa hasta el siguiente dibujo.
            // Liberar la de la caché evita retener otro atlas por cada mago.
            _source = null; _preview = null; _previewSpec = null;
        }
    }

    internal sealed class Lease(Entry entry) : IDisposable
    {
        internal Entry Value { get; } = entry;
        private bool _disposed;
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true; Value.Users--; Value.LastUse = ++_lastUse;
            if (Value.Users == 0 && !Value.Ready)
            {
                Value.Job.Cancel();
                if (Entries.GetValueOrDefault(Value.Outfit) == Value) Entries.Remove(Value.Outfit);
            }
            if (Value.Users == 0) Value.DiscardPreview();
            Trim();
        }
    }

    internal static Lease Acquire(WizardLook outfit)
    {
        if (outfit == default) throw new ArgumentException("La apariencia base no necesita una textura propia.", nameof(outfit));
        if (!Entries.TryGetValue(outfit, out var entry))
        {
            entry = new(outfit); Entries.Add(outfit, entry);
            entry.Job = WizardAtlasJobs.Enqueue(entry.Capture, entry.Commit);
        }
        entry.Users++; entry.LastUse = ++_lastUse;
        Trim(); return new(entry);
    }

    private static void Trim()
    {
        while (Entries.Values.Count(e => e.Users == 0) > UnusedLimit)
        {
            var oldest = Entries.Values.Where(e => e.Users == 0).MinBy(e => e.LastUse)!;
            Entries.Remove(oldest.Outfit); oldest.Job.Cancel(); oldest.Texture?.Dispose();
        }
    }

    internal static void Clear()
    {
        foreach (var entry in Entries.Values) { entry.Job.Cancel(); entry.DiscardPreview(); entry.Texture?.Dispose(); }
        Entries.Clear();
    }
}

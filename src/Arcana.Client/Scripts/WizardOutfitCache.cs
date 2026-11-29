using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Comparte los giros por apariencia; conserva solo dos apariencias sin usuarios.</summary>
internal static class WizardOutfitCache
{
    private const int UnusedLimit = 2;
    private static readonly Dictionary<EquipmentOutfit, Entry> Entries = [];
    private static long _lastUse;

    internal sealed class Entry(EquipmentOutfit outfit)
    {
        internal readonly EquipmentOutfit Outfit = outfit;
        internal WizardAtlasJobs.Job Job = null!;
        internal ImageTexture? Texture;
        internal WizardSprites.AtlasSpec? Spec;
        internal int Users;
        internal long LastUse;
        internal bool Ready => Texture != null;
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
            Trim();
        }
    }

    internal static Lease Acquire(EquipmentOutfit outfit)
    {
        var parts = WizardOutfitParts.Load();
        outfit = parts.Normalize(outfit);
        if (outfit == default) throw new ArgumentException("La apariencia base no necesita una textura propia.", nameof(outfit));
        if (!Entries.TryGetValue(outfit, out var entry))
        {
            entry = new(outfit); Entries.Add(outfit, entry);
            entry.Job = WizardAtlasJobs.Enqueue(() =>
            {
                var atlas = WizardSprites.LoadSource(WizardType.Balanced);
                using var source = parts.Assemble(atlas.SourceSpec, outfit);
                return WizardDirectionalAtlas.Capture(source, atlas.SourceSpec,
                    parts.CastOrigins(outfit), parts.StaffAnchors(outfit));
            }, (texture, spec) => { entry.Texture = texture; entry.Spec = spec; });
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
        foreach (var entry in Entries.Values) { entry.Job.Cancel(); entry.Texture?.Dispose(); }
        Entries.Clear();
    }
}

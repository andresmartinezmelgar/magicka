namespace Arcana.Core;

public sealed record TouchPosition(float X, float Y);
public sealed record TouchSettings
{
    public float Size { get; init; } = 1;
    public float Spacing { get; init; } = 1;
    public float DeadZone { get; init; } = 12f / 82;
    public float Sensitivity { get; init; } = 1;
    public bool LeftHanded { get; init; }
    public Dictionary<string, TouchPosition> Positions { get; init; } = new(StringComparer.Ordinal);
    public Dictionary<string, float> ControlScales { get; init; } = new(StringComparer.Ordinal);
    public HashSet<string> HiddenControls { get; init; } = new(StringComparer.Ordinal);
    public bool Hidden(string name) => HiddenControls?.Contains(name) == true;
    public float LayoutScale { get; init; } = 1;
    // Factores del ajuste que se fijan al editar una distribución individual.
    public float PanelLayoutScale { get; init; } = 1;
    public float EquipmentLayoutScale { get; init; }
    public const float MinimumControlScale = .65f, MaximumControlScale = 1.65f;
    public float ControlScale(string name) => ControlScales != null && ControlScales.TryGetValue(name, out float value)
        ? Limit(value, MinimumControlScale, MaximumControlScale, 1) : 1;

    public TouchSettings Normalize() => this with
    {
        Size = Limit(Size, .75f, 1.3f, 1), Spacing = Limit(Spacing, .8f, 1.25f, 1),
        DeadZone = Limit(DeadZone, .05f, .35f, 12f / 82), Sensitivity = Limit(Sensitivity, .6f, 1.8f, 1),
        LayoutScale = Limit(LayoutScale, .45f, 1, 1),
        PanelLayoutScale = Limit(PanelLayoutScale, .45f, 1, 1),
        EquipmentLayoutScale = EquipmentLayoutScale > 0 ? Limit(EquipmentLayoutScale, .01f, 1, 1) : 0,
        HiddenControls = new((HiddenControls ?? []).Where(k => !string.IsNullOrWhiteSpace(k) && k.Length < 64), StringComparer.Ordinal),
        ControlScales = (ControlScales ?? []).Where(p => p.Key.Length is > 0 and < 64 && float.IsFinite(p.Value))
            .ToDictionary(p => p.Key, p => Limit(p.Value, MinimumControlScale, MaximumControlScale, 1), StringComparer.Ordinal),
        Positions = (Positions ?? []).Where(p => p.Key.Length < 64 && p.Value != null && float.IsFinite(p.Value.X) && float.IsFinite(p.Value.Y))
            .ToDictionary(p => p.Key, p => new TouchPosition(Math.Clamp(p.Value.X, 0, 1), Math.Clamp(p.Value.Y, 0, 1)), StringComparer.Ordinal)
    };
    private static float Limit(float value, float min, float max, float fallback) => float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}

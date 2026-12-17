using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Transformaciones locales de los paneles informativos. No cambian la simulación.</summary>
internal sealed class GameplayHudCustomization
{
    private readonly record struct Layout(Control Widget, Vector2 Home, Vector2 Scale, Vector2 AppliedScale, Vector2 AppliedPosition);
    private readonly Dictionary<string, Layout> _layouts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _hidden = new(StringComparer.Ordinal);

    internal void Apply(List<TouchHudArea> areas, TouchSettings settings, Vector2 screen, bool editor, float panelFit)
    {
        if (screen.X < 1 || screen.Y < 1) return;
        var viewport = new ScreenRect(0, 0, screen.X, screen.Y);
        var occupied = new List<ScreenRect>(areas.Count);
        foreach (var fixedArea in areas)
            if (fixedArea.Widget == null && fixedArea.OccupiesSpace(settings, editor))
                occupied.Add(TouchHudLayout.Rect(fixedArea.Bounds));

        // Primero las posiciones elegidas y luego los paneles automáticos.
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < areas.Count; i++)
        {
            var area = areas[i];
            if (area.Widget is not { } widget || !GodotObject.IsInstanceValid(widget)) continue;
            bool saved = settings.Positions.TryGetValue(area.Name, out var position);
            if (saved != (pass == 0)) continue;
            bool hidden = settings.Hidden(area.Name);
            if (editor) { widget.Show(); widget.Modulate = new(1, 1, 1, hidden ? .3f : 1); }
            else if (hidden) { if (widget.Visible) _hidden.Add(area.Name); widget.Hide(); }
            else if (_hidden.Remove(area.Name)) widget.Show();

            var bounds = widget.GetGlobalRect();
            if (bounds.Size.X <= 0 || bounds.Size.Y <= 0) continue;
            var scale = widget.Scale;
            if (scale.X <= 0 || scale.Y <= 0) continue;
            var home = bounds.Position;
            // Una nueva resolución puede restaurar solo parte de la geometría.
            // Separar escala y origen evita multiplicar la escala en cada reentrada.
            if (_layouts.TryGetValue(area.Name, out var prior) && prior.Widget == widget)
            {
                if (scale.IsEqualApprox(prior.AppliedScale)) scale = prior.Scale;
                if (home.IsEqualApprox(prior.AppliedPosition)) home = prior.Home;
            }
            float factor = settings.ControlScale(area.Name) * panelFit;
            Vector2 original = bounds.Size * scale / widget.Scale;
            var center = saved ? new Vector2(position!.X * screen.X, position.Y * screen.Y) : home + original / 2;
            var size = original * factor;
            var desired = new Rect2(center - size / 2, size);
            if (area.OccupiesSpace(settings, editor))
            {
                // Solo reducir temporalmente si el tamaño solicitado ya no cabe.
                ScreenRect safe;
                bool fits;
                while (!(fits = ScreenPlacement.TryPlace(TouchHudLayout.Rect(desired), viewport, occupied, out safe)))
                {
                    if (factor < .1f) break;
                    factor *= .9f;
                    size = original * factor;
                    desired = new(center - size / 2, size);
                }
                if (fits)
                {
                    desired = TouchHudLayout.Rect(safe);
                    occupied.Add(safe);
                }
            }
            if (!widget.Scale.IsEqualApprox(scale * factor)) widget.Scale = scale * factor;
            if (!widget.GlobalPosition.IsEqualApprox(desired.Position)) widget.GlobalPosition = desired.Position;
            var actual = widget.GetGlobalRect();
            _layouts[area.Name] = new(widget, home, scale, widget.Scale, actual.Position);
            areas[i] = area with { Bounds = actual };
        }
    }
}

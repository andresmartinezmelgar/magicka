using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Círculo del objetivo sobre el suelo, proyectado con la cámara real del escenario.</summary>
public partial class TutorialObjectiveMarker : Control
{
    private const int Segments = 64;
    private readonly Vector2[] _ring = new Vector2[Segments + 1];
    private float? _progress;
    private bool _completed;

    public override void _Ready()
    {
        Name = "TutorialObjective";
        MouseFilter = MouseFilterEnum.Ignore;
        Ui.Full(this);
        Hide();
    }

    internal void ShowTarget(Camera3D camera, V2 center, float radius, float? progress, bool completed)
    {
        if (camera.IsPositionBehind(ArenaRenderer.World(center, .05f))) { Hide(); return; }
        for (int i = 0; i <= Segments; i++)
        {
            // El arco empieza arriba y avanza según el contacto válido.
            float angle = -Mathf.Pi / 2 + i * Mathf.Tau / Segments;
            var point = center + new V2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            _ring[i] = camera.UnprojectPosition(ArenaRenderer.World(point, .05f)) - GlobalPosition;
        }
        _progress = progress;
        _completed = completed;
        Show();
        QueueRedraw();
    }

    public override void _Draw()
    {
        var outline = new Color("101923");
        var done = new Color("7bf2ad");
        DrawPolyline(_ring, outline, 8, true);
        DrawPolyline(_ring, _completed ? done : Ui.Gold, 4, true);
        if (_completed || _progress is not { } progress || progress <= 0) return;
        int count = Math.Clamp((int)(progress * Segments) + 1, 2, _ring.Length);
        DrawPolyline(_ring[..count], done, 5, true);
    }
}

using Godot;

namespace Arcana.Client;

internal partial class TouchEditorOverlay : Control
{
    internal const float GripSize = 20;
    internal Rect2 Target;
    private Vector2? _column, _row;
    internal void ClearGuides() { _column = _row = null; QueueRedraw(); }
    internal void Align(Rect2 actual, IEnumerable<Vector2> centers)
    {
        ClearGuides();
        var center = actual.GetCenter();
        foreach (var other in centers)
        {
            if (Math.Abs(center.X - other.X) < .05f &&
                (_column == null || center.DistanceSquaredTo(other) < center.DistanceSquaredTo(_column.Value))) _column = other;
            if (Math.Abs(center.Y - other.Y) < .05f &&
                (_row == null || center.DistanceSquaredTo(other) < center.DistanceSquaredTo(_row.Value))) _row = other;
        }
    }
    internal Rect2 Grip
    {
        get
        {
            float side = Math.Min(GripSize, Math.Min(Target.Size.X, Target.Size.Y) * .4f);
            return new(Target.End - Vector2.One * side, Vector2.One * side);
        }
    }
    public override void _Draw()
    {
        var center = Target.GetCenter();
        var ink = new Color("81edff");
        foreach (var anchor in new[] { _column, _row })
            if (anchor is { } endpoint)
            {
                DrawLine(center, endpoint, new Color("112941"), 3, true);
                DrawLine(center, endpoint, ink, 1.5f, true);
                DrawCircle(endpoint, 3, ink);
            }
        DrawRect(Target.Grow(3), Ui.Gold, false, 2);
        DrawRect(Grip, new Color("243a55")); DrawRect(Grip, Ui.Gold, false, 2);
        DrawLine(Grip.Position + Grip.Size * new Vector2(.25f, .75f), Grip.Position + Grip.Size * new Vector2(.75f, .25f), Ui.Gold, 2, true);
    }
}

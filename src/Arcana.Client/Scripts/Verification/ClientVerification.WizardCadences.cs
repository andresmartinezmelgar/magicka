using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class ClientVerification
{
    private bool CheckWizardCadences()
    {
        static void Check(bool value, string detail)
        { if (!value) throw new InvalidDataException("WIZARD_CADENCE_FAILED: " + detail); }
        foreach (int fps in new[] { 30, 60, 90, 120, 144 })
        foreach (int sampleRate in new[] { 20, 60 })
        foreach (bool jitter in new[] { false, true })
        {
            double delay = sampleRate == 60 ? 1 / 60.0 : .075;
            float dt = 1f / fps;
            var player = VisualFixture.Create("none").Players[0] with
            {
                WizardType = WizardType.Balanced, Position = V2.Zero, Equipment = null,
                // El apuntado queda una vista a la derecha de la marcha.
                Facing = new(MathF.Sin(MathF.PI / 12), MathF.Cos(MathF.PI / 12)),
                Casting = false, Alive = true, Frozen = 0, Stunned = false
            };
            var visual = new WizardVisual(); AddChild(visual); visual.Build(player, true);
            try
            {
                // La pantalla de carga dibuja varios fotogramas sin avanzar el mundo.
                for (int frame = 0; frame < 9; frame++)
                    visual.Update(player, dt, 0, _runtime.Renderer.Camera, 0, delay);
                int packet = 0;
                var steps = new HashSet<int>();
                for (int frame = 1; frame <= fps * 3; frame++)
                {
                    double now = frame / (double)fps;
                    double Arrival(int next) => next / (double)sampleRate + (jitter ? Math.Sin(next * 2.17) * .012 : 0);
                    // Pérdida breve de muestras; nunca se extrapola la posición.
                    if (now is < 1.2 or > 1.38)
                        while (Arrival(packet + 1) <= now + .000001) packet++;
                    double time = packet / (double)sampleRate;
                    player = player with { Position = new(0, (float)Math.Min(time, 2) * 6.2f) };
                    visual.Update(player, dt, (float)now, _runtime.Renderer.Camera, time, delay);
                    if (now is > .4 and < 1.1 or > 1.5 and < 1.9)
                    {
                        Check(visual.Sprite.Frame / WizardSprites.Poses == 0,
                            $"alterna marcha/apuntado a {fps} FPS y {sampleRate} muestras/s (jitter={jitter}).");
                        steps.Add(visual.Sprite.Frame % WizardSprites.Poses);
                    }
                    if (now is > 1.22 and < 1.38)
                        Check(visual.Sprite.Frame / WizardSprites.Poses == 0, "perder una muestra cambia la orientación.");
                    if (now > 2.3) Check(visual.Sprite.Frame % WizardSprites.Poses == 0, "sigue caminando al parar.");
                }
                Check(steps.SetEquals(new[] { 0, 1 }), "no conserva los dos pasos de marcha.");
                // La activación reutiliza el mago con un reloj y una vida nuevos.
                player = player with { Position = new(2, 3), Facing = new(-1, 0), Deaths = player.Deaths + 1 };
                visual.ResetForReuse(player, 10, delay);
                visual.Update(player, dt, 10, _runtime.Renderer.Camera, 10, delay);
                Check(visual.Sprite.Frame / WizardSprites.Poses == 18 && visual.Position == ArenaRenderer.World(player.Position),
                    "la nueva partida conserva orientación o desplazamiento de la carga.");
                for (int frame = 1; frame <= fps / 3; frame++)
                    visual.Update(player with { Casting = true, Facing = new(1, 0) }, dt, 10,
                        _runtime.Renderer.Camera, 10, delay);
                Check(visual.Sprite.Frame / WizardSprites.Poses == 6 && visual.Sprite.Frame % WizardSprites.Poses == 3,
                    "el apuntado de lanzamiento deja de funcionar después del reinicio.");
            }
            finally { visual.QueueFree(); }
        }
        GD.Print("WIZARD_CADENCE_OK: inicio, carga, 30/60/90/120/144 FPS, muestras a 20/60 Hz, jitter, pérdida, parada, nueva vida y apuntado.");
        return true;
    }
}

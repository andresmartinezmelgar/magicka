using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>
/// Proyecciones de una única vista original. Nunca mezcla dos caras ni fuerza
/// pies, cabeza y arma hacia anclajes pertenecientes a otro dibujo.
/// </summary>
internal static class WizardDirectionalAtlas
{
    internal const int Directions = 24, Poses = 4, Columns = 8, Rows = 12, FrameSize = 160;
    private const float Padding = 24;
    private const float GroundMargin = 6; // Margen bajo los pies en los PNG originales.
    private static readonly int[] SourceRows = [0, 3, 2, 1]; // Sur, este, norte, oeste.

    internal static int SourceRow(int direction) => SourceRows[((direction + 3) / 6) % 4];
    internal static float Parallax(int direction) => MathF.Sin(((direction + 3) % 6 - 3) * MathF.Tau / Directions);

    internal sealed record Input(byte[] Pixels, WizardSprites.AtlasSpec Spec,
        WizardSprites.FrameSpec[] CastOrigins, WizardSprites.FrameSpec[]? StaffAnchors);
    internal sealed record Result(byte[] Pixels, WizardSprites.AtlasSpec Spec);

    // La zona superior es una placa rígida que incluye sombrero, cara y barba.
    // La columna del báculo también es rígida. El relieve del torso es pequeño,
    // continuo y monótono: no puede plegarse ni invertir el orden de los píxeles.
    internal readonly record struct Projection(float FeetX, float FeetY, float HeadBottom,
        float StaffX, float Depth, float StaffInner, float StaffOuter, float Amount)
    {
        private static float Smooth(float value)
        { value = Math.Clamp(value, 0, 1); return value * value * (3 - 2 * value); }

        internal float Surface(float x, float y)
        {
            float body = Depth * Smooth((FeetY - y) / Math.Max(1, FeetY - HeadBottom));
            float staff = 1 - Smooth((Math.Abs(x - StaffX) - StaffInner) / (StaffOuter - StaffInner));
            return body + (Depth - body) * staff;
        }

        internal float Shift(float x, float y) => Amount * (Surface(x, y) - Surface(FeetX, FeetY));
        internal Vector2 Project(Vector2 point) => new(point.X + Shift(point.X, point.Y), point.Y);

        internal float UnprojectX(float x, float y)
        {
            float body = Depth * Smooth((FeetY - y) / Math.Max(1, FeetY - HeadBottom));
            float offset = Amount * (body - Surface(FeetX, FeetY));
            float staff = Amount * (Depth - body);
            if (staff == 0) return x - offset;
            float source = x;
            // |dShift/dx| <= .166. Ocho iteraciones dejan un error subpíxel
            // incluso en los extremos de +/-45°, sin singularidades por anclaje.
            for (int i = 0; i < 8; i++)
                source = x - offset - staff * (1 - Smooth((Math.Abs(source - StaffX) - StaffInner) / (StaffOuter - StaffInner)));
            return source;
        }

        internal float MinimumJacobian => 1 - Math.Abs(Amount) * Depth * 1.5f / (StaffOuter - StaffInner);
    }

    internal static Projection Projector(WizardSprites.AtlasSpec spec, int direction, int pose,
        WizardSprites.FrameSpec[] castOrigins, WizardSprites.FrameSpec[]? staffAnchors)
    {
        int row = SourceRow(direction), frame = row * Poses + pose;
        float cell = spec.Width / (float)WizardSprites.SourceColumns;
        var feet = spec.Frames[frame];
        var eyes = spec.EyeAnchors![frame];
        float faceY = eyes.Length == 0 ? feet.AnchorY - cell * .51f : eyes.Average(p => p.AnchorY);
        float staffX = staffAnchors?[frame].AnchorX ?? castOrigins[row].AnchorX;
        return new(feet.AnchorX, feet.AnchorY, faceY + cell * .28f, staffX,
            cell * .025f, cell * .02f, cell * .18f, Parallax(direction));
    }

    // Esta copia se toma en el hilo de Godot; el trabajador solo recibe datos propios.
    internal static Input Capture(Image source, WizardSprites.AtlasSpec spec,
        WizardSprites.FrameSpec[] castOrigins, WizardSprites.FrameSpec[]? staffAnchors)
    {
        if (source.IsCompressed() && source.Decompress() != Error.Ok)
            throw new InvalidDataException("No se pudo descomprimir el atlas del mago.");
        source.Convert(Image.Format.Rgba8);
        if (source.GetWidth() != spec.Width || source.GetHeight() != spec.Height)
            throw new InvalidDataException("La imagen de origen no coincide con sus anclajes.");
        return new(source.GetData(), spec, castOrigins, staffAnchors);
    }

    private readonly record struct Pixel(float R, float G, float B, float A)
    {
        internal static Pixel Mix(Pixel a, Pixel b, float t) => new(
            a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
    }

    internal static Result Bake(Input source, CancellationToken cancellation = default)
    {
        var spec = source.Spec;
        var castOrigins = source.CastOrigins;
        var staffAnchors = source.StaffAnchors;
        if (castOrigins.Length != WizardSprites.SourceRows ||
            staffAnchors != null && staffAnchors.Length != WizardSprites.SourceRows * Poses)
            throw new InvalidDataException("Anclajes de origen incorrectos al generar los giros del mago.");
        cancellation.ThrowIfCancellationRequested();
        byte[] input = source.Pixels;
        int sourceWidth = spec.Width, sourceHeight = spec.Height;
        if (sourceWidth <= 0 || sourceHeight <= 0 || input.Length < checked(sourceWidth * sourceHeight * 4))
            throw new InvalidDataException("La imagen de origen no coincide con sus anclajes.");
        float cellWidth = sourceWidth / (float)WizardSprites.SourceColumns;
        float cellHeight = sourceHeight / (float)WizardSprites.SourceRows;
        if (Math.Abs(cellWidth - cellHeight) > .01f)
            throw new InvalidDataException("Las celdas del mago deben ser cuadradas.");

        float pixels = (cellWidth + Padding * 2) / FrameSize;
        int width = Columns * FrameSize, height = Rows * FrameSize;
        var output = new byte[width * height * 4];
        var feet = new WizardSprites.FrameSpec[Directions * Poses];
        var eyes = new WizardSprites.FrameSpec[Directions * Poses][];
        var origins = new WizardSprites.FrameSpec[Directions];
        WizardSprites.FrameSpec ToCell(Vector2 point) => new((point.X + Padding) / pixels, (point.Y + Padding) / pixels);
        static Vector2 Point(WizardSprites.FrameSpec point) => new(point.AnchorX, point.AnchorY);

        for (int direction = 0; direction < Directions; direction++)
        {
            int row = SourceRow(direction);
            for (int pose = 0; pose < Poses; pose++)
            {
                int frame = direction * Poses + pose, original = row * Poses + pose;
                var projection = Projector(spec, direction, pose, castOrigins, staffAnchors);
                float bottom = spec.Type == WizardType.Balanced ? cellHeight : spec.Frames[original].AnchorY + GroundMargin;
                feet[frame] = ToCell(projection.Project(Point(spec.Frames[original])));
                eyes[frame] = spec.EyeAnchors![original].Select(p => ToCell(projection.Project(Point(p)))).ToArray();
                if (pose == 3) origins[direction] = ToCell(projection.Project(Point(castOrigins[row])));
                int destX = frame % Columns * FrameSize, destY = frame / Columns * FrameSize;
                for (int y = 0; y < FrameSize; y++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    float sy = (y + .5f) * pixels - Padding;
                    for (int x = 0; x < FrameSize; x++)
                    {
                        float sx = projection.UnprojectX((x + .5f) * pixels - Padding, sy);
                        var color = Sample(sx, sy, row, pose, bottom);
                        if (color.A < 1 / 255f) continue;
                        int index = ((destY + y) * width + destX + x) * 4;
                        output[index] = Byte(color.R / color.A);
                        output[index + 1] = Byte(color.G / color.A);
                        output[index + 2] = Byte(color.B / color.A);
                        output[index + 3] = Byte(color.A * 255);
                    }
                }
            }
        }
        return new(output, spec with { Width = width, Height = height, PixelSize = spec.PixelSize * pixels,
            Frames = feet, CastOrigins = origins, EyeAnchors = eyes });

        // El filtrado solo lee píxeles vecinos de la MISMA celda. No cruza poses
        // ni orientaciones y no inventa colores entre dos caras diferentes.
        Pixel Sample(float x, float y, int row, int pose, float bottom)
        {
            // Algunos efectos de la fila siguiente invaden el borde inferior
            // de la celda original. No son parte de esta pose ni de sus botas.
            if (x < 0 || y < 0 || x >= cellWidth || y >= cellHeight || y > bottom) return default;
            float left = pose * cellWidth, top = row * cellHeight;
            float sx = left + x - .5f, sy = top + y - .5f;
            int px = (int)MathF.Floor(sx), py = (int)MathF.Floor(sy);
            float tx = sx - px, ty = sy - py;
            return Pixel.Mix(Pixel.Mix(Read(px, py), Read(px + 1, py), tx),
                Pixel.Mix(Read(px, py + 1), Read(px + 1, py + 1), tx), ty);

            Pixel Read(int cx, int cy)
            {
                if (cx < 0 || cy < 0 || cx >= sourceWidth || cy >= sourceHeight ||
                    cx + .5f < left || cx + .5f >= left + cellWidth || cy + .5f < top ||
                    cy + .5f >= top + cellHeight || cy + .5f > top + bottom) return default;
                int offset = (cy * sourceWidth + cx) * 4;
                float alpha = input[offset + 3] / 255f;
                return new(input[offset] * alpha, input[offset + 1] * alpha, input[offset + 2] * alpha, alpha);
            }
        }
    }

    private static byte Byte(float value) => (byte)Math.Clamp((int)(value + .5f), 0, 255);
}

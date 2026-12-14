using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class ClientVerification
{
    // Estas comprobaciones detectan caras estiradas aunque las 96 celdas sean
    // distintas y no estén vacías. Se ejecutan dentro de --sprites-smoke.
    private static void CheckWizardProjection()
    {
        static void Check(bool ok, string message)
        { if (!ok) throw new InvalidDataException("WIZARD_PROJECTION_FAILED: " + message); }

        static void Geometry(WizardSprites.AtlasSpec spec, WizardSprites.FrameSpec[] origins,
            WizardSprites.FrameSpec[]? staff = null)
        {
            float cell = spec.Width / (float)WizardSprites.SourceColumns;
            for (int direction = 0; direction < WizardSprites.Directions; direction++)
            for (int pose = 0; pose < WizardSprites.Poses; pose++)
            {
                int frame = WizardDirectionalAtlas.SourceRow(direction) * WizardSprites.Poses + pose;
                var projection = WizardDirectionalAtlas.Projector(spec, direction, pose, origins, staff);
                var feet = new Vector2(spec.Frames[frame].AnchorX, spec.Frames[frame].AnchorY);
                Check(projection.Project(feet).DistanceTo(feet) < .0001f, "La proyección desplaza los pies.");
                Check(projection.MinimumJacobian > .83f, "El relieve pliega o comprime demasiado la figura.");
                var head = new Vector2(cell * .1f, projection.HeadBottom - cell * .4f);
                float headShift = projection.Shift(head.X, head.Y);
                // Cara, barba y sombrero conservan todas sus distancias: traslación rígida.
                foreach (float x in new[] { 0f, cell * .25f, cell * .5f, cell })
                foreach (float y in new[] { 0f, projection.HeadBottom * .5f, projection.HeadBottom })
                    Check(Math.Abs(projection.Shift(x, y) - headShift) < .0001f, "Se deforma la cabeza.");
                foreach (var eye in spec.EyeAnchors![frame])
                    Check(Math.Abs(projection.Shift(eye.AnchorX, eye.AnchorY) - headShift) < .0001f,
                        "Los ojos se separan del rostro.");
                float staffShift = projection.Shift(projection.StaffX, 0);
                foreach (float y in new[] { 0f, cell * .5f, cell })
                    Check(Math.Abs(projection.Shift(projection.StaffX, y) - staffShift) < .0001f,
                        "El báculo se retuerce.");
                for (int y = 0; y <= 8; y++)
                for (int x = 0; x <= 8; x++)
                {
                    var original = new Vector2(cell * x / 8, cell * y / 8);
                    var mapped = projection.Project(original);
                    Check(Math.Abs(projection.UnprojectX(mapped.X, mapped.Y) - original.X) < .001f,
                        "La proyección no puede invertirse con precisión subpíxel.");
                }
            }
        }

        foreach (var type in Enum.GetValues<WizardType>())
        {
            var source = WizardSprites.LoadSource(type).SourceSpec;
            Geometry(source, source.CastOrigins!, type == WizardType.Balanced ? WizardOutfitParts.Load().StaffAnchors(default) : null);
        }
        var parts = WizardOutfitParts.Load();
        var balanced = WizardSprites.LoadSource(WizardType.Balanced).SourceSpec;
        foreach (var type in Enum.GetValues<WizardType>())
        {
            var rings = new EquipmentAppearance { GoldRing = ItemTier.Gold, MagicRing = ItemTier.Diamond };
            Check(WizardLook.From(type, rings) == default, "Un anillo añadió una pieza al cuerpo.");
            var silver = WizardLook.From(type, rings with { Weapon = ItemTier.Silver });
            var gold = WizardLook.From(type, rings with { Weapon = ItemTier.Gold });
            Check(silver != default && silver != gold && silver.Type == type, "La caché confunde clases o calidades.");
            Check(silver.With(type, EquipmentSlot.Weapon, null, EquipmentFamily.Mixed, 0) == default,
                "Quitar la última pieza no restaura el sprite de clase.");
            using var source = parts.Assemble(balanced, silver);
            Geometry(balanced, parts.CastOrigins(silver), parts.StaffAnchors(silver));
        }
        foreach (var family in EquipmentCatalogue.FocusedFamilies)
        {
            var outfit = WizardLook.Preview(new(family, family, family, family));
            Geometry(balanced, parts.CastOrigins(outfit), parts.StaffAnchors(outfit));
        }
        foreach (var outfit in new EquipmentOutfit[] {
            new(EquipmentFamily.Life, EquipmentFamily.Fire, EquipmentFamily.Cold, EquipmentFamily.Earth),
            new(null, EquipmentFamily.Water, EquipmentFamily.Arcane, EquipmentFamily.Lightning) })
        {
            var look = WizardLook.Preview(outfit);
            Geometry(balanced, parts.CastOrigins(look), parts.StaffAnchors(look));
        }

        // Cada vista y pose tiene un color imposible de obtener de otra celda.
        // El anterior morph mezclaba estos colores en los ángulos intermedios.
        const int fixtureCell = 64, size = fixtureCell * 4;
        var pixels = new byte[size * size * 4];
        var frames = new WizardSprites.FrameSpec[16];
        var eyes = new WizardSprites.FrameSpec[16][];
        var origins = Enumerable.Range(0, 4).Select(_ => new WizardSprites.FrameSpec(6, 6)).ToArray();
        for (int frame = 0; frame < 16; frame++)
        {
            int row = frame / 4, pose = frame % 4;
            frames[frame] = new(32, 52);
            eyes[frame] = row == 2 ? [] : row == 0 ? [new(26, 24), new(38, 24)] : [new(32, 24)];
            for (int y = 0; y < fixtureCell; y++)
            for (int x = 0; x < fixtureCell; x++)
            {
                int index = ((row * fixtureCell + y) * size + pose * fixtureCell + x) * 4;
                pixels[index] = (byte)(25 + row * 55);
                pixels[index + 1] = (byte)(30 + pose * 50);
                pixels[index + 2] = 180; pixels[index + 3] = 255;
            }
        }
        var fixture = new WizardSprites.AtlasSpec(WizardType.Geomancer, "fixture", size, size, 1, frames, origins, eyes);
        var baked = WizardDirectionalAtlas.Bake(new(pixels, fixture, origins, null));
        for (int direction = 0; direction < WizardSprites.Directions; direction++)
        for (int pose = 0; pose < WizardSprites.Poses; pose++)
        {
            int frame = direction * 4 + pose, row = WizardDirectionalAtlas.SourceRow(direction);
            int groundIndex = (((frame / WizardSprites.Columns) * WizardDirectionalAtlas.FrameSize + 123) * baked.Spec.Width +
                frame % WizardSprites.Columns * WizardDirectionalAtlas.FrameSize + 80) * 4;
            Check(baked.Pixels[groundIndex + 3] == 0, "Se dibujan restos bajo la base de la celda original.");
            for (int y = 72; y <= 88; y += 4)
            for (int x = 72; x <= 88; x += 4)
            {
                int index = (((frame / WizardSprites.Columns) * WizardDirectionalAtlas.FrameSize + y) * baked.Spec.Width +
                    frame % WizardSprites.Columns * WizardDirectionalAtlas.FrameSize + x) * 4;
                Check(baked.Pixels[index] == 25 + row * 55 && baked.Pixels[index + 1] == 30 + pose * 50 &&
                    baked.Pixels[index + 2] == 180 && baked.Pixels[index + 3] == 255,
                    "Una cara recibe píxeles de otra orientación o pose.");
            }
        }
        GD.Print("WIZARD_PROJECTION_OK: cabeza rígida, báculo recto, pies fijos, inversión subpíxel, cinco magos y ocho familias sin mezclar vistas.");
    }
}

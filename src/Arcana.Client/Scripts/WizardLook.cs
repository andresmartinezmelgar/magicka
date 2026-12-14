using Arcana.Core;
using Godot;

namespace Arcana.Client;

/// <summary>Clave visual del atlas. X/Y/Z/W son botas, gorro, pecho y arma.
/// La calidad se desplaza uno para distinguir Plata de una ranura vacía.</summary>
internal readonly record struct WizardLook(WizardType Type, Vector4I Tiers, Vector4I Families, Vector4I Stages)
{
    internal static WizardLook From(WizardType type, EquipmentAppearance? gear)
    {
        if (gear == null) return default;
        return default(WizardLook)
            .With(type, EquipmentSlot.Boots, gear.Boots, gear.VisibleFamily(EquipmentSlot.Boots), gear.VisibleLevel(EquipmentSlot.Boots))
            .With(type, EquipmentSlot.Hat, gear.Hat, gear.VisibleFamily(EquipmentSlot.Hat), gear.VisibleLevel(EquipmentSlot.Hat))
            .With(type, EquipmentSlot.Chest, gear.Chest, gear.VisibleFamily(EquipmentSlot.Chest), gear.VisibleLevel(EquipmentSlot.Chest))
            .With(type, EquipmentSlot.Weapon, gear.Weapon, gear.VisibleFamily(EquipmentSlot.Weapon), gear.VisibleLevel(EquipmentSlot.Weapon));
    }

    internal WizardLook With(WizardType type, EquipmentSlot slot, ItemTier? tier, EquipmentFamily family, int level)
    {
        int i = (int)slot;
        if ((uint)i > (uint)EquipmentSlot.Weapon) return this;
        var tiers = Tiers; var families = Families; var stages = Stages;
        tiers[i] = tier.HasValue ? 1 + (int)tier.Value : 0;
        families[i] = tier.HasValue ? (int)family : 0;
        // La barra muestra el nivel exacto. Solo estos hitos cambian el sprite.
        stages[i] = !tier.HasValue ? 0 : level == 10 ? 4 : level / 3;
        return tiers == default ? default : new(type, tiers, families, stages);
    }

    internal static WizardLook Preview(EquipmentOutfit outfit, WizardType type = WizardType.Balanced)
    {
        static ItemTier? Tier(EquipmentFamily? f) => f.HasValue ? ItemTier.Mythic : null;
        return From(type, new EquipmentAppearance(Tier(outfit.Boots), Tier(outfit.Hat), Tier(outfit.Chest), Tier(outfit.Weapon))
            { MythicOutfit = outfit });
    }

    // Los cinco magos equipados comparten la plantilla articulada, con el
    // rostro y las piezas libres de su clase. Sus ojos siguen esa plantilla.
    internal WizardSprites.AtlasSpec Source(WizardSprites.Atlas atlas) =>
        this == default ? atlas.SourceSpec : WizardSprites.LoadSource(WizardType.Balanced).SourceSpec;
}

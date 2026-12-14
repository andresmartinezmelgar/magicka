using Arcana.Core;

namespace Arcana.Client;

public partial class ClientVerification
{
    private static readonly EquipmentOutfit SwapFire = new(EquipmentFamily.Cold, EquipmentFamily.Shield,
        EquipmentFamily.Earth, EquipmentFamily.Fire);
    private static readonly EquipmentOutfit SwapWater = SwapFire.With(EquipmentSlot.Weapon, EquipmentFamily.Water);
    private readonly List<WizardOutfitCache.Lease> _spriteTestOutfits = [];
    private long _spritePreparationStarted;
    private bool _spritePreparationComplete;

    internal bool PreparingWizardAssets()
    {
        if (_spritePreparationComplete || !(_spritesSmoke || _effectsSmoke || _previewWizards != null)) return false;
        if (_spritePreparationStarted == 0)
        {
            _spritePreparationStarted = System.Environment.TickCount64;
            if (_spritesSmoke)
            {
                _spriteTestOutfits.Add(WizardOutfitCache.Acquire(WizardLook.Preview(SwapFire)));
                _spriteTestOutfits.Add(WizardOutfitCache.Acquire(WizardLook.Preview(SwapWater)));
            }
        }
        bool ready = WizardSprites.PreparationReady();
        foreach (var outfit in _spriteTestOutfits)
        { outfit.Value.Job.ThrowIfFailed(); ready &= outfit.Value.Ready; }
        if (!ready)
        {
            if (System.Environment.TickCount64 - _spritePreparationStarted > Protocol.LoadingTimeoutSeconds * 1000L)
                throw new TimeoutException("Preparación asíncrona de sprites agotada.");
            return true;
        }
        _spritePreparationComplete = true;
        return false;
    }

    public override void _ExitTree()
    {
        foreach (var outfit in _spriteTestOutfits) outfit.Dispose();
        _spriteTestOutfits.Clear();
    }
}

using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class EquipmentPanel
{
    private const double ItemDoubleClickSeconds = 0.35;
    // Confirmar una mejora puede reconstruir todo el selector. El breve bloqueo
    // de su huella protege también contra la pulsación emulada al tocar la pantalla.
    private const ulong UpgradePointerGuardMs = 700;
    private Godot.Timer _saleClickTimer = null!;
    private string _pendingSaleClick = "", _pendingSaleAccount = "", _lastUpgradeClick = "";
    private EquipmentSlot _pendingSaleSlot;
    private ulong _pointerFrame = ulong.MaxValue, _lastUpgradeAt;
    private Rect2 _lastUpgradeRect;
    private Vector2 _lastPointerPosition;
    private bool _consumeUpgradeMouse;
    private readonly HashSet<int> _consumeUpgradeTouches = [];

    private void BuildQuickActions()
    {
        _saleClickTimer = new Godot.Timer { OneShot = true, WaitTime = ItemDoubleClickSeconds };
        AddChild(_saleClickTimer);
        _saleClickTimer.Timeout += () =>
        {
            string id = _pendingSaleClick, owner = _pendingSaleAccount;
            var slot = _pendingSaleSlot;
            CancelPendingSaleClick();
            if (_lifetime.IsCancellationRequested || !PickerVisible || _draft?.Uid != owner || _selectedSlot != slot ||
                !_trashButtons.TryGetValue(id, out var button) || button.Disabled) return;
            ConfirmSale(id);
        };
    }

    public override void _Input(InputEvent input)
    {
        // Solo el ratón y el tacto activan el atajo. Teclado y mando conservan la confirmación.
        bool Guard(Vector2 point) => _lastUpgradeClick.Length > 0 && PickerVisible &&
            Time.GetTicksMsec() - _lastUpgradeAt <= UpgradePointerGuardMs && _lastUpgradeRect.Grow(3).HasPoint(point);
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
        {
            _pointerFrame = Engine.GetProcessFrames(); _lastPointerPosition = mouse.Position;
            if (mouse.Pressed) _consumeUpgradeMouse = Guard(mouse.Position);
            if (_consumeUpgradeMouse)
            {
                if (!mouse.Pressed) _consumeUpgradeMouse = false;
                GetViewport().SetInputAsHandled(); return;
            }
        }
        else if (input is InputEventScreenTouch touch)
        {
            _pointerFrame = Engine.GetProcessFrames(); _lastPointerPosition = touch.Position;
            if (touch.Pressed && Guard(touch.Position)) _consumeUpgradeTouches.Add(touch.Index);
            if (_consumeUpgradeTouches.Contains(touch.Index))
            {
                if (!touch.Pressed) _consumeUpgradeTouches.Remove(touch.Index);
                GetViewport().SetInputAsHandled(); return;
            }
        }
        else if (input is InputEventKey or InputEventJoypadButton or InputEventAction)
        { _pointerFrame = ulong.MaxValue; _lastUpgradeClick = ""; }
        if (input is InputEventScreenDrag || input is InputEventMouseMotion motion &&
            (motion.ButtonMask & MouseButtonMask.Left) != 0 && motion.Relative.Length() > 4)
            CancelPendingSaleClick();
    }

    private void ClickSell(string id)
    {
        if (InventoryLocked || !CanSellInventory || !PickerVisible || !_trashButtons.TryGetValue(id, out var button) || button.Disabled) return;
        _lastUpgradeClick = "";
        if (_pointerFrame != Engine.GetProcessFrames())
        { CancelPendingSaleClick(); ConfirmSale(id); return; }
        if (_pendingSaleClick == id && _pendingSaleAccount == _draft?.Uid && _pendingSaleSlot == _selectedSlot && _saleClickTimer.TimeLeft > 0)
        {
            CancelPendingSaleClick();
            if (SelectSaleItem(id) != null) _ = Sell();
            return;
        }
        CancelPendingSaleClick();
        _pendingSaleClick = id; _pendingSaleAccount = _draft?.Uid ?? ""; _pendingSaleSlot = _selectedSlot;
        _saleClickTimer.Start();
    }

    private void ClickUpgrade(string id)
    {
        CancelPendingSaleClick();
        if (!CanUpgradeItem(id)) return;
        ulong now = Time.GetTicksMsec();
        var rect = _upgradeButtons[id].GetGlobalRect();
        bool pointerAction = _pointerFrame != ulong.MaxValue &&
            Engine.GetProcessFrames() - _pointerFrame <= 2 && rect.Grow(3).HasPoint(_lastPointerPosition);
        if (pointerAction && _lastUpgradeClick.Length > 0 && now - _lastUpgradeAt <= UpgradePointerGuardMs &&
            (_lastUpgradeClick == id || _lastUpgradeRect.Grow(3).HasPoint(_lastPointerPosition))) return;
        // Registrar siempre la huella ANTES de aplicar la mejora: una señal GUI
        // puede entregarse un fotograma después del evento táctil que la originó.
        _lastUpgradeClick = id; _lastUpgradeAt = now; _lastUpgradeRect = rect;
        if (_defensePlayer != null) UpgradeDefenseItem(id); else _ = UpgradePermanentRing(id);
    }

    private void CancelPendingSaleClick()
    {
        _saleClickTimer?.Stop(); _pendingSaleClick = ""; _pendingSaleAccount = "";
    }
    private void ResetQuickActions()
    {
        CancelPendingSaleClick(); _lastUpgradeClick = "";
    }
}

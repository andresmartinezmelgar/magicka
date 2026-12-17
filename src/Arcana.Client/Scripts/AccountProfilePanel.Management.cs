using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class AccountProfilePanel
{
    private Button _managementToggle = null!, _managementSave = null!, _managementReload = null!;
    private VBoxContainer _managementBox = null!, _managementOptions = null!;
    private ElementTextLabel _managementStatus = null!;
    private GameAvailability? _managementSettings;
    private bool _managementBusy;
    private AccountClient? _managementAccount;
    private long _managementSession;
    private readonly Dictionary<GameMode, CheckBox> _managedModes = [];
    private readonly Dictionary<ArenaMapId, CheckBox> _managedMaps = [];
    private CheckBox _managedOnline = null!, _managedLocal = null!, _managedPractice = null!, _managedAds = null!;

    private void BuildManagement(VBoxContainer content)
    {
        _managementBox = new VBoxContainer { Name = "GameManagement", Visible = false, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _managementBox.AddThemeConstantOverride("separation", 10); content.AddChild(_managementBox);
        var help = Ui.TextBlock("Las opciones desactivadas desaparecen para los jugadores y dejan de admitir nuevas partidas. Las partidas en curso continúan.", 16, Ui.Muted);
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart; _managementBox.AddChild(help);
        _managementStatus = Ui.TextBlock("", 16, Ui.Muted); _managementStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _managementBox.AddChild(_managementStatus);
        _managementOptions = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _managementBox.AddChild(_managementOptions);
        CheckBox Toggle(string text)
        {
            var check = new CheckBox { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            Ui.TouchTarget(check, 48); _managementOptions.AddChild(check); return check;
        }
        _managedOnline = Toggle("Partidas multijugador"); _managedLocal = Toggle("Partidas locales contra IA");
        _managedPractice = Toggle("Laboratorio de práctica"); _managedAds = Toggle("Anuncios");
        _managementOptions.AddChild(Ui.TextBlock("MODOS", 18, Ui.Gold));
        foreach (var mode in Enum.GetValues<GameMode>()) _managedModes.Add(mode, Toggle(Ui.ModeName(mode)));
        _managementOptions.AddChild(Ui.TextBlock("MAPAS", 18, Ui.Gold));
        foreach (var map in Enum.GetValues<ArenaMapId>()) _managedMaps.Add(map, Toggle(ArenaMap.Get(map).Name));
        var actions = new HBoxContainer(); _managementBox.AddChild(actions);
        _managementReload = Ui.Button("Recargar", () => _ = LoadManagement());
        _managementSave = Ui.Button("Guardar cambios", () => _ = SaveManagement(), true);
        foreach (var button in new[] { _managementReload, _managementSave })
        { button.SizeFlagsHorizontal = SizeFlags.ExpandFill; button.AutowrapMode = TextServer.AutowrapMode.WordSmart; actions.AddChild(button); }
        ManagementState(null);
    }
    private void RenderManagement()
    {
        var account = _main.Accounts;
        if (!ReferenceEquals(account, _managementAccount) || _managementSession != account.SessionRevision)
        {
            _managementAccount = account; _managementSession = account.SessionRevision;
            _managementBusy = false; ManagementState(null); _managementBox.Hide(); _managementStatus.Text = "";
        }
        _managementToggle.Visible = AdvertisingAdmin;
        if (!AdvertisingAdmin) { _managementBox.Hide(); _managementSettings = null; }
        _managementToggle.Disabled = _busy;
    }
    private void ToggleManagement()
    {
        if (!AdvertisingAdmin) return;
        _managementBox.Visible = !_managementBox.Visible;
        if (_managementBox.Visible) _ = LoadManagement();
    }
    private void ManagementState(GameAvailability? settings)
    {
        _managementSettings = settings;
        // La consulta de anuncios por separado sirve de alternativa si falla la configuración general.
        _managedAds.Visible = settings != null;
        UpdateAdvertisingAction();
        foreach (var check in _managementOptions.GetChildren().OfType<CheckBox>()) check.Disabled = settings == null || _managementBusy;
        _managementSave.Disabled = settings == null || _managementBusy;
        _managementReload.Disabled = _managementBusy;
        if (settings == null) return;
        _managedOnline.ButtonPressed = settings.OnlineEnabled; _managedLocal.ButtonPressed = settings.LocalEnabled;
        _managedPractice.ButtonPressed = settings.PracticeEnabled; _managedAds.ButtonPressed = settings.Advertising.Enabled;
        foreach (var pair in _managedModes) pair.Value.ButtonPressed = !settings.DisabledModes.Contains(pair.Key);
        foreach (var pair in _managedMaps) pair.Value.ButtonPressed = !settings.DisabledMaps.Contains(pair.Key);
    }
    private Task LoadManagement() => Manage(null);
    private Task SaveManagement()
    {
        if (_managementSettings == null) return Task.CompletedTask;
        return Manage(_managementSettings with { OnlineEnabled = _managedOnline.ButtonPressed, LocalEnabled = _managedLocal.ButtonPressed,
            PracticeEnabled = _managedPractice.ButtonPressed, Advertising = _managementSettings.Advertising with { Enabled = _managedAds.ButtonPressed },
            DisabledModes = _managedModes.Where(p => !p.Value.ButtonPressed).Select(p => p.Key).ToArray(),
            DisabledMaps = _managedMaps.Where(p => !p.Value.ButtonPressed).Select(p => p.Key).ToArray() });
    }
    private async Task Manage(GameAvailability? update)
    {
        if (_managementBusy || !AdvertisingAdmin || _lifetime.IsCancellationRequested) return;
        var account = _main.Accounts; long session = account.SessionRevision;
        _managementBusy = true; ManagementState(_managementSettings);
        _managementStatus.Text = update == null ? "Consultando configuración…" : "Guardando cambios…";
        try
        {
            await _main.EnsureShopServer(_lifetime.Token, account).ConfigureAwait(false);
            if (session != account.SessionRevision) throw new OperationCanceledException();
            var settings = update == null ? await GameAvailabilityClient.Read(account.ServerAddress, _lifetime.Token).ConfigureAwait(false)
                : await account.UpdateGameAvailability(update, _lifetime.Token).ConfigureAwait(false);
            _main.Post(() =>
            {
                if (!ManagementCurrent(account, session)) return;
                _managementBusy = false; ManagementState(settings); _main.ApplyGameAvailability(settings);
                _main.ForgetShop(account, session); _advertisingState = settings.Advertising;
                _managementStatus.Text = update == null ? "Configuración cargada." : "Cambios guardados en Firebase.";
            });
        }
        catch (Exception error)
        {
            _main.Post(() =>
            {
                if (!ManagementCurrent(account, session)) return;
                _managementBusy = false; ManagementState(null);
                _managementStatus.Text = "No se ha confirmado el cambio. " + PvpServer.DisplayText(error.Message) + " Recarga para consultar el estado actual.";
            });
        }
    }
    private bool ManagementCurrent(AccountClient account, long session) => !_lifetime.IsCancellationRequested && IsInsideTree() &&
        AdvertisingAdmin && ReferenceEquals(account, _main.Accounts) && ReferenceEquals(account, _managementAccount) &&
        session == account.SessionRevision && session == _managementSession;
}

using Arcana.Core;
using Godot;
using System.Net;

namespace Arcana.Client;

public partial class Main
{
    private bool _usabilitySmoke;
    private int _usabilityStage;
    private ulong _usabilityStarted, _usabilityWait;
    private UsabilityFixture? _usabilityFixture;
    private string? _usabilityCaptures;
    private Vector2 _controlBefore;
    private float _usabilityTouchSize;
    private async void StartUsabilitySmoke(string[] args)
    {
        _usabilitySmoke = true; _usabilityStarted = Time.GetTicksMsec();
        _usabilityCaptures = args.FirstOrDefault(a => a.StartsWith("--usability-captures="))?["--usability-captures=".Length..];
        if (!Ui.IsMobile)
        {
            var size = (args.FirstOrDefault(a => a.StartsWith("--smoke-viewport="))?["--smoke-viewport=".Length..] ?? "1440x900").Split('x');
            GetWindow().ContentScaleSize = new(int.Parse(size[0]), int.Parse(size[1])); GetWindow().Size = GetWindow().ContentScaleSize;
        }
        try
        {
            _usabilityFixture = new(); Accounts.Dispose(); Accounts = new(new System.Net.Http.HttpClient(_usabilityFixture));
            var challenge = await Accounts.BeginLogin("wss://usability.example/play", CancellationToken.None);
            await Accounts.PollLogin(challenge, CancellationToken.None);
            OpenEquipment("wss://usability.example/play");
        }
        catch (Exception error) { GD.PrintErr("USABILITY_SMOKE_FAILED: " + error); GetTree().Quit(1); }
    }
    private void CaptureUsability(string name)
    {
        if (_usabilityCaptures == null || DisplayServer.GetName() == "headless") return;
        Directory.CreateDirectory(_usabilityCaptures);
        GetViewport().GetTexture().GetImage().SavePng(Path.Combine(_usabilityCaptures, name + ".png"));
    }
    private bool CheckUsabilitySmoke()
    {
        if (!_usabilitySmoke) return false;
        void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
        try
        {
            if (Time.GetTicksMsec() - _usabilityStarted > 35000) throw new TimeoutException("Prueba de usabilidad incompleta.");
            if (_renderFrames % 8 != 0 || _usabilityFixture == null || _equipmentPanel == null || _equipmentPanel.Saving) return false;
            var panel = _equipmentPanel; var fixture = _usabilityFixture;
            Button Button(string name) => (Button)panel.FindChild(name, true, false);
            var teams = (OptionButton)panel.FindChild("EquipmentSavedTeam", true, false);
            var dialog = panel.GetChildren().OfType<ConfirmationDialog>().Single();
            switch (_usabilityStage)
            {
                case 0:
                    var name = (LineEdit)panel.FindChild("EquipmentTeamName", true, false);
                    name.Text = "Fuego"; Button("EquipmentSaveTeam").EmitSignal(BaseButton.SignalName.Pressed);
                    panel.PressInspect(EquipmentSlot.Weapon); panel.PressChoice(fixture.Extras[1].Id);
                    name.Text = "Frío"; Button("EquipmentSaveTeam").EmitSignal(BaseButton.SignalName.Pressed);
                    teams.Select(0); teams.EmitSignal(OptionButton.SignalName.ItemSelected, 0);
                    Button("EquipmentApplyTeam").EmitSignal(BaseButton.SignalName.Pressed);
                    Check(panel.PreviewProfile!.Loadout == fixture.Profile.Loadout && teams.ItemCount == 2, "Guardar y aplicar equipos no restaura las cuatro posiciones.");
                    var autoStyle = EquipmentStyle.Of(fixture.Extras[0]);
                    ((MenuButton)panel.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 5L);
                    var autoDialog = (AcceptDialog)panel.FindChild("EquipmentAutoSellDialog", true, false);
                    Check(autoDialog.Visible, "No se pueden consultar los filtros.");
                    OptionButton Limit() => (OptionButton)autoDialog.FindChild("EquipmentAutoSellLimit_" + autoStyle.Slot, true, false);
                    var limit = Limit();
                    int index = limit.GetItemIndex((int)autoStyle.Tier);
                    Check(!limit.Disabled && index > 0, "Falta el límite por ranura.");
                    limit.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
                    var preferences = DevicePreferences.Inventory(fixture.Profile.Uid, false);
                    Check(preferences.AutoSells(autoStyle) && preferences.AutomaticSales(panel.PreviewProfile!).Length == 0 &&
                        Limit().GetSelectedId() == (int)autoStyle.Tier, "El filtro vende piezas anteriores o no se activa.");
                    Limit().EmitSignal(OptionButton.SignalName.ItemSelected, 0L);
                    Check(!preferences.AutoSells(autoStyle), "Conservar todo no desactiva el filtro.");
                    panel.HandleBack(); Check(!autoDialog.Visible && panel.PickerVisible, "Atrás no cierra los filtros.");
                    foreach (string id in new[] { fixture.Profile.Loadout.Weapon, fixture.Extras[0].Id })
                    {
                        Button("EquipmentFavorite_" + id).EmitSignal(BaseButton.SignalName.Pressed);
                        Check(Button("EquipmentTrash_" + id).Disabled, "La venta no protege un favorito.");
                    }
                    Check(!dialog.Visible && fixture.Attempts == 0, "Marcar favoritos envía una venta o abre una confirmación.");
                    var saved = DevicePreferences.Read<Dictionary<string, InventoryPreferences>>("inventory-preferences")!;
                    Check(saved[fixture.Profile.Uid].Favorites.Count == 2 && saved[fixture.Profile.Uid].Loadouts.Count == 2, "Favoritos y equipos no se guardan en el disco.");
                    Check(panel.FindChild("EquipmentFilters", true, false) == null && panel.FindChild("EquipmentSort", true, false) == null, "Quedan filtros en el inventario.");
                    Check(panel.PickerItems.SequenceEqual(EquipmentQuery.Sort(fixture.Profile.Items.Where(i => i.Slot == EquipmentSlot.Weapon), equippedId: panel.PreviewProfile!.Loadout.Weapon).Select(i => i.Id)), "La interfaz no fija primero la pieza equipada y después la calidad.");
                    Check(((ElementTextLabel)panel.FindChild("EquipmentComparison_" + fixture.Extras[1].Id, true, false)).Text.Contains("4/4 → 3/4"), "Falta el cambio de conjunto en la comparación.");
                    ((MenuButton)panel.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 2L);
                    Button("EquipmentBulkAll").EmitSignal(BaseButton.SignalName.Pressed);
                    Check(Button("EquipmentBulkSell").Text.Contains("Vender 2"), "Marcar visibles incluye favoritos o piezas equipadas.");
                    ((CheckBox)panel.FindChild("EquipmentSelect_" + fixture.Extras[0].Id, true, false)).ButtonPressed = false;
                    Check(Button("EquipmentBulkSell").Text.Contains("Vender 2"), "Elegir dos piezas cambia la selección de venta.");
                    _usabilityStage++; return false;
                case 1:
                    CaptureUsability("01-favoritos-y-comparacion");
                    Button("EquipmentBulkSell").EmitSignal(BaseButton.SignalName.Pressed);
                    Check(dialog.Visible && dialog.GetOkButton().Text.Contains("Vender 2"), "La venta múltiple no confirma la cantidad.");
                    _usabilityStage++; return false;
                case 2:
                    CaptureUsability("02-venta-multiple");
                    dialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed); _usabilityStage++; return false;
                case 3:
                    Check(fixture.Sold == 1 && fixture.Attempts == 2 && panel.VisibleItems == fixture.InitialItemCount - 1 && panel.PreviewProfile!.Gold == fixture.Profile.Gold,
                        "Un fallo parcial pierde objetos, oro o duplica ventas.");
                    teams.Select(1); teams.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
                    Check(Button("EquipmentApplyTeam").Disabled, "Se permite aplicar un equipo con una pieza vendida.");
                    fixture.FailSecond = false;
                    Button("EquipmentBulkSell").EmitSignal(BaseButton.SignalName.Pressed); dialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    _usabilityStage++; return false;
                case 4:
                    Check(fixture.Sold == 2 && fixture.Attempts == 3 && panel.VisibleItems == fixture.InitialItemCount - 2 && panel.PreviewProfile!.Items.Any(i => i.Id == fixture.Extras[0].Id),
                        "Reintentar no conserva la favorita o repite una venta confirmada.");
                    Button("EquipmentFavorite_" + fixture.Extras[0].Id).EmitSignal(BaseButton.SignalName.Pressed);
                    Button("EquipmentBulkAll").EmitSignal(BaseButton.SignalName.Pressed);
                    fixture.LoseNextResponse = true;
                    Button("EquipmentBulkSell").EmitSignal(BaseButton.SignalName.Pressed); dialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    _usabilityStage = 8; return false;
                case 5:
                    var tools = (Control)_controlsSettings!.FindChild("TouchEditorToolbar", true, false);
                    Check(GetViewport().GetVisibleRect().Encloses(tools.GetGlobalRect()), "Las herramientas del editor salen de la pantalla: " + tools.GetGlobalRect());
                    var control = (Control)_controlsSettings!.FindChild("TouchSelf", true, false);
                    var editing = (MobileControls)_controlsSettings.FindChild("MobileControls", true, false);
                    _controlBefore = control.GetGlobalRect().GetCenter();
                    // En un viewport estrecho las herramientas pueden ocupar una vista
                    // propia. Plegarlas mediante el botón real antes de iniciar un gesto.
                    if (tools.Visible)
                    {
                        ((Button)_controlsSettings.FindChild("TouchEditorFold", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                        return false;
                    }
                    const string editedKey = "TouchSelf";
                    Vector2? FindDestination()
                    {
                        var candidateSource = editing.LayoutRectangles[editedKey];
                        var origin = editing.GlobalPosition;
                        var obstacles = editing.LayoutRectangles.Where(p => p.Key != editedKey).Select(p => TouchHudLayout.Rect(p.Value)).ToList();
                        obstacles.AddRange(editing.HudAreas.Where(a => a.OccupiesSpace(editing.Settings, editing.EditorMode))
                            .Select(a => TouchHudLayout.Rect(new Rect2(a.Bounds.Position - origin, a.Bounds.Size))));
                        if (editing.MapRectangle is { } currentMap)
                            obstacles.Add(TouchHudLayout.Rect(new Rect2(currentMap.Position - origin, currentMap.Size)));
                        var screen = new ScreenRect(0, 0, editing.Size.X, editing.Size.Y);
                        var destinations = new List<Vector2> { candidateSource.GetCenter() + new Vector2(140, -80) };
                        for (float y = 16; y < editing.Size.Y; y += 16)
                            for (float x = 16; x < editing.Size.X; x += 16) destinations.Add(new(x, y));
                        foreach (var candidateDestination in destinations)
                        {
                            var wanted = ScreenPlacement.SnapCenters(TouchHudLayout.Rect(new Rect2(candidateDestination - candidateSource.Size / 2, candidateSource.Size)), obstacles);
                            if (!ScreenPlacement.TryPlace(wanted, screen, obstacles, out var safe)) continue;
                            if (TouchHudLayout.Rect(safe).GetCenter().DistanceTo(candidateSource.GetCenter()) >= 56)
                                return candidateDestination;
                        }
                        return null;
                    }
                    var destination = FindDestination();
                    if (!destination.HasValue)
                    {
                        // La pantalla llena no permite trasladar cualquier botón a su
                        // tamaño inicial. Reducir solo el seleccionado con el mismo
                        // mecanismo que usa el usuario; no alterar el tamaño global ni
                        // omitir la prueba de movimiento y separación.
                        var before = editing.LayoutRectangles.ToDictionary(p => p.Key, p => p.Value);
                        Check(editing.SelectEditorControl(editedKey) && editing.ResizeSelectedControl(.82f),
                            "El editor no permite reducir TouchSelf para liberar espacio.");
                        Check(editing.LayoutRectangles[editedKey].Size.DistanceTo(before[editedKey].Size * .82f) < .1f,
                            "El tamaño del botón no sigue el ajuste individual.");
                        foreach (var (key, rect) in before.Where(p => p.Key != editedKey))
                            Check(editing.LayoutRectangles[key] == rect, "Redimensionar TouchSelf desplaza " + key);
                        VerifyTouchClearance(editing);
                        destination = FindDestination();
                    }
                    // En el editor se ven simultáneamente todos los paneles,
                    // incluso los que no aparecen durante una partida. Si siguen
                    // llenando la pantalla, liberar espacio ajustando uno de ellos
                    // mediante su control de tamaño real.
                    if (!destination.HasValue)
                    {
                        foreach (var panelArea in editing.HudAreas.Where(a => a.Widget != null && a.OccupiesSpace(editing.Settings, editing.EditorMode))
                            .OrderByDescending(a => a.Bounds.Size.X * a.Bounds.Size.Y).ToArray())
                        {
                            var before = editing.LayoutRectangles.ToDictionary(p => p.Key, p => p.Value);
                            if (!editing.SelectEditorControl(panelArea.Name) || !editing.ResizeSelectedControl(TouchSettings.MinimumControlScale)) continue;
                            foreach (var (key, rect) in before)
                                Check(editing.LayoutRectangles[key] == rect, "Ajustar un panel desplaza " + key);
                            VerifyTouchClearance(editing);
                            destination = FindDestination();
                            if (destination.HasValue) break;
                        }
                    }
                    var source = editing.LayoutRectangles[editedKey];
                    var grabs = new[] { source.GetCenter(), source.Position + Vector2.One * 3,
                        new Vector2(source.End.X - 3, source.Position.Y + 3),
                        new Vector2(source.Position.X + 3, source.End.Y - 3) }
                        .Select(p => p + editing.GlobalPosition).Where(p => editing.PointerBlocked?.Invoke(p) != true).ToArray();
                    Check(grabs.Length > 0, "Las herramientas impiden arrastrar TouchSelf.");
                    Check(destination.HasValue, $"No hay hueco libre para mover TouchSelf más de 40 px: {source}, pantalla {editing.Size}.");
                    _controlBefore = source.GetCenter() + editing.GlobalPosition;
                    var grab = grabs[0];
                    var controlTarget = grab + destination!.Value - source.GetCenter();
                    Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = grab, Pressed = true });
                    Input.ParseInputEvent(new InputEventScreenDrag { Index = 0, Position = controlTarget, Relative = controlTarget - grab });
                    Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = controlTarget, Pressed = false });
                    foreach (var center in editing.StickCentersForVerification)
                    {
                        Input.ParseInputEvent(new InputEventScreenTouch { Index = 1, Position = center, Pressed = true });
                        Input.ParseInputEvent(new InputEventScreenDrag { Index = 1, Position = center + new Vector2(0, -30), Relative = new(0, -30) });
                        Input.ParseInputEvent(new InputEventScreenTouch { Index = 1, Position = center + new Vector2(0, -30), Pressed = false });
                    }
                    _usabilityStage++; return false;
                case 6:
                    var moved = (Control)_controlsSettings!.FindChild("TouchSelf", true, false);
                    Check(moved.GetGlobalRect().GetCenter().DistanceTo(_controlBefore) > 40, "El gesto no mueve el control del editor: desde " + _controlBefore + " hasta " + moved.GetGlobalRect().GetCenter());
                    Check(_controlsSettings.Configuration.Positions.ContainsKey("TouchSelf"), "No se conserva la posición normalizada.");
                    Check(GetViewport().GetVisibleRect().Encloses(moved.GetGlobalRect()), "El editor deja un botón fuera de pantalla.");
                    var preview = (MobileControls)_controlsSettings.FindChild("MobileControls", true, false);
                    VerifyTouchClearance(preview);
                    VerifyTouchLayoutVariants(preview);
                    // Plegar la barra deja accesibles los controles que, en modo
                    // zurdo, pueden estar detrás de las herramientas del editor.
                    if (!((Control)_controlsSettings.FindChild("TouchEditorToolbar", true, false)).Visible)
                        ((Button)_controlsSettings.FindChild("TouchEditorToggle", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                    ((Button)_controlsSettings.FindChild("TouchEditorFold", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                    Check(!((Control)_controlsSettings.FindChild("TouchEditorToolbar", true, false)).Visible,
                        "Plegar herramientas no libera la pantalla para editar.");
                    VerifyIndividualTouchEditing(preview);
                    ((Button)_controlsSettings.FindChild("TouchEditorToggle", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                    Check(((Control)_controlsSettings.FindChild("TouchEditorToolbar", true, false)).Visible,
                        "Mostrar herramientas no permite recuperar los ajustes del elemento.");
                    Check(preview.SelectEditorControl("TouchElementFire"), "No selecciona un elemento individual.");
                    ((HSlider)_controlsSettings.FindChild("TouchSelectedSize", true, false)).Value = .85;
                    Check(Math.Abs(preview.Settings.ControlScale("TouchElementFire") - .85f) < .01f && preview.Settings.ControlScale("TouchElementWater") == 1,
                        "La barra de tamaño afecta a más de un elemento.");
                    Check(preview.Settings.Positions.ContainsKey("Move") && preview.Settings.Positions.ContainsKey("Aim") && preview.Movement == Vector2.Zero,
                        "El editor no mueve ambos joysticks o genera movimiento de combate: " + string.Join(",", preview.Settings.Positions.Keys) + " / " + preview.Movement + " / " + ((Control)_controlsSettings.FindChild("TouchEditorToolbar", true, false)).GetGlobalRect());
                    CaptureUsability("03-editor-tactil");
                    ((Button)_controlsSettings.FindChild("TouchEditorDone", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                    _controlsSettings.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Guardar").EmitSignal(BaseButton.SignalName.Pressed);
                    Check(!ControlsOpen, "Guardar no cierra los ajustes.");
                    Check(_accountProfilePanel?.IsVisibleInTree() == true, "Guardar no devuelve al perfil.");
                    var config = DevicePreferences.Read<TouchSettings>("touch-controls")!;
                    Check(config.LeftHanded && config.Positions.ContainsKey("TouchSelf") && Math.Abs(config.Size - _usabilityTouchSize) < .01 && Math.Abs(config.DeadZone - .2f) < .01,
                        "Los ajustes táctiles no se guardan en disco.");
                    Check(Math.Abs(config.ControlScale("TouchElementFire") - .85f) < .01f && config.ControlScale("TouchElementWater") == 1,
                        "El tamaño individual no se guarda en disco.");
                    ((Button)_accountProfilePanel!.FindChild("ProfileTouchControls", true, false)).EmitSignal(BaseButton.SignalName.Pressed); _usabilityStage++; return false;
                case 7:
                    AssertOptionAScreen("AJUSTES_DESDE_PERFIL", _controlsSettings!);
                    ((HSlider)_controlsSettings!.FindChild("TouchSize", true, false)).Value = .8;
                    _controlsSettings.HandleBack();
                    Check(Math.Abs(DevicePreferences.Read<TouchSettings>("touch-controls")!.Size - _usabilityTouchSize) < .01f, "Cancelar guarda cambios.");
                    VerifyCustomTouchRouting();
                    _usabilityWait = Time.GetTicksMsec() + 400; _usabilityStage = 99; return false;
                case 8:
                    Check(fixture.Sold == 3 && fixture.Attempts == 4 && panel.VisibleItems == fixture.InitialItemCount - 3 && panel.PreviewProfile!.Gold == fixture.Profile.Gold && !Accounts.InventoryNeedsRefresh,
                        "Perder una respuesta de venta no recupera el inventario real o vuelve a enviar la escritura.");
                    var boots = fixture.Profile.Items.Single(i => i.Slot == EquipmentSlot.Boots && i.Id != fixture.Profile.Loadout.Boots);
                    panel.PressInspect(EquipmentSlot.Boots);
                    fixture.LoseNextResponse = true; fixture.ReadsOffline = true;
                    panel.PressTrash(boots.Id); dialog.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    _usabilityStage = 9; return false;
                case 9:
                    Check(Accounts.InventoryNeedsRefresh && fixture.Sold == 4 && fixture.Attempts == 5 && panel.VisibleItems == fixture.InitialItemCount - 3 &&
                        ((ElementTextLabel)panel.FindChild("EquipmentPickerStatus", true, false)).Text.Contains("sin confirmar"), "La pérdida de respuesta sin lectura fiable se muestra como una venta descartada.");
                    var pendingId = panel.PreviewProfile!.Items.Single(i => i.Slot == EquipmentSlot.Boots && i.Id != fixture.Profile.Loadout.Boots).Id;
                    Check(Button("EquipmentTrash_" + pendingId).Disabled, "Se puede reenviar una venta sin confirmar.");
                    panel.PressTrash(pendingId);
                    Check(fixture.Attempts == 5 && !dialog.Visible, "Un botón desactivado reenvía la operación pendiente.");
                    fixture.ReadsOffline = false; panel.HandleBack();
                    ((MenuButton)panel.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 0L);
                    _usabilityStage = 10; return false;
                case 10:
                    Check(!Accounts.InventoryNeedsRefresh && panel.VisibleItems == fixture.InitialItemCount - 4 && panel.PreviewProfile!.Gold == fixture.Profile.Gold && fixture.Attempts == 5,
                        "Actualizar no resuelve la venta pendiente o repite su cobro.");
                    GD.Print("SALE_RESPONSE_RECOVERY_OK: respuesta perdida, sincronización automática, bloqueo sin lectura y recuperación manual sin reenvíos.");
                    Check(!_pause.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text is "Controles táctiles" or "Configurar controles táctiles") &&
                        !_help.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text is "Controles táctiles" or "Configurar controles táctiles"), "La partida conserva el acceso a los ajustes táctiles.");
                    OpenAccountProfile();
                    ((Button)_accountProfilePanel!.FindChild("ProfileSettings", true, false)).ButtonPressed = true;
                    var touchSettings = (Button)_accountProfilePanel!.FindChild("ProfileTouchControls", true, false);
                    Check(!touchSettings.Disabled, "Mi perfil desactiva los ajustes locales.");
                    touchSettings.EmitSignal(BaseButton.SignalName.Pressed);
                    // En teléfonos compactos, editar con el tamaño mínimo permitido
                    // deja espacio para un desplazamiento real. Los tamaños extremos
                    // se comprueban por separado en VerifyTouchLayoutVariants.
                    _usabilityTouchSize = GetViewport().GetVisibleRect().Size.X <= 800 ? .75f : 1.15f;
                    ((HSlider)_controlsSettings!.FindChild("TouchSize", true, false)).Value = _usabilityTouchSize;
                    ((HSlider)_controlsSettings.FindChild("TouchDeadZone", true, false)).Value = .2;
                    ((HSlider)_controlsSettings.FindChild("TouchSensitivity", true, false)).Value = 1.2;
                    ((CheckBox)_controlsSettings.FindChild("TouchLeftHanded", true, false)).ButtonPressed = true;
                    ((Button)_controlsSettings.FindChild("TouchEditPositions", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
                    _usabilityStage = 5; return false;
                default:
                    if (Time.GetTicksMsec() < _usabilityWait) return false;
                    Check(_engineLog.ErrorCount == 0, "Godot registró errores durante los flujos de usabilidad.");
                    _usabilitySmoke = false;
                    CompleteMenuSmoke("USABILITY_SMOKE_OK: comparación con conjuntos, ordenación, favoritos, persistencia, equipos, venta múltiple con fallo y reintento, editor táctil y cancelación.");
                    return true;
            }
        }
        catch (Exception error) { CaptureUsability("00-error"); GD.PrintErr("USABILITY_SMOKE_FAILED: " + error); _usabilitySmoke = false; GetTree().Quit(1); return true; }
    }
    private sealed class UsabilityFixture : System.Net.Http.HttpMessageHandler
    {
        private readonly string _challenge = Guid.NewGuid().ToString("N");
        public readonly EquipmentItem[] Extras = Enumerable.Range(0, 3).Select(i => EquipmentCatalogue.Generate(new(120 + i),
            tier: ItemTier.Diamond, slot: EquipmentSlot.Weapon, family: EquipmentFamily.Cold)).ToArray();
        public AccountProfile Profile;
        public int Attempts, Sold;
        public int InitialItemCount { get; }
        public bool FailSecond = true, LoseNextResponse, ReadsOffline;
        public UsabilityFixture()
        {
            var items = Enum.GetValues<EquipmentSlot>().Select(s => EquipmentCatalogue.Generate(new(111 + (int)s),
                tier: ItemTier.Mythic, slot: s, family: EquipmentFamily.Fire)).ToArray();
            var spareBoots = EquipmentCatalogue.Generate(new(143), tier: ItemTier.Silver, slot: EquipmentSlot.Boots);
            Profile = new("usability-fixture", "Mago", 10000, 0, 0, new(items[0].Id, items[1].Id, items[2].Id, items[3].Id), [.. items, .. Extras, spareBoots]);
            InitialItemCount = Profile.Items.Length;
        }
        protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken token)
        {
            object value;
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/account/login/start": value = new LoginChallenge(_challenge, new('p', 64), "https://usability.example/account/login/" + _challenge + "?key=" + new string('k', 64), DateTimeOffset.UtcNow.AddMinutes(2)); break;
                case "/account/login/poll": value = new LoginPoll(true, new('s', 64), DateTimeOffset.UtcNow.AddHours(1), Profile); break;
                case "/account/profile":
                    if (ReadsOffline) throw new System.Net.Http.HttpRequestException("Lectura sin conexión simulada.");
                    value = Profile; break;
                case "/account/sell":
                    Attempts++;
                    if (FailSecond && Attempts == 2) return Json(new ApiError("Fallo de conexión simulado."), HttpStatusCode.ServiceUnavailable);
                    var sale = Protocol.Deserialize<InventoryRequest>(await request.Content!.ReadAsStringAsync(token))!;
                    Profile = AccountInventory.Sell(Profile, sale.ItemId); Sold++;
                    if (LoseNextResponse) { LoseNextResponse = false; throw new System.Net.Http.HttpRequestException("Respuesta perdida tras vender."); }
                    value = new InventoryResult(Profile, "Vendido."); break;
                default: throw new InvalidOperationException("Operación inesperada: " + request.RequestUri.AbsolutePath);
            }
            return Json(value);
        }
        private static System.Net.Http.HttpResponseMessage Json(object value, HttpStatusCode status = HttpStatusCode.OK) => new(status)
        { Content = new System.Net.Http.StringContent(Protocol.Serialize(value)) };
    }
}

using Arcana.Core;
using Godot;
using System.Reflection;

namespace Arcana.Client;

public partial class Main
{
    private bool _navigationSmokeActive;
    private async Task RunNavigationSmoke(string[] args)
    {
        _navigationSmokeActive = true;
        async Task Frames(int count = 5)
        { for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        Button Exit(Control root, string name)
        {
            var button = root.FindChild(name, true, false) as Button
                ?? throw new InvalidOperationException("Falta la salida " + name);
            Check(button.IsVisibleInTree() && !button.Disabled && button.Size.X >= 44 && button.Size.Y >= 44 &&
                GetViewport().GetVisibleRect().Grow(1).Encloses(button.GetGlobalRect()),
                "Salida inaccesible: " + name + " " + button.GetGlobalRect());
            for (Node? parent = button.GetParent(); parent != root; parent = parent?.GetParent())
            {
                Check(parent != null, "La salida no pertenece a la pantalla.");
                Check(parent is not ScrollContainer, "La salida depende de desplazar contenido: " + name);
            }
            return button;
        }
        async Task Click(Button button)
        {
            var point = button.GetGlobalRect().GetCenter();
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = point, GlobalPosition = point, Pressed = true });
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = point, GlobalPosition = point, Pressed = false });
            await Frames();
        }
        void Back()
        {
            if (Ui.IsMobile) _Notification((int)NotificationWMGoBackRequest);
            else _UnhandledInput(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Escape });
        }
        string? captures = args.FirstOrDefault(a => a.StartsWith("--navigation-captures="))?["--navigation-captures=".Length..];
        void Capture(string name)
        {
            if (captures == null || DisplayServer.GetName() == "headless") return;
            Directory.CreateDirectory(captures);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng(Path.Combine(captures, name + ".png")) == Error.Ok, "No se pudo capturar " + name);
        }
        async Task Ready()
        {
            long deadline = System.Environment.TickCount64 + Protocol.LoadingTimeoutSeconds * 1000L;
            while (Loading && System.Environment.TickCount64 < deadline) await Frames(1);
            Check(_playing && !Loading, "No terminó la carga del modo de prueba."); await Frames();
        }
        try
        {
            _launcher.RefreshRoomsOnBuild = false;
            _tutorialProgress = TutorialChapter.Basics;
            foreach (var size in new[] { new Vector2I(640, 450), new(960, 450), new(1440, 900) })
            {
                GetWindow().ContentScaleSize = size; GetWindow().Size = size; await Frames();
                Accounts.RestoreOfflineProfile(new("qa-navigation-account", "Navegación local", 0, 0, 0, new(), [])
                    { Access = new(MatchStatistics: true) });
                NavigateOptionAMenu(0); await Frames();
                Check(_launcher.FindChild("HomeAi", true, false) is Button { Visible: true } &&
                    _launcher.FindChild("LanServersScroll", true, false) == null &&
                    _launcher.FindChild("TutorialMode", true, false) == null,
                    "Falta el acceso contra IA o se recuperó alojamiento LAN.");
                Capture(size.X + "-inicio");
                // El botón real debe abrir una partida incluso con el servidor
                // desactivado y con una política antigua guardada en el dispositivo.
                var onlinePolicy = GameAvailability;
                try
                {
                    GameAvailability = onlinePolicy with { OnlineEnabled = false, LocalEnabled = false,
                        DisabledModes = [GameMode.Duel], DisabledMaps = [ArenaMapId.Classic] };
                    _launcher.ApplyAvailability();
                    var localCard = (Button)_launcher.FindChild("HomeAi", true, false);
                    ((ScrollContainer)_launcher.FindChild("HomeScroll", true, false)).EnsureControlVisible(localCard);
                    await Frames(); await Click(localCard);
                    Check(_launcher.PageForVerification == 2 && _launcher.RoomsForVerification == null,
                        "Contra la IA intenta abrir el directorio online.");
                    var mode = (OptionButton)_launcher.FindChild("LocalModeChoice", true, false);
                    var maps = (OptionButton)_launcher.FindChild("LocalMapChoice", true, false);
                    var bots = (OptionButton)_launcher.FindChild("LocalBotsChoice", true, false);
                    var botLevel = (OptionButton)_launcher.FindChild("LocalBotDifficulty", true, false);
                    if (size.X == 640)
                        Check(botLevel.GetSelectedId() == (int)BotDifficulty.Normal, "Los bots no empiezan en Normal.");
                    mode.Select(mode.GetItemIndex((int)GameMode.Defense));
                    mode.EmitSignal(OptionButton.SignalName.ItemSelected, mode.Selected);
                    bots.Select(bots.GetItemIndex(0));
                    bots.EmitSignal(OptionButton.SignalName.ItemSelected, bots.Selected);
                    Check(!botLevel.IsVisibleInTree() && ((Control)_launcher.FindChild("LocalDifficultyChoice", true, false)).IsVisibleInTree(),
                        "Sin aliados solo debe elegirse la dificultad de los enemigos.");
                    mode.Select(mode.GetItemIndex((int)GameMode.Duel));
                    mode.EmitSignal(OptionButton.SignalName.ItemSelected, mode.Selected);
                    maps.Select(maps.GetItemIndex((int)ArenaMapId.Classic));
                    await Frames();
                    Check(mode.ItemCount == 4 && maps.ItemCount > 0 && bots.ItemCount == 1 && bots.GetSelectedId() == 1,
                        "La configuración local no conserva el duelo contra un bot.");
                    Check(botLevel.IsVisibleInTree() && !botLevel.Disabled && botLevel.Size.X >= 160 && botLevel.ItemCount == 3 &&
                        Enumerable.Range(0, 3).Select(i => botLevel.GetItemText(i)).SequenceEqual(new[] { "Fácil", "Normal", "Difícil" }),
                        "El selector de los bots no ofrece los tres niveles.");
                    botLevel.Select(botLevel.GetItemIndex((int)BotDifficulty.Hard));
                    await Frames();
                    Capture(size.X + "-contra-ia");
                    if (size.X == 960)
                    {
                        var play = _launcher.MobilePrimaryButtons.Single(b => b.Text == "Jugar en local");
                        Check(!play.Disabled, "El modo local depende de la disponibilidad online.");
                        await Click(play); await Ready();
                        Check(_connection == null && _practice?.Options.Mode == GameMode.Duel &&
                            _practice.Players.Count == 2 && _practice.Players.Values.Count(p => p.Bot) == 1 &&
                            _practice.Options.BotDifficulty == BotDifficulty.Hard,
                            "No se inició el duelo local con un bot en Difícil.");
                        ReturnToLauncher();
                    }
                }
                finally
                {
                    GameAvailability = onlinePolicy;
                    _launcher.ApplyAvailability();
                    _launcher.OpenMobileSmokePage(0);
                }
                await Frames();
                foreach (int page in new[] { 0, 1, 2, 3, 4, 5, 7 })
                {
                    if (page is 1 or 2)
                    {
                        NavigateOptionAMenu(0); await Frames();
                        Check(_launcher.FindChild("OptionANav1", true, false) == null &&
                            _launcher.FindChild("OptionANav2", true, false) == null,
                            "PvP o IA siguen duplicados en la barra inferior.");
                        var card = (Button)_launcher.FindChild(page == 1 ? "HomePvp" : "HomeSurvival", true, false);
                        ((ScrollContainer)_launcher.FindChild("HomeScroll", true, false)).EnsureControlVisible(card);
                        await Frames(); await Click(card);
                    }
                    else if (page == 3)
                    {
                        var profile = (Button)_launcher.FindChild("HomeProfile", true, false);
                        var scroll = (ScrollContainer)_launcher.FindChild("HomeScroll", true, false);
                        scroll.EnsureControlVisible(profile); await Frames();
                        await Click(profile);
                        Check(_accountProfilePanel != null, "La tarjeta Mi perfil no abrió el perfil tras desplazarla a la vista.");
                    }
                    else NavigateOptionAMenu(page);
                    await Frames();
                    if (page is 1 or 2)
                        Check(_launcher.RoomsForVerification?.UsesPvpDirectory == true &&
                            (page != 2 || _launcher.RoomsForVerification.SurvivalSelected),
                            "El acceso no abre la modalidad online en el servidor configurado.");
                    Control screen = page switch { 1 or 2 => _launcher.RoomsForVerification!, 3 => _accountProfilePanel!, 4 => _equipmentPanel!,
                        5 => _menuHelp!, 7 => _itemShopPanel!, _ => _launcher };
                    Capture(size.X + "-menu-" + page);
                    foreach (var scroll in screen.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>())
                        scroll.ScrollVertical = int.MaxValue;
                    await Frames(); await Click(Exit(screen, "OptionANav0"));
                    Check(_equipmentPanel == null && _accountProfilePanel == null && _menuHelp == null &&
                        _itemShopPanel == null && _launcher.PageForVerification == 0, "La navegación Inicio queda bloqueada en " + page);
                }
                _launcher.OpenMobileSmokePage(1); Back(); await Frames();
                Check(_launcher.PageForVerification == 0, "Atrás no sale de la selección de modo.");
                OpenAccountProfile(); OpenMatchStatistics(); await Frames();
                Check(_statisticsPanel != null, "No se abrió la pantalla de estadísticas de prueba.");
                await Click(Exit(_statisticsPanel!, "StatisticsBack")); Check(_statisticsPanel == null && _accountProfilePanel != null,
                    "Atrás cierra Perfil por debajo de las estadísticas y deja la pantalla bloqueada.");
                OpenTouchSettings(); await Frames();
                Capture(size.X + "-ajustes-controles");
                ((ScrollContainer)_controlsSettings!.FindChild("TouchSettingsScroll", true, false)).ScrollVertical = int.MaxValue;
                await Frames(); await Click(Exit(_controlsSettings, "TouchSettingsCancel"));
                Check(!ControlsOpen && _accountProfilePanel != null, "Cancelar controles no vuelve a Perfil.");
                OpenBestiary(); await Frames();
                Capture(size.X + "-bestiario");
                await Click(Exit(_bestiaryPanel!, "BestiaryBack"));
                Check(_bestiaryPanel == null && _accountProfilePanel != null, "Volver del bestiario pierde Mi perfil.");
                await Click(Exit(_accountProfilePanel!, "ProfileBack"));
                Check(_accountProfilePanel == null && _launcher.PageForVerification == 0, "Volver de Mi perfil no recupera Inicio.");
                var loading = new LoadingScreen(); _ui.AddChild(loading); bool canceled = false;
                loading.Build("Mapa con un nombre largo para comprobar que no desplaza la cancelación", () => canceled = true);
                loading.UpdateProgress(75, new string('X', 300)); await Frames();
                Capture(size.X + "-carga");
                await Click(Exit(loading, "LoadingCancel")); Check(canceled, "Cancelar carga no responde."); loading.QueueFree(); await Frames();

                var lobby = new RoomLobby(); _ui.AddChild(lobby);
                lobby.Build(this, "127.0.0.1:1", "", "Navegación", 0, WizardType.Balanced, refreshRooms: false); await Frames();
                var openRoom = new RoomInfo("prueba", "Sala de prueba", GameMode.Duel, 1, 2, 0, true, 5, 75, false);
                Check(!RoomLobby.CanEnter(null) && RoomLobby.CanEnter(openRoom) &&
                    !RoomLobby.CanEnter(openRoom with { Players = 2 }) &&
                    !RoomLobby.CanEnter(openRoom with { BestOf = 5, InProgress = true }) &&
                    RoomLobby.CanEnter(openRoom with { BestOf = 1, InProgress = true }),
                    "El estado de entrada no coincide con la ocupación o el inicio de una serie.");
                Check(lobby.MobileRoomButtons.Length == 4 &&
                    lobby.MobileRoomButtons.Single(b => b.Text == "Entrar en sala").Disabled,
                    "La lista vacía permite entrar o duplica acciones.");
                await Click(lobby.MobileRoomButtons.Single(b => b.Text == "Crear sala"));
                Check(lobby.CreationOpen && lobby.MobileRoomButtons.Length == 2, "Crear sala no abre un formulario con dos acciones.");
                await Click(Exit(lobby, "RoomLobbyCreationBack"));
                Check(!lobby.CreationOpen && !lobby.IsQueuedForDeletion(), "Volver a salas sale del directorio.");
                await Click(Exit(lobby, "RoomLobbyBack")); Check(!GodotObject.IsInstanceValid(lobby) || lobby.IsQueuedForDeletion(), "No se sale de las salas.");
                _launcher.NavigateOptionA(2); await Frames();
                var survivalLobby = _launcher.RoomsForVerification!;
                Check(survivalLobby.CreationOpen, "Supervivencia no entra en creación.");
                Back(); await Frames();
                Check(!survivalLobby.CreationOpen && _launcher.RoomsForVerification == survivalLobby,
                    "Atrás del sistema no coincide con Volver a salas.");
                Back(); await Frames();
                Check(_launcher.RoomsForVerification == null && _launcher.PageForVerification == 0,
                    "Atrás del directorio no vuelve a Inicio.");
                bool left = false; var waiting = new RoomWaitingPanel(); _ui.AddChild(waiting); waiting.Build(_ => { }, () => left = true);
                var room = new GameWorld(new() { Mode = GameMode.Duel }); var host = room.AddPlayer("Anfitrión", 0)!;
                room.AddPlayer("Rival", 1);
                await VerifyWaitingRoomPortraits(waiting, room.Snapshot() with
                    { WaitingForPlayers = true, BestOf = 5, LobbyHostId = host.Id }, host.Id);
                await Frames(); Capture(size.X + "-sala-espera");
                await Frames(); await Click(Exit(waiting, "WaitingRoomExit")); Check(left, "Salir de la sala de espera no responde."); waiting.QueueFree();

                StartPractice("Navegación", 0, GameMode.Defense, 0, map: ArenaMapId.Bastion); await Ready();
                Check(!TutorialActive && _practice?.IsDefense == true, "El tutorial se interpone al empezar Supervivencia.");
                Capture(size.X + "-hud-manual");
                if (Ui.IsMobile && _touch != null)
                {
                    _touch.ConfigureSpellShortcuts(new() { Enabled = true }); await Frames();
                    Capture(size.X + "-hud-automatico");
                    _touch.ConfigureSpellShortcuts(CurrentSpellShortcuts); await Frames();
                }
                OpenPersonalDamageSummary(); await Frames();
                _defensePanel!.CloseShop(); await Frames();
                var damageCard = (Control)_personalDamagePanel!.FindChild("PersonalDamageCard", true, false);
                Check(ViewingDamageSummary && _practice!.DefensePaused && GetViewport().GetVisibleRect().Encloses(damageCard.GetGlobalRect()),
                    "El resumen personal no pausa al humano vivo o queda fuera de la pantalla.");
                Check(!_defensePanel.EquippedHud.IsVisibleInTree() &&
                    _personalDamagePanel.GetIndex() > _defensePanel.GetIndex(),
                    "Cerrar la tienda deja los ítems equipados delante del resumen personal.");
                Check(((GridContainer)_personalDamagePanel.FindChild("PersonalDamageTable", true, false)).GetChildCount() == 40 &&
                    ((StatisticsBarChart)_personalDamagePanel.FindChild("PersonalElementDamageBars", true, false)).Categories.Length == 9,
                    "El resumen personal no incluye los ocho elementos y el daño sin elemento.");
                var damageBars = (StatisticsBarChart)_personalDamagePanel.FindChild("PersonalElementDamageBars", true, false);
                Check(damageBars.Percentage && !damageBars.DataScale.Logarithmic && damageBars.ScaleMaximum == 100 &&
                    ((ElementTextLabel)_personalDamagePanel.FindChild("PersonalDamageAbsorbed", true, false)).Text.Contains("tu escudo"),
                    "El resumen personal pierde la escala porcentual lineal o la absorción propia.");
                ((ScrollContainer)_personalDamagePanel.FindChild("PersonalDamageScroll", true, false)).ScrollVertical = int.MaxValue;
                await Frames(); Capture(size.X + "-dano-personal");
                await Click(Exit(_personalDamagePanel, "PersonalDamageClose"));
                Check(!ViewingDamageSummary && !_practice!.DefensePaused, "Cerrar el resumen dejó pausada la partida.");
                Check(_defensePanel.EquippedHud.IsVisibleInTree(), "El equipo no vuelve al cerrar el resumen.");
                _networkStatsTime = 0;
                _defensePanel.SetNetworkStats("FPS: 60 | Ping: 54 ms\n↑ 0,6 KB/s · ↓ 3,9 KB/s\nTotal: ↑ 37,4 KB · ↓ 1992,6 KB");
                const string longLoot = "Nuevo objeto temporal: Anillo mágico de Rayo · Mítico · Nivel 10\nEscudo protector, potencia elemental y una descripción larga de su habilidad especial.";
                _hud!.RewardNotice(longLoot); await Frames(3);
                var rewardCard = (Control)_hud.FindChild("MatchRewardBackground", true, false);
                AssertVisibleTextFits(_hud);
                var rewardText = (ElementTextLabel)_hud.FindChild("MatchRewardNotice", true, false);
                Capture(size.X + "-aviso-botin");
                Check(rewardText.GetParsedText() == longLoot && rewardCard.IsVisibleInTree() &&
                    GetViewport().GetVisibleRect().Grow(1).Encloses(rewardCard.GetGlobalRect()) &&
                    !rewardCard.GetGlobalRect().Intersects(_defensePanel.SummaryRectForVerification),
                    $"El aviso de botín queda detrás del panel de ping y datos tras crecer su contenido. Pantalla {size}, visible {rewardCard.IsVisibleInTree()}, tarjeta {rewardCard.GetGlobalRect()}, datos {_defensePanel.SummaryRectForVerification}, texto completo {rewardText.GetParsedText() == longLoot}.");
                if (_touch != null)
                    Check(_touch.LayoutRectangles.Where(pair => !_touch.Settings.Hidden(pair.Key)).All(pair =>
                        !rewardCard.GetGlobalRect().Intersects(new Rect2(pair.Value.Position + _touch.GlobalPosition, pair.Value.Size))),
                        "El aviso de botín tapa un control táctil.");
                var dismissReward = (Button)rewardCard;
                _moveTo = false;
                await Click(dismissReward);
                Check(!rewardCard.Visible && !_moveTo, "Cerrar el aviso de botín con el ratón mueve al jugador o mantiene el aviso.");
                _hud.RewardNotice("Otro objeto temporal"); await Frames();
                Check(rewardCard.Visible, "Un aviso cerrado no permite mostrar el siguiente objeto.");
                OpenPersonalDamageSummary(); await Frames();
                Check(!rewardCard.IsVisibleInTree() && !_defensePanel.EquippedHud.IsVisibleInTree(),
                    "El resumen deja visibles avisos o ítems del HUD.");
                _hud.Update(_snapshot!, _localId, _serverName, 3);
                ClosePersonalDamageSummary(); await Frames();
                Check(rewardCard.IsVisibleInTree(), "El aviso caduca mientras permanece oculto por un resumen.");
                if (_touch != null)
                {
                    bool emulateMouse = Input.EmulateMouseFromTouch;
                    var noticeActions = new List<ClientMessage>();
                    void TrackNoticeAction(ClientMessage message) => noticeActions.Add(message);
                    _touch.ActionRequested += TrackNoticeAction;
                    try
                    {
                        Input.EmulateMouseFromTouch = true;
                        Vector2 point = dismissReward.GetGlobalRect().GetCenter();
                        Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = point, Pressed = true });
                        Input.FlushBufferedEvents(); await Frames(1);
                        Check(_touch.Movement == Vector2.Zero && noticeActions.Count == 0,
                            "Tocar el aviso de botín activa movimiento o un hechizo.");
                        Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = point, Pressed = false });
                        Input.FlushBufferedEvents(); await Frames();
                        Check(!rewardCard.Visible && _touch.Movement == Vector2.Zero && noticeActions.Count == 0,
                            "El aviso no cierra al tocarlo o el gesto llega a los controles del juego.");
                    }
                    finally { _touch.ActionRequested -= TrackNoticeAction; Input.EmulateMouseFromTouch = emulateMouse; }
                }
                var player = _practice!.Players[_localId];
                var grant = typeof(GameWorld).GetMethod("GrantDefenseItem", BindingFlags.NonPublic | BindingFlags.Instance)!;
                var boots = EquipmentCatalogue.Generate(new(961), tier: ItemTier.Silver, slot: EquipmentSlot.Boots);
                var otherBoots = EquipmentCatalogue.Generate(new(962), tier: ItemTier.Gold, slot: EquipmentSlot.Boots);
                grant.Invoke(_practice, [player, boots]); grant.Invoke(_practice, [player, otherBoots]);
                await Frames(); var shop = _defensePanel!;
                foreach (int section in new[] { 0, 2, 3, 4, 5, 6 })
                {
                    shop.OpenShop(); await Frames();
                    Check(!((Button)shop.FindChild("DefenseShopBack", true, false)).Visible &&
                        ((GridContainer)shop.FindChild("DefenseMenu", true, false)).GetChildren()
                            .OfType<Button>().Count(b => b.Visible) == 5, "Acciones redundantes en Supervivencia sin bots.");
                    if (section == 4)
                    {
                        shop.ShowSection(0);
                        ((Button)shop.FindChild("DefenseGuide", true, false)).EmitSignal(Button.SignalName.Pressed);
                    }
                    else if (section == 6)
                    {
                        shop.ShowSection(1); await Frames();
                        ((MenuButton)shop.EquipmentInventory!.FindChild("EquipmentActions", true, false)).GetPopup()
                            .EmitSignal(PopupMenu.SignalName.IdPressed, 6L);
                    }
                    else shop.ShowSection(section);
                    await Frames();
                    AssertVisibleTextFits(shop);
                    Check(!((Control)shop.FindChild("DefenseMenu", true, false)).IsVisibleInTree() &&
                        ((Control)shop.FindChild("DefenseSection" + section, true, false)).IsVisibleInTree(),
                        "Un apartado mezcla el menú con su contenido: " + section);
                    ((ScrollContainer)shop.FindChild("DefenseShopScroll", true, false)).ScrollVertical = int.MaxValue;
                    await Frames(); await Click(Exit(shop, "DefenseShopBack"));
                    if (section == 4) await Click(Exit(shop, "DefenseShopBack"));
                    if (section == 6) await Click(Exit(shop.EquipmentInventory!, "EquipmentBackToShop"));
                    Check(shop.ShopOpen && _practice.DefensePaused && ((Control)shop.FindChild("DefenseMenu", true, false)).IsVisibleInTree() &&
                        !((Control)shop.FindChild("DefenseSection" + section, true, false)).IsVisibleInTree(),
                        "Atrás no vuelve al menú o reanuda el combate: " + section);
                    await Frames(); await Click(Exit(shop, "DefenseShopClose"));
                    Check(!shop.ShopOpen && !_practice.DefensePaused, "Una pestaña de Supervivencia no permite continuar: " + section);
                }
                shop.OpenShop(); shop.ShowSection(1); await Frames();
                var inventory = shop.EquipmentInventory!;
                Exit(inventory, "EquipmentResumeGame"); await Click(Exit(inventory, "EquipmentBackToShop"));
                Check(shop.EquipmentInventory == null && shop.ShopOpen && _practice.DefensePaused &&
                    ((Control)shop.FindChild("DefenseMenu", true, false)).IsVisibleInTree(), "Atrás del inventario no devuelve al menú pausado.");
                shop.ShowSection(1); await Frames(); inventory = shop.EquipmentInventory!;
                inventory.PressInspect(EquipmentSlot.Boots); inventory.PressChoice(otherBoots.Id);
                ((Button)inventory.FindChild("EquipmentTotalsTab", true, false)).EmitSignal(Button.SignalName.Pressed);
                await Frames(); Capture(size.X + "-supervivencia-inventario");
                await Click(Exit(inventory, "EquipmentResumeGame"));
                Check(shop.EquipmentInventory == null && !shop.ShopOpen && !_practice.DefensePaused &&
                    _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId).Items.Single(i => i.Item.Id == otherBoots.Id).Equipped,
                    "Continuar no guarda la selección, no cierra ambas pantallas o no reanuda el combate.");

                shop.OpenShop(); shop.ShowSection(1); await Frames(); inventory = shop.EquipmentInventory!;
                inventory.PressInspect(EquipmentSlot.Boots); inventory.PressChoice(boots.Id);
                var menu = ((MenuButton)inventory.FindChild("EquipmentActions", true, false)).GetPopup();
                menu.EmitSignal(PopupMenu.SignalName.IdPressed, 4L); await Frames();
                var discard = (ConfirmationDialog)inventory.FindChild("DiscardEquipmentChanges", true, false);
                Check(discard.Visible, "Falta la salida para descartar una configuración sin guardar.");
                Back(); await Frames(); Check(!discard.Visible && shop.EquipmentInventory == inventory, "Atrás descarta cambios sin confirmar.");
                menu.EmitSignal(PopupMenu.SignalName.IdPressed, 4L); discard.EmitSignal(ConfirmationDialog.SignalName.Confirmed); await Frames();
                Check(shop.EquipmentInventory == null && _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId)
                    .Items.Single(i => i.Item.Id == otherBoots.Id).Equipped, "Descartar modifica la configuración confirmada."); shop.CloseShop();

                var markBoots = EquipmentCatalogue.Generate(new(963), tier: ItemTier.Mythic, slot: EquipmentSlot.Boots)
                    with { Affix = new(ItemAffixKind.ArcaneMark, 2) };
                var echoHat = EquipmentCatalogue.Generate(new(964), tier: ItemTier.Mythic, slot: EquipmentSlot.Hat)
                    with { Affix = new(ItemAffixKind.ArcaneEcho, 2) };
                grant.Invoke(_practice, [player, markBoots]); grant.Invoke(_practice, [player, echoHat]); await Frames();
                shop.OpenShop(); shop.ShowSection(6); await Frames();
                var setupScroll = (ScrollContainer)shop.FindChild("DefenseShopScroll", true, false);
                Check(setupScroll.Size.Y > 70, "Las pestañas dejan sin espacio la configuración predeterminada.");
                void SelectSetup(string name, int id)
                {
                    var option = (OptionButton)shop.FindChild(name, true, false);
                    int index = option.GetItemIndex(id); option.Select(index); option.EmitSignal(OptionButton.SignalName.ItemSelected, (long)index);
                }
                SelectSetup("SurvivalSetupElement", (int)Element.Arcane);
                SelectSetup("SurvivalSetupPriority0", (int)ItemAffixKind.ArcaneMark);
                var priority = (OptionButton)shop.FindChild("SurvivalSetupPriority0", true, false);
                var elementChoice = (OptionButton)shop.FindChild("SurvivalSetupElement", true, false);
                int mark = priority.GetItemIndex((int)ItemAffixKind.ArcaneMark), chain = priority.GetItemIndex((int)ItemAffixKind.LightningChain);
                Check(Enum.GetValues<ItemAffixKind>().All(kind =>
                    priority.GetItemIcon(priority.GetItemIndex((int)kind)) != null &&
                    priority.GetItemText(priority.GetItemIndex((int)kind)).Contains("Mítico")),
                    "Una elección de mejora no identifica su efecto con icono o su calidad.");
                Check(priority.GetItemIcon(mark) != null && priority.GetItemIcon(chain) != null &&
                    priority.GetItemText(mark).StartsWith("Afín") && !priority.GetItemText(chain).StartsWith("Afín"), "No resalta los afijos de Arcano.");
                SelectSetup("SurvivalSetupElement", (int)Element.Lightning); await Frames();
                Check(priority.GetItemIcon(mark) != null && priority.GetItemIcon(chain) != null &&
                    !priority.GetItemText(mark).StartsWith("Afín") && priority.GetItemText(chain).StartsWith("Afín") &&
                    priority.GetSelectedId() == (int)ItemAffixKind.ArcaneMark && elementChoice.GetSelectedId() == (int)Element.Lightning &&
                    !_practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId).EquipmentSetup.Enabled,
                    "Cambiar el elemento no actualiza el resaltado, pierde la prioridad o activa ventas sin aplicar.");
                SelectSetup("SurvivalSetupElement", (int)Element.Arcane);
                var priorities = Enumerable.Range(0, SurvivalEquipmentSetup.MaximumPriorities)
                    .Select(i => (OptionButton)shop.FindChild("SurvivalSetupPriority" + i, true, false)).ToArray();
                Check(priorities.All(choice => choice.IsItemDisabled(choice.GetItemIndex((int)ItemAffixKind.ArcaneMark)) ==
                    (choice != priority) && !choice.IsItemDisabled(0)),
                    "Un afijo elegido sigue disponible en otra prioridad o bloquea Sin prioridad.");
                SelectSetup("SurvivalSetupPriority0", priority.GetItemId(0));
                Check(priorities.All(choice => !choice.IsItemDisabled(choice.GetItemIndex((int)ItemAffixKind.ArcaneMark))),
                    "Quitar una prioridad no vuelve a habilitar su afijo.");
                SelectSetup("SurvivalSetupPriority0", (int)ItemAffixKind.ArcaneMark);
                SelectSetup("SurvivalSetupPriority1", (int)ItemAffixKind.ArcaneEcho);
                Check(priorities.All(choice => choice.IsItemDisabled(choice.GetItemIndex((int)ItemAffixKind.ArcaneEcho)) ==
                    (choice != priorities[1])), "Una selección posterior solo bloquea duplicados en prioridades inferiores.");
                async Task ClickSetup(Button button)
                {
                    await Frames();
                    setupScroll.EnsureControlVisible(button);
                    await Frames();
                    Check(button.IsVisibleInTree() && !button.Disabled &&
                        setupScroll.GetGlobalRect().Grow(1).Encloses(button.GetGlobalRect()) &&
                        GetViewport().GetVisibleRect().Grow(1).Encloses(button.GetGlobalRect()),
                        "Botón de configuración fuera del área visible: " + button.Name + " " + button.GetGlobalRect());
                    await Click(button);
                }
                var setupApply = (Button)shop.FindChild("SurvivalSetupApply", true, false);
                await ClickSetup(setupApply);
                var selectedSetup = _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(selectedSetup.EquipmentSetup.Enabled && selectedSetup.Modifiers.ArcaneMark == 2 && selectedSetup.Modifiers.ArcaneEcho == 2 &&
                    selectedSetup.Items.Length == 4 && selectedSetup.AutoSold == 0 &&
                    selectedSetup.Items.Any(i => i.Item.Id == boots.Id) && selectedSetup.Items.Any(i => i.Item.Id == otherBoots.Id),
                    "La nueva pestaña no equipa Marca y Eco o vende las botas que ya se habían equipado.");
                shop.ShowSection(1); await Frames(); inventory = shop.EquipmentInventory!; inventory.PressInspect(EquipmentSlot.Boots); await Frames();
                ((MenuButton)inventory.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 5L);
                Check(((OptionButton)inventory.FindChild("EquipmentAutoSellLimit_Boots", true, false)).Disabled,
                    "El filtro por calidad compite con la configuración automática.");
                inventory.HandleBack();
                var manualBoots = EquipmentCatalogue.Generate(new(965), tier: ItemTier.Mythic, slot: EquipmentSlot.Boots)
                    with { Affix = new(ItemAffixKind.DoubleBurn) };
                grant.Invoke(_practice, [player, manualBoots]); await Frames();
                Check(!((Button)inventory.FindChild("EquipmentEquip_" + manualBoots.Id, true, false)).Disabled,
                    "La selección automática bloquea el botón de equipar.");
                inventory.PressChoice(manualBoots.Id); await Frames();
                var manualSetup = _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(manualSetup.EquipmentSetup.Enabled && manualSetup.ManualEquipmentSlots.Contains(EquipmentSlot.Boots) &&
                    manualSetup.Items.Single(i => i.Item.Id == manualBoots.Id).Equipped && manualSetup.Items.Single(i => i.Item.Id == echoHat.Id).Equipped,
                    "Equipar manualmente desactiva el automático, no conserva la elección o cambia otras ranuras.");
                await Click(Exit(inventory, "EquipmentBackToShop")); shop.ShowSection(6); await Frames();
                await ClickSetup(setupApply);
                var resetSetup = _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(resetSetup.ManualEquipmentSlots.Length == 0 && resetSetup.Items.Single(i => i.Item.Id == markBoots.Id).Equipped,
                    "Aplicar no restablece la selección automática de una ranura manual.");
                await ClickSetup((Button)shop.FindChild("SurvivalSetupDisable", true, false));
                Check(!_practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId).EquipmentSetup.Enabled &&
                    !SurvivalPreferences.SurvivalEquipment.Enabled, "Desactivar no se aplica o no se recuerda.");
                shop.CloseShop();

                ToggleHelp(); await Frames();
                _help.OpenTopic(HelpTopic.Modes); await Frames();
                Check(_help.FindChildren("*", "Control", true, false).OfType<ElementTextLabel>()
                    .Any(label => label.IsVisibleInTree() && label.Text == MatchRules.Objective(_snapshot!.Mode, _snapshot.ScoreLimit, _snapshot.StartingTickets, _snapshot.Map)),
                    "La ayuda no muestra el objetivo de la partida actual.");
                Back(); await Frames(); Check(_help.Visible, "Atrás desde un tema cierra la guía completa.");
                _help.ScrollToEnd(); await Frames();
                Capture(size.X + "-ayuda"); await Click(Exit(_help, "InGameHelpClose")); Check(!_help.Visible, "La ayuda no cierra tras desplazarla.");
                TogglePause(); await Frames(); _responsivePauseScroll!.ScrollVertical = int.MaxValue; await Frames();
                Capture(size.X + "-pausa"); await Click(Exit(_pause, "PauseResume")); Check(!_paused && !_pause.Visible, "Continuar queda fuera del menú de pausa.");
                TogglePause(); OpenRelics(); await Frames(); Check(_relicWindow?.Visible == true, "No se abrió Reliquias.");
                Back(); await Frames(); Check(_relicWindow?.Visible != true && _paused, "Atrás de Reliquias no vuelve al menú de pausa.");
                Back(); await Frames(); Check(!_paused, "Atrás de la pausa no restaura el juego.");
                player.Health = 0; player.Deaths = 1; player.Respawn = 4.5f; player.Invulnerable = 0; await Frames();
                Check(!ViewingDamageSummary && !_practice!.DefensePaused && player.Respawn < 4.5f,
                    "Una caída con vidas restantes abre estadísticas o impide avanzar la reaparición.");
                typeof(GameWorld).GetMethod("Respawn", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_practice, [player]); await Frames();
                Check(!ViewingDamageSummary, "La reaparición abre el resumen de estadísticas.");
                var survivingAlly = _practice.AddPlayer("Aliado de prueba", 0)!;
                survivingAlly.Invulnerable = 100000;
                player.Health = 0; player.Deaths = DefenseRules.PlayerLives; player.Invulnerable = 0;
                typeof(GameWorld).GetMethod("CheckSurvivalEnd", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_practice, []); await Frames();
                Check(ViewingDamageSummary && !_practice.MatchEnded && !_defensePanel!.ShopOpen,
                    "Agotar las vidas no abre el resumen mientras un aliado continúa.");
                Back(); await Frames(); Check(!ViewingDamageSummary, "El resumen de eliminación vuelve a abrirse tras cerrarlo.");
                survivingAlly.Health = 0; survivingAlly.Deaths = DefenseRules.PlayerLives; survivingAlly.Respawn = 0;
                typeof(GameWorld).GetMethod("CheckSurvivalEnd", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(_practice, []); await Frames();
                Check(ViewingDamageSummary && !_defensePanel!.ShopOpen, "La tienda tapa el resumen final de Supervivencia.");
                Back(); await Frames(); Check(!ViewingDamageSummary, "Atrás no cierra el resumen final.");
                var finalSnapshot = _practice.Snapshot();
                _hud!.ScoreOpen = true; _hud.Update(finalSnapshot, _localId, "Local", 0);
                Check(((Control)_hud.FindChild("ScorePanel", true, false)).Visible && !_hud.RoundAnnouncementVisibleForSmoke &&
                    _hud.FindChild("ScoreCenter", true, false).GetIndex() > _hud.FindChild("HudCenteredNotices", true, false).GetIndex(),
                    "El aviso de fin de Supervivencia tapa la clasificación.");
                _hud.ScoreOpen = false; _hud.Update(finalSnapshot, _localId, "Local", 0);
                Check(_hud.RoundAnnouncementVisibleForSmoke, "Cerrar la tabla con el mismo estado no recupera el aviso final.");
                ReturnToLauncher(); await Frames();
                StartPractice("Navegación", 0, GameMode.Duel, 1); await Ready(); OpenPlayerEquipment(); await Frames();
                await Click(Exit(_playerEquipmentPanel!, "PlayerEquipmentBack")); Check(!InspectingEquipment, "La ficha del jugador no cierra.");
                ReturnToLauncher(); await Frames();
                GD.Print("NAVIGATION_VIEWPORT_OK: " + size + " · menús, estadísticas, daño porcentual y absorción, controles, salas, carga, siete apartados con Atrás, afijos resaltados por elemento, equipo predeterminado con Marca/Eco y venta, inventario, descarte, ayuda, pausa, reliquias y fichas.");
            }
            Check(_engineLog.ErrorCount == 0, "Godot registró errores durante la navegación.");
            CompleteMenuSmoke("NAVIGATION_SMOKE_OK: salidas visibles fuera del scroll, clic real, Escape/Atrás y guardado autoritativo antes de continuar.");
        }
        catch (Exception error) { GD.PushError("NAVIGATION_SMOKE_FAILED: " + error); GetTree().Quit(1); }
        finally { _navigationSmokeActive = false; _launcher.RefreshRoomsOnBuild = true; }
    }
}

using Arcana.Core;
using Godot;
using System.Collections;
using System.Reflection;

namespace Arcana.Client;

public partial class Main
{
    private const int DefenseSmokeStartingGold = 1500;
    private static int DefenseSmokeGoldAfterPowers => DefenseSmokeStartingGold - DefenseRules.AuraCost(0) - DefenseRules.PassiveCost(0);
    private bool _defenseAvatarReviewed;
    private bool _defenseSmoke;
    private int _defenseSmokeFrame, _defenseSmokePhase;
    private long _defensePauseTick;
    private string? _defenseCaptureDirectory;
    private string _defenseAccountBefore = "", _defenseCacheBefore = "";
    private EquipmentLoadout? _defenseChosenLoadout;
    private string _defenseSoldItem = "";
    private EquipmentItem? _defenseUpgradeBefore;
    private string[] _defenseItemsBeforeSupply = [];
    private long _defenseGoldAfterSale;
    private int _defenseTotalsReview, _defenseBulkReview;
    private string[] _defenseBulkItems = [];
    private string _defenseBulkFavorite = "";
    private long _defenseBulkGold;
    private int _defenseLiveSale;
    private EquipmentItem? _defenseOldBoots, _defenseNewBoots;

    private void StartDefenseSmoke(string[] arguments)
    {
        _defenseSmoke = true;
        _quickItemActions = arguments.Contains("--quick-item-actions");
        _defenseCaptureDirectory = arguments.FirstOrDefault(a => a.StartsWith("--defense-captures="))?["--defense-captures=".Length..];
        if (!Ui.IsMobile)
        {
            string size = arguments.FirstOrDefault(a => a.StartsWith("--smoke-viewport="))?["--smoke-viewport=".Length..] ?? "1440x900";
            string[] parts = size.Split('x');
            GetWindow().ContentScaleSize = new(int.Parse(parts[0]), int.Parse(parts[1]));
            GetWindow().Size = GetWindow().ContentScaleSize;
        }
        StartPractice("Defensor", 0, GameMode.Defense, 1, map: ArenaMapId.Bastion);
        var world = _practice!;
        object Field(string name) => typeof(GameWorld).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(world)!;
        void Call(string name, params object[] values) => typeof(GameWorld).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(world, values);
        // La escena comprueba compras sobre ocho piezas conocidas. La velocidad de render
        // del runner no debe permitir que el bot genere botín adicional antes de abrir la tienda.
        // Los enemigos de este escenario infligen 600 de daño. El jugador y el
        // bot deben llegar vivos a la comprobación de economía, con su protección
        // renovada durante la preparación, sin superar los 1,2 s del protocolo.
        // La caída y reaparición del bot se comprueban explícitamente más adelante.
        foreach (var bot in world.Players.Values.Where(p => p.Bot))
        {
            bot.BotDecision = 10000;
            bot.Invulnerable = 1.2f;
        }
        typeof(GameWorld).GetField("_spawnClock", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(world, 10000f);
        var p = world.Players[_localId];
        var progress = ((IDictionary)Field("_defenders"))[p.Id]!;
        progress.GetType().GetField("Gold")!.SetValue(progress, DefenseSmokeStartingGold);
        progress.GetType().GetField("Level")!.SetValue(progress, 6);
        foreach (var slot in Enum.GetValues<EquipmentSlot>().Where(s => !RingEffects.IsRing(s)))
            Call("GrantDefenseItem", p, EquipmentCatalogue.Generate(new(100 + (int)slot), tier: ItemTier.Gold, slot: slot));
        foreach (var slot in Enum.GetValues<EquipmentSlot>().Where(s => !RingEffects.IsRing(s)))
            Call("GrantDefenseItem", p, EquipmentCatalogue.Generate(new(200 + (int)slot), tier: ItemTier.Platinum, slot: slot));
        typeof(GameWorld).GetField("_defenseDifficulty", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(world, 10);
        typeof(GameWorld).GetField("_defenseElapsed", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(world, 810.0);
        typeof(GameWorld).GetField("<Tick>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(world, 48600L);
        p.BuffStacks[(int)BuffKind.Energy] = 2;
        p.Invulnerable = 1.2f;
        Call("TrySpawnMinion", MinionKind.Boss);
        foreach (var kind in new[] { MinionKind.Runner, MinionKind.Brute, MinionKind.Bomber, MinionKind.Shaman })
            Call("TrySpawnMinion", kind);
        for (int i = 0; i < 16; i++) Call("SpawnMinion");
        var combatants = (Dictionary<int, Wizard>)Field("_combatants");
        int index = 0;
        foreach (var m in world.Snapshot().Defense!.Minions)
        {
            var position = new V2(-12 + index % 7 * 3f, (index / 7 - 1) * 3);
            // La sala inicial cambia de forma con la semilla.
            if (world.Map.Walkable(position)) combatants[m.Id].Position = position;
            index++;
        }
        foreach (var minion in ((IDictionary)Field("_minions")).Values) minion!.GetType().GetField("Attack")!.SetValue(minion, 600f);

        _snapshot = world.Snapshot();
        _defenseAccountBefore = Protocol.Serialize(Accounts.Profile);
        _defenseCacheBefore = System.IO.File.Exists(AccountCache) ? System.IO.File.ReadAllText(AccountCache) : "";
    }

    private bool CheckDefenseSmoke()
    {
        if (!_defenseSmoke || Loading || !_playing) return false;
        if (_defenseLootReview != null) return CheckDefenseLootReview();
        try
        {
            // El combate preparatorio no debe decidir al azar si el comprador o
            // el bot sobreviven, en función de la semilla o del FPS del runner.
            // No se revive a nadie: la compra sigue exigiendo magos vivos y oro.
            // Solo afecta al escenario de prueba; no modifica el juego ni el protocolo.
            if (_defenseSmokePhase < 3)
                foreach (var defender in _practice!.Players.Values.Where(p => p.Alive))
                    defender.Invulnerable = 1.2f;
            if (++_defenseSmokeFrame < (_defenseSmokePhase >= 4 ? 15 : 45)) return false;
            _defenseSmokeFrame = 0;
            void Check(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
            var panel = _defensePanel ?? throw new InvalidOperationException("No se construyó el panel de defensa.");
            var state = _practice!.Snapshot(); SnapshotValidation.Check(state);
            if (_defenseSmokePhase == 0)
            {
                Check(panel.EquippedStripSlotsForVerification == 6, "El resumen de equipo no muestra las seis ranuras.");
                foreach (var kind in Enum.GetValues<ItemAffixKind>())
                    Check(EquipmentIcons.Affix(kind) != null, "Falta un icono de mejora: " + kind);
                var equippedStrip = (Control)panel.FindChild("SurvivalEquippedItems", true, false);
                Check(!equippedStrip.FindChildren("*", "Control", true, false).OfType<ElementTextLabel>().Any() &&
                    !equippedStrip.FindChildren("*", "Label", true, false).Any(), "El equipamiento en partida contiene rótulos.");
                foreach (var cell in equippedStrip.GetChildren().OfType<Button>())
                {
                    Check(string.IsNullOrEmpty(cell.Text) && GetViewport().GetVisibleRect().Encloses(cell.GetGlobalRect()),
                        "Una pieza equipada muestra texto o sale de pantalla.");
                    Check(cell.GetChildren().OfType<TextureRect>().Count() == 2 && cell.GetChildren().OfType<EquipmentItemIndicators>().Count() == 1,
                        "Falta la silueta, efecto o indicador de calidad y mejoras.");
                    Check(cell.ClipContents && Mathf.IsEqualApprox(cell.Size.X, cell.Size.Y), "La casilla de equipo no es cuadrada o no contiene sus iconos.");
                    var inner = new Rect2(Vector2.One * 5, cell.Size - Vector2.One * 10);
                    foreach (var icon in cell.GetChildren().OfType<Control>().Where(c => c is TextureRect or ElementIcon))
                        Check(inner.Encloses(new Rect2(icon.Position, icon.Size)), "Una silueta, elemento o atributo extra invade el borde de la casilla.");
                    Check(cell.GetGlobalRect().Position.Y < GetViewport().GetVisibleRect().Size.Y / 2,
                        "El equipo predeterminado no está en la zona superior.");
                }
                Check(state.Defense!.Minions.Length > 0 && _renderer.DefenseMinionVisualCount > 0, "No se dibujaron minions.");
                _renderer.VerifyEnemyCasterMotion(state, _localId);
                if (_touch != null)
                {
                    var rectangles = _touch.ButtonRectanglesForVerification;
                    var selected = ((Control)_hud!.FindChild("SpellControlsPanel", true, false)).GetGlobalRect();
                    var magicks = ((Control)_touch.FindChild("TouchMagick0", true, false)).GetGlobalRect();
                    var timer = (Control)_hud.FindChild("HudTopCenter", true, false);
                    Check(timer.GetGlobalRect().Size.Y <= GetViewport().GetVisibleRect().Size.Y * .25f,
                        $"La cabecera de Supervivencia ocupa demasiado espacio: {timer.GetGlobalRect()}.");
                    Check(magicks.Position.Y - selected.End.Y is >= 0 and <= 20,
                        $"Los elementos seleccionados no están pegados a los hechizos especiales: {selected} / {magicks}, pantalla {GetViewport().GetVisibleRect().Size}.");
                    Check(rectangles.Length == (_touch.AutomaticSpells ? 11 : 17) &&
                        ((Control)_touch.FindChild("TouchSpellDefense", true, false)).Visible == _touch.AutomaticSpells &&
                        ((Control)_touch.FindChild("TouchElementFire", true, false)).Visible != _touch.AutomaticSpells &&
                        !_touch.FindChildren("*", "Control", true, false).OfType<ElementTextLabel>().Any(l => l.Text is "Bastón" or "Vaciar"),
                        "Los controles visibles no corresponden al modo de hechizos elegido.");
                    foreach (string name in new[] { "TouchSelf", "TouchNova" })
                    {
                        var action = ((Control)_touch.FindChild(name, true, false)).GetGlobalRect();
                        Check(action.Position.X > GetViewport().GetVisibleRect().Size.X / 2,
                            $"Sobre mí o En área no están en la derecha: {name} {action}, pantalla {GetViewport().GetVisibleRect().Size}, ajuste {_touch.FittedScale}. " +
                            string.Join("; ", _touch.LayoutRectangles.Select(p => p.Key + "=" + p.Value)));
                        Check(!action.Intersects(((Control)_hud!.FindChild("SpellControlsPanel", true, false)).GetGlobalRect()),
                            "Sobre mí o En área tapan los elementos seleccionados.");
                    }
                    foreach (var buttonRect in rectangles)
                    {
                        Check(GetViewport().GetVisibleRect().Encloses(buttonRect), "Un botón táctil desborda la pantalla: " + buttonRect);
                        Check(!buttonRect.Intersects(panel.SummaryRectForVerification), "Las estadísticas cubren un botón táctil: " + buttonRect + " / " + panel.SummaryRectForVerification);
                    }
                    for (int a = 0; a < rectangles.Length; a++) for (int b = a + 1; b < rectangles.Length; b++)
                        Check(!rectangles[a].Intersects(rectangles[b]), $"Botones táctiles superpuestos: {a}, {b}.");
                    VerifyTouchClearance(_touch);
                    var open = (Button)panel.FindChild("DefenseShopButton", true, false);
                    Check(!_touch.Touch(99, open.GetGlobalRect().GetCenter(), true), "El joystick interceptó el botón de tienda.");
                }
                Check(_renderer.VisibleSurvivalSectors > 0 && _renderer.VisibleSurvivalSectors < _renderer.TotalSurvivalSectors,
                    "Se están dibujando todos los sectores en lugar de los próximos.");
                Check(_renderer.PreparedSurvivalSectors == _renderer.TotalSurvivalSectors &&
                    _renderer.PreparedMinionCapacity >= DefenseRules.MaxMinions,
                    "La partida comenzó sin terminar de preparar sectores y enemigos.");
                GD.Print($"SURVIVAL_PRELOAD_OK: {_renderer.PreparedSurvivalSectors} sectores y {_renderer.PreparedMinionCapacity} enemigos preparados.");
                Check(_renderer.FindChild("DefenseCastle", true, false) == null && panel.FindChild("DefenseRepairButton", true, false) == null,
                    "Sigue presente el castillo o su reparación.");
                var bonuses = (ElementTextLabel)panel.FindChild("DefenseCollectedRelics", true, false);
                Check(bonuses.Text.Contains("Energía ×2") && !bonuses.Text.Contains("TOTALES") && !bonuses.Text.Contains("Vida máxima extra") &&
                    !bonuses.Text.Contains("Aura") && !bonuses.IsVisibleInTree() &&
                    panel.FindChild("DefenseBonusScroll", true, false) == null &&
                    panel.SummaryRectForVerification.End.X < GetViewport().GetVisibleRect().Size.X / 2,
                    "Las reliquias deben estar en su menú, sin ocupar el lateral.");
                Check(!panel.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Volver al menú"),
                    "La tienda conserva el botón de volver al menú.");
                panel.Update(state, _localId, false, false);
                long beforeReuse = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 100; i++) panel.Update(state, _localId, false, false);
                long reuseBytes = GC.GetAllocatedBytesForCurrentThread() - beforeReuse;
                Check(reuseBytes < 65536 && ((GridContainer)panel.FindChild("DefenseTotals", true, false)).GetChildCount() == 0 &&
                    bonuses.Text.Contains("Energía ×2"), "El HUD recalcula tarjetas ocultas o pierde las mejoras al reutilizar el estado.");
                GD.Print($"DEFENSE_HUD_REUSE_OK: 100 fotogramas sin cambios, {reuseBytes} bytes, estadísticas ocultas sin construir.");
                CaptureDefense("01-partida");
                panel.OpenShop(); _defensePauseTick = _practice.Tick; _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 1)
            {
                var window = (PanelContainer)panel.FindChild("DefenseShopWindow", true, false);
                var viewport = GetViewport().GetVisibleRect(); var rect = window.GetGlobalRect();
                Check(viewport.Encloses(rect), "La tienda desborda el viewport: " + rect);
                Check(((ElementTextLabel)panel.FindChild("DefenseEquipmentSummary", true, false)).Text.Contains("/6 ranuras equipadas"),
                    "El resumen temporal no cuenta las dos ranuras de anillo.");
                Check(_touch?.Visible != true, "Los controles táctiles cubren la tienda.");
                Check(state.Defense!.Paused && state.Tick == _defensePauseTick, "La tienda no pausa con un humano y bot.");
                CaptureDefense("02-supervivencia");
                if (Ui.IsMobile) _Notification((int)NotificationWMGoBackRequest);
                else _UnhandledInput(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Escape });
                Check(!panel.ShopOpen && !_practice.DefensePaused && (!Ui.IsMobile || _touch?.Visible == true),
                    "Escape o Atrás de Android no cierra la tienda y restaura el combate.");
                panel.OpenShop();
                panel.ShowSection(2); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 2)
            {
                var aura = (Button)panel.FindChild("DefenseAura0", true, false);
                var passive = (Button)panel.FindChild("DefensePassive0", true, false);
                var buyer = state.Players.Single(p => p.Id == _localId);
                var wallet = state.Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(buyer.Alive && !state.MatchEnded && wallet.Gold == DefenseSmokeStartingGold,
                    $"Preparación de compra inválida: vivo={buyer.Alive}, vida={buyer.Health}, muertes={buyer.Deaths}, partida terminada={state.MatchEnded}, oro={wallet.Gold}.");
                Check(!aura.Disabled && !passive.Disabled,
                    $"No se pueden comprar poderes: aura={aura.Disabled}, pasiva={passive.Disabled}, oro={wallet.Gold}, tienda abierta={panel.ShopOpen}.");
                panel.ShowPowers(false); aura.EmitSignal(Button.SignalName.Pressed);
                panel.ShowPowers(true); passive.EmitSignal(Button.SignalName.Pressed);
                var after = _practice.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(after.Auras[0] == 1 && after.Passives[0] == 1 && after.Gold == DefenseSmokeGoldAfterPowers, "Los botones no compraron en la simulación pausada.");
                VerifyBotEconomyControls(panel, Check);
                panel.ShowSection(2);
                panel.ShowPowers(true);
                _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 3)
            {
                CaptureDefense("03-poderes"); panel.ShowSection(1); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 4)
            {
                var inventory = panel.EquipmentInventory ?? throw new InvalidOperationException("No se abrió el inventario temporal.");
                Check(inventory.TemporaryInventory && inventory.VisibleItems == 8 &&
                    inventory.FindChild("ResponsiveMenuShell", true, false) == null, $"Inventario temporal inesperado: temporal={inventory.TemporaryInventory}, piezas={inventory.VisibleItems}.");
                Button Tab(string name) => (Button)inventory.FindChild(name, true, false);
                if (_defenseTotalsReview == 0)
                {
                    CaptureDefense("04-inventario");
                    Tab("EquipmentTotalsTab").EmitSignal(Button.SignalName.Pressed);
                    _defenseTotalsReview = 1; return false;
                }
                if (_defenseTotalsReview == 1)
                {
                    AssertVisibleTableData(inventory, "EquipmentTotalsTable");
                    Check(inventory.Totals.Contains("procedencia") && inventory.Totals.Contains("Aplicado") &&
                        new[] { "Botas ·", "Gorro ·", "Pecho ·", "Arma ·" }.All(inventory.Totals.Contains),
                        "El inventario temporal no muestra las cuatro aportaciones y el total.");
                    CaptureDefense("04-desglose-equipo");
                    Tab("EquipmentItemsTab").EmitSignal(Button.SignalName.Pressed);
                    _defenseTotalsReview = 2; return false;
                }
                inventory.PressInspect(EquipmentSlot.Chest); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 5)
            {
                var inventory = panel.EquipmentInventory!;
                Check(inventory.PickerVisible && inventory.PickerColumns == 2 && inventory.PickerItems.Length == 2,
                    "El selector no muestra columnas de piezas de la ranura.");
                var lookup = state.Defense!.Defenders.Single(p => p.PlayerId == _localId).Items.ToDictionary(i => i.Item.Id);
                Check(inventory.PickerItems.Select(id => lookup[id].Item.Tier).SequenceEqual(new[] { ItemTier.Gold, ItemTier.Platinum }) &&
                    inventory.PickerItems[0] == inventory.PreviewProfile!.Loadout.Chest,
                    "La pieza equipada no aparece primero.");
                if (!_defenseAvatarReviewed)
                {
                Check(inventory.FindChild("EquipmentFilters", true, false) == null && inventory.FindChild("EquipmentSort", true, false) == null,
                    "El inventario conserva los filtros.");
                Check(!inventory.HasChanges && inventory.FindChildren("EquipmentComparison_*", "Control", true, false).Count > 0,
                    "Abrir una zona cambia el equipo o falta la comparación de atributos.");
                GD.Print("EQUIPMENT_AVATAR_OK: seis zonas y objetos a la derecha, sin filtros ni escrituras al seleccionar zona.");
                    _defenseAvatarReviewed = true; return false; // Espera la distribución real de las tarjetas reconstruidas.
                }
                foreach (string id in inventory.PickerItems) AssertPickerActions(inventory, id, checkLayout: true);
                CaptureDefense("05-selector-calidad");
                if (Ui.IsMobile) _Notification((int)NotificationWMGoBackRequest);
                else _UnhandledInput(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Escape });
                Check(!inventory.PickerVisible && panel.EquipmentInventory == inventory && panel.ShopOpen && _practice!.DefensePaused,
                    "Atrás no vuelve del selector al inventario manteniendo la pausa.");
                inventory.PressInspect(EquipmentSlot.Chest); inventory.PressChoice("");
                Check(inventory.PickerVisible && inventory.PreviewProfile!.Loadout.Chest == "" && lookup.Values.Any(i => i.Equipped && i.Item.Slot == EquipmentSlot.Chest),
                    "Quitar una pieza no se previsualiza manteniendo el equipo actual hasta salir.");
                foreach (var slot in Enum.GetValues<EquipmentSlot>().Where(s => !RingEffects.IsRing(s)))
                {
                    inventory.PressInspect(slot);
                    inventory.PressChoice(lookup.Values.Single(i => i.Item.Slot == slot && i.Item.Tier == ItemTier.Platinum).Item.Id);
                    Check(inventory.PickerVisible, "Equipar cerró el selector de piezas.");
                }
                _defenseChosenLoadout = inventory.PreviewProfile!.Loadout;
                Check(inventory.HasChanges && _practice!.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId)
                    .Items.Where(i => i.Equipped).All(i => i.Item.Tier == ItemTier.Gold), "Se aplicó la selección antes de salir.");
                panel.HandleBack(); panel.HandleBack(); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 6)
            {
                var player = state.Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(panel.EquipmentInventory == null && panel.ShopOpen && _practice!.DefensePaused &&
                    player.Items.Count(i => i.Equipped && i.Item.Tier == ItemTier.Platinum) == 4,
                    "Salir no aplicó las cuatro posiciones o reanudó el combate antes de cerrar la tienda.");
                panel.ShowSection(1);
                var inventory = panel.EquipmentInventory!;
                Check(!inventory.HasChanges && inventory.PreviewProfile!.Loadout == _defenseChosenLoadout, "Reabrir perdió el equipo elegido.");
                inventory.PressInspect(EquipmentSlot.Boots);
                _defenseUpgradeBefore = player.Items.Single(i => i.Item.Slot == EquipmentSlot.Boots && !i.Equipped).Item;
                string id = _defenseUpgradeBefore.Id;
                var wizard = state.Players.Single(p => p.Id == _localId);
                Button Upgrade() => (Button)inventory.FindChild("EquipmentUpgrade_" + id, true, false);
                inventory.UpdateDefenseInventory(player with { Gold = 0 }, wizard, false);
                Check(Upgrade().Disabled && Upgrade().TooltipText.Contains($"Faltan {DefenseRules.SurvivalUpgradeCost(_defenseUpgradeBefore.Tier, 0)} oro"), "No se desactiva la mejora sin oro suficiente.");
                inventory.PressUpgrade(id);
                Check(_practice!.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId).Gold == DefenseSmokeGoldAfterPowers,
                    "Un icono desactivado ha gastado oro.");
                inventory.UpdateDefenseInventory(player with { Items = player.Items.Select(i => i.Item.Id == id ? i with { Upgrades = 10 } : i).ToArray() }, wizard, false);
                Check(Upgrade().Disabled, "Se permite superar las diez mejoras.");
                inventory.UpdateDefenseInventory(player with { Items = player.Items.Select(i => i.Item.Id == id ? i with
                    { Upgrades = 9, Item = i.Item with { Bonuses = i.Item.Bonuses.Select(b => b with { Current = b.Maximum }).ToArray() } } : i).ToArray() }, wizard, false);
                Check(Upgrade().Disabled, "Se permite mejorar una pieza con todos sus atributos al máximo.");
                inventory.UpdateDefenseInventory(player, wizard, false);
                Check(!Upgrade().Disabled, "No se puede mejorar una pieza sin equiparla.");
                if (_quickItemActions) ClickItemWithPointer(inventory, "EquipmentUpgrade_" + id, 2);
                else inventory.PressUpgrade(id);
                _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 7)
            {
                if (_quickItemActions && ItemGestureRunning()) return false;
                var player = state.Defense!.Defenders.Single(p => p.PlayerId == _localId);
                var improved = player.Items.Single(i => i.Item.Id == _defenseUpgradeBefore!.Id);
                Check(improved.Upgrades == 1 && player.Gold == DefenseSmokeGoldAfterPowers - DefenseRules.SurvivalUpgradeCost(improved.Item.Tier, 0) &&
                    panel.EquipmentInventory?.Saving == false, $"La mejora no confirmó su efecto y coste: mejoras={improved.Upgrades}, oro={player.Gold}, esperado={DefenseSmokeGoldAfterPowers - DefenseRules.SurvivalUpgradeCost(improved.Item.Tier, 0)}, guardando={panel.EquipmentInventory?.Saving}, objetos={string.Join(", ", player.Items.Select(item => $"{item.Item.Slot}/{item.Item.Tier}:{item.Upgrades}"))}.");
                Check(!improved.Equipped && player.Items.Single(i => i.Item.Id == _defenseChosenLoadout!.Boots).Upgrades == 0 &&
                    panel.EquipmentInventory!.PreviewProfile!.Loadout == _defenseChosenLoadout && panel.EquipmentInventory.PickerVisible,
                    "Mejorar otra pieza cambia la equipación, mejora la pieza equivocada o cierra el selector.");
                Check(improved.Item.Bonuses.Zip(_defenseUpgradeBefore!.Bonuses).All(pair =>
                    pair.First.Current == MathF.Round(Math.Min(pair.Second.Maximum, pair.Second.Current + 0.01f), 4)),
                    "La mejora no respeta el incremento o el límite de cada atributo.");
                if (_quickItemActions) GD.Print("QUICK_UPGRADE_OK: doble clic/toque aplica una sola mejora y un solo cobro; límites de oro y nivel respetados.");
                var inventory = panel.EquipmentInventory!;
                Check(((Button)inventory.FindChild("EquipmentUpgrade_" + improved.Item.Id, true, false)).TooltipText.Contains($"{DefenseRules.SurvivalUpgradeCost(improved.Item.Tier, 1)} oro") &&
                    inventory.FindChild("EquipmentItemStats_" + improved.Item.Id, true, false).GetChildren().OfType<ElementTextLabel>()
                        .Any(label => label.Text.Contains(EquipmentCatalogue.Percent(improved.Item.Bonuses[0].Current))),
                    "El selector no actualiza el siguiente coste y las estadísticas mejoradas.");
                AssertItemDesign(inventory.FindChild("EquipmentCard_" + improved.Item.Id, true, false), improved.Item, improved.Upgrades);
                CaptureDefense("05-mejora-pieza");
                _defenseItemsBeforeSupply = player.Items.Select(i => i.Item.Id).ToArray();
                inventory.HandleBack();
                ((MenuButton)panel.EquipmentInventory!.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 0L);
                _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 8)
            {
                var player = state.Defense!.Defenders.Single(p => p.PlayerId == _localId);
                Check(player.Items.Length == 9 && player.Gold == DefenseSmokeGoldAfterPowers - DefenseRules.SupplyCost - DefenseRules.SurvivalUpgradeCost(_defenseUpgradeBefore!.Tier, 0) && panel.EquipmentInventory?.Saving == false,
                    "Comprar una pieza no actualizó el inventario y el oro de partida.");
                var inventory = panel.EquipmentInventory!;
                var supplied = player.Items.Single(i => !_defenseItemsBeforeSupply.Contains(i.Item.Id));
                var expectedLoadout = _defenseChosenLoadout!.Get(supplied.Item.Slot).Length == 0
                    ? _defenseChosenLoadout.With(supplied.Item.Slot, supplied.Item.Id) : _defenseChosenLoadout;
                Check(inventory.PreviewProfile!.Loadout == expectedLoadout,
                    "Comprar una pieza reemplazó equipo o no equipó una posición vacía.");
                _defenseChosenLoadout = expectedLoadout;
                inventory.PressInspect(EquipmentSlot.Boots);
                _defenseSoldItem = player.Items.First(i => !i.Equipped && i.Item.Slot == EquipmentSlot.Boots).Item.Id;
                _defenseGoldAfterSale = player.Gold + player.Items.Single(i => i.Item.Id == _defenseSoldItem).Item.SaleGold;
                Check(inventory.FindChild("EquipmentSellButton", true, false) == null, "Sigue presente el botón de venta anterior.");
                inventory.PressTrash(_defenseSoldItem);
                Check(inventory.PreviewProfile!.Loadout == _defenseChosenLoadout &&
                    _practice!.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == _localId).Items.Length == 9,
                    "La papelera equipa o vende antes de confirmar.");
                inventory.HandleBack();
                Check(inventory.PickerVisible && !inventory.GetChildren().OfType<ConfirmationDialog>().Single().Visible,
                    "Cancelar la venta cierra el selector.");
                inventory.PressTrash(_defenseSoldItem);
                inventory.GetChildren().OfType<ConfirmationDialog>().Single().EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 9)
            {
                var player = state.Defense!.Defenders.Single(p => p.PlayerId == _localId);
                var inventory = panel.EquipmentInventory!;
                if (_defenseBulkReview == 0)
                {
                    Check(player.Items.Length == 8 && player.Items.All(i => i.Item.Id != _defenseSoldItem) && player.Gold == _defenseGoldAfterSale && !inventory.Saving,
                        "Vender una pieza no actualizó el equipo temporal.");
                    Check(inventory.PickerVisible && !inventory.PickerItems.Contains(_defenseSoldItem) && inventory.PreviewProfile!.Loadout == _defenseChosenLoadout,
                        "La venta no actualiza el selector o modifica la selección de equipo.");
                    var unequipped = player.Items.Where(i => !i.Equipped).ToArray();
                    var favorite = unequipped[0].Item; _defenseBulkFavorite = favorite.Id;
                    inventory.PressInspect(favorite.Slot);
                    ((Button)inventory.FindChild("EquipmentFavorite_" + favorite.Id, true, false)).EmitSignal(Button.SignalName.Pressed);
                    _defenseBulkReview = 1; return false;
                }
                if (_defenseBulkReview == 1)
                {
                    if (inventory.Saving) return false;
                    inventory.PressTrash(_defenseBulkFavorite);
                    Check(!inventory.GetChildren().OfType<ConfirmationDialog>().Single().Visible && player.Favorites.Contains(_defenseBulkFavorite), "La partida no protege el favorito sin equipar.");
                    var unequipped = player.Items.Where(i => !i.Equipped && i.Item.Id != _defenseBulkFavorite).ToArray();
                    ((MenuButton)inventory.FindChild("EquipmentActions", true, false)).GetPopup().EmitSignal(PopupMenu.SignalName.IdPressed, 2L);
                    var selected = unequipped.Take(2).Select(i => i.Item).ToArray();
                    _defenseBulkItems = selected.Select(i => i.Id).ToArray();
                    _defenseBulkGold = player.Gold + selected.Sum(i => i.SaleGold);
                    foreach (var item in selected)
                    {
                        inventory.PressInspect(item.Slot);
                        ((CheckBox)inventory.FindChild("EquipmentSelect_" + item.Id, true, false)).ButtonPressed = true;
                    }
                    ((Button)inventory.FindChild("EquipmentBulkSell", true, false)).EmitSignal(Button.SignalName.Pressed);
                    var confirmation = inventory.GetChildren().OfType<ConfirmationDialog>().Single();
                    Check(confirmation.Visible && confirmation.GetOkButton().Text.Contains("Vender 2"), "La selección entre posiciones pierde una pieza.");
                    confirmation.EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    _defenseBulkReview = 2; return false;
                }
                if (inventory.Saving) return false;
                if (_defenseLiveSale == 0)
                {
                    Check(player.Items.Length == 6 && player.Gold == _defenseBulkGold && player.Items.All(i => !_defenseBulkItems.Contains(i.Item.Id)) &&
                        player.Items.Any(i => i.Item.Id == _defenseBulkFavorite) && inventory.PreviewProfile!.Loadout == _defenseChosenLoadout,
                        "La venta múltiple temporal pierde el favorito, el equipo o una confirmación autoritativa.");
                    _defenseOldBoots = player.Items.Single(i => i.Equipped && i.Item.Slot == EquipmentSlot.Boots).Item;
                    _defenseNewBoots = EquipmentCatalogue.Generate(new(999), tier: ItemTier.Diamond, slot: EquipmentSlot.Boots);
                    typeof(GameWorld).GetMethod("GrantDefenseItem", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_practice, [_practice!.Players[_localId], _defenseNewBoots]);
                    _defenseLiveSale = 1; return false;
                }
                if (_defenseLiveSale == 1)
                {
                    if (!inventory.PreviewProfile!.Items.Any(i => i.Id == _defenseNewBoots!.Id)) return false;
                    inventory.PressInspect(EquipmentSlot.Boots); inventory.PressChoice(_defenseNewBoots!.Id);
                    Check(!((Button)inventory.FindChild("EquipmentTrash_" + _defenseOldBoots!.Id, true, false)).Disabled &&
                        ((Button)inventory.FindChild("EquipmentTrash_" + _defenseNewBoots.Id, true, false)).Disabled,
                        "Cambiar las botas temporales no libera las anteriores o deja vender las nuevas.");
                    _defenseChosenLoadout = inventory.PreviewProfile.Loadout;
                    inventory.PressTrash(_defenseOldBoots.Id);
                    inventory.GetChildren().OfType<ConfirmationDialog>().Single().EmitSignal(ConfirmationDialog.SignalName.Confirmed);
                    _defenseLiveSale = 2; return false;
                }
                Check(player.Items.Length == 6 && player.Gold == _defenseBulkGold + _defenseOldBoots!.SaleGold &&
                    player.Items.All(i => i.Item.Id != _defenseOldBoots.Id) && player.Items.Any(i => i.Item.Id == _defenseNewBoots!.Id && i.Equipped) &&
                    inventory.PickerVisible && inventory.PreviewProfile!.Loadout == _defenseChosenLoadout,
                    "La venta de las botas anteriores no confirma el nuevo equipo y el oro sin salir.");
                GD.Print("DEFENSE_LIVE_EQUIPMENT_SALE_OK: cambiar botas y vender las anteriores sin cerrar, con confirmación autoritativa y una sola recompensa.");
                Check(Protocol.Serialize(Accounts.Profile) == _defenseAccountBefore &&
                    (System.IO.File.Exists(AccountCache) ? System.IO.File.ReadAllText(AccountCache) : "") == _defenseCacheBefore,
                    "El inventario temporal modificó la cuenta o su caché permanente.");
                GD.Print("DEFENSE_BULK_SALE_OK: favoritos temporales, selección entre posiciones, dos ventas confirmadas, oro correcto y cuenta intacta.");
                panel.HandleBack(); panel.HandleBack(); panel.ShowSection(3); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 10)
            {
                var totals = (GridContainer)panel.FindChild("DefenseEquipmentTotals", true, false);
                Check(((ElementTextLabel)totals.GetChild(totals.Columns - 1)).Text.StartsWith("Atributo") &&
                    ((ElementTextLabel)panel.FindChild("DefenseTotals", true, false).GetChild(1)).Text == "Atributo",
                    "Los atributos de Supervivencia no están a la derecha de sus valores.");
                string text = string.Join('\n', totals.GetChildren().OfType<ElementTextLabel>().Select(l => l.Text));
                Check(new[] { "Botas ·", "Gorro ·", "Pecho ·", "Arma ·", "Aplicado", "procedencia" }.All(text.Contains),
                    "Las estadísticas de Defensa no desglosan las cuatro piezas y su suma.");
                CaptureDefense("05-bonificaciones"); panel.ShowSection(4); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 11)
            {
                var viewport = GetViewport().GetVisibleRect();
                Check(!((Control)panel.FindChild("DefenseMenu", true, false)).IsVisibleInTree() &&
                    ((Button)panel.FindChild("DefenseShopBack", true, false)) is { } back && back.IsVisibleInTree() && viewport.Encloses(back.GetGlobalRect()),
                    "La guía no separa el menú o deja Atrás fuera de pantalla.");
                Check(((Control)panel.FindChild("DefenseDropRates", true, false)).IsVisibleInTree(), "No se muestra la tabla de botín.");
                var slotRates = ((GridContainer)panel.FindChild("DefenseSlotRates", true, false)).GetChildren().OfType<ElementTextLabel>().Skip(3).ToArray();
                Check(slotRates.Length == 18 && slotRates.Where((_, i) => i % 3 == 2).All(l => l.Text == "1 %") &&
                    Math.Abs(slotRates.Where((_, i) => i % 3 == 1).Sum(l => double.Parse(l.Text.TrimEnd('%').Trim())) - 100) < .01,
                    "La guía no reparte la probabilidad entre las seis posiciones del equipo.");
                CaptureDefense("06-guia-botin"); panel.ShowGuide(true); _defenseSmokePhase++; return false;
            }
            if (_defenseSmokePhase == 12)
            {
                var cards = (VBoxContainer)panel.FindChild("DefenseEnemyCards", true, false);
                Check(cards.GetChildCount() == state.Defense!.Bestiary.Length && cards.GetChildCount() > 0,
                    "Las fichas no coinciden con los enemigos descubiertos.");
                foreach (var enemy in state.Defense.Bestiary)
                {
                    var table = (GridContainer)panel.FindChild("DefenseEnemyStats" + enemy.Kind, true, false);
                    Check(table.GetChildren().OfType<ElementTextLabel>().Any(l => l.Text == $"{enemy.MaxHealth:0.#}"), "La ficha no muestra la última vida conocida.");
                }
                var firstTable = (GridContainer)panel.FindChild("DefenseEnemyStats" + state.Defense.Bestiary[0].Kind, true, false);
                var scroll = (Control)panel.FindChild("DefenseShopScroll", true, false);
                Check(scroll.GetGlobalRect().Encloses(((Control)firstTable.GetChild(1)).GetGlobalRect()) &&
                    scroll.GetGlobalRect().Encloses(((Control)firstTable.GetChild(3)).GetGlobalRect()),
                    "La guía obliga a desplazarse antes de ver vida y ataque del primer enemigo.");
                Check(_practice!.Tick == _defensePauseTick, "La consulta de la guía rompió la pausa.");
                CaptureDefense("07-guia-enemigos"); panel.CloseShop();
                Check(!panel.ShopOpen && !_practice.DefensePaused && (!Ui.IsMobile || _touch?.Visible == true), "No se recuperaron combate y controles.");
                Check(_engineLog.ErrorCount == 0, "Godot registró errores en defensa.");
                StartDefenseLootReview(state); return true;
            }
        }
        catch (Exception error)
        { CaptureDefense("00-error"); GD.PrintErr("DEFENSE_SMOKE_FAILED: " + error); GetTree().Quit(1); return true; }
        return false;
    }

    private void VerifyBotEconomyControls(DefensePanel panel, Action<bool, string> check)
    {
        var world = _practice!;
        var bot = world.Players.Values.Single(p => p.Bot);
        DefensePlayerSnapshot Player(int id) => world.Snapshot().Defense!.Defenders.Single(p => p.PlayerId == id);
        void Sync() => panel.Update(world.Snapshot(), _localId, false, false);
        void Press(string name)
        {
            if (panel.FindChild(name, true, false) is not Button button)
                throw new InvalidOperationException($"Falta el botón {name}: bot vivo={bot.Alive}, vida={bot.Health}, tienda abierta={panel.ShopOpen}.");
            check(button.IsVisibleInTree() && !button.Disabled, $"El botón {name} no está disponible en su pantalla.");
            button.EmitSignal(Button.SignalName.Pressed);
        }
        check(bot.Alive && Player(bot.Id).BotInventoryAvailable && panel.ShopOpen,
            "El escenario de economía requiere un bot aliado vivo y la tienda abierta.");
        int humanGold = Player(_localId).Gold, botGold = Player(bot.Id).Gold;
        var random = new Random(678);
        var grant = typeof(GameWorld).GetMethod("GrantDefenseItem", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (int i = 0; i < 2; i++)
        {
            var item = EquipmentCatalogue.Generate(random, tier: ItemTier.Mythic, slot: EquipmentSlot.Weapon) with { SaleGold = 1000 };
            grant.Invoke(world, [bot, item]);
        }
        var items = Player(bot.Id).Items;
        var worn = items.Single(i => i.Equipped).Item;
        var spare = items.Single(i => !i.Equipped).Item;
        Sync();
        panel.HandleBack(); // Volver desde Poderes al menú antes de pulsar la pestaña.
        Press("DefenseTab7"); Press("DefenseBotInventory" + bot.Id);
        var inventory = panel.EquipmentInventory ?? throw new InvalidOperationException("No se abrió el inventario del bot.");
        check(inventory.DefenseInventoryPlayerId == bot.Id, "Se abrió el inventario de otro jugador.");
        inventory.PressInspect(EquipmentSlot.Weapon);
        check(((Button)inventory.FindChild("EquipmentTrash_" + worn.Id, true, false)).Disabled, "La tienda deja vender una pieza equipada del bot.");
        inventory.PressTrash(spare.Id);
        var confirmation = inventory.GetChildren().OfType<ConfirmationDialog>().Single();
        check(confirmation.Visible, "La venta del bot no muestra confirmación.");
        confirmation.EmitSignal(ConfirmationDialog.SignalName.Confirmed); Sync();
        check(inventory.PreviewProfile?.Gold == botGold + spare.SaleGold && Player(bot.Id).Items.Length == 1, "El oro de venta no aparece en el bot.");
        inventory.PressUpgrade(worn.Id); Sync();
        check(Player(bot.Id).Items.Single().Upgrades == 1, "El botón no mejoró la pieza del bot.");
        inventory.Close();
        Press("DefenseBotPowers" + bot.Id); Press("DefenseAura0");
        Sync(); panel.ShowPowers(true); Press("DefensePassive0");
        var updated = Player(bot.Id);
        int spent = DefenseRules.SurvivalUpgradeCost(worn.Tier, 0) + DefenseRules.AuraCost(0) + DefenseRules.PassiveCost(0);
        check(updated.Auras[0] == 1 && updated.Passives[0] == 1 && updated.Gold == botGold + spare.SaleGold - spent &&
            Player(_localId).Gold == humanGold, "Los poderes no se aplicaron al bot con su oro.");
        panel.HandleBack();
        string inventoryButton = "DefenseBotInventory" + bot.Id;
        check(panel.FindChild(inventoryButton, true, false) is Button backToBot && backToBot.IsVisibleInTree(),
            "Atrás no vuelve a los bots aliados.");
        Press(inventoryButton);
        check(panel.EquipmentInventory?.DefenseInventoryPlayerId == bot.Id, "No se abrió el inventario del bot vivo.");
        float health = bot.Health;
        bot.Invulnerable = 0;
        bot.Health = 0;
        Sync();
        check(panel.EquipmentInventory == null && panel.FindChild(inventoryButton, true, false) == null,
            "El bot caído sigue en la lista o conserva el inventario abierto.");
        bot.Health = health;
        Sync();
        check(panel.FindChild(inventoryButton, true, false) is Button revived && revived.IsVisibleInTree(),
            "El bot no volvió a la lista al revivir.");
        GD.Print("DEFENSE_BOT_ECONOMY_OK");
    }

    private void CaptureDefense(string name)
    {
        if (_defenseCaptureDirectory == null || DisplayServer.GetName() == "headless") return;
        System.IO.Directory.CreateDirectory(_defenseCaptureDirectory);
        var path = System.IO.Path.Combine(_defenseCaptureDirectory, name + ".png");
        var screenshot = GetViewport().GetTexture().GetImage();
        if (screenshot.SavePng(path) != Error.Ok) throw new System.IO.IOException("No se pudo guardar " + path);
        GD.Print("DEFENSE_CAPTURE_OK: " + name);
    }
}

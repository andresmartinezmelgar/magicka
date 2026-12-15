using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class DefensePanel
{
    private VBoxContainer _lootGuide = null!, _enemyGuide = null!, _enemyCards = null!;
    private ElementTextLabel _guideStatus = null!;
    private Button _lootGuideTab = null!, _enemyGuideTab = null!;
    private string _bestiaryStamp = "";

    private void BuildGuide(VBoxContainer section)
    {
        var navigation = new HBoxContainer(); section.AddChild(navigation);
        _lootGuideTab = Ui.Button("Botín", () => ShowGuide(false));
        _enemyGuideTab = Ui.Button("Enemigos descubiertos", () => ShowGuide(true));
        foreach (var tab in new[] { _lootGuideTab, _enemyGuideTab })
        { tab.SizeFlagsHorizontal = SizeFlags.ExpandFill; tab.CustomMinimumSize = new(0, 48); tab.AddThemeFontSizeOverride("font_size", 16); navigation.AddChild(tab); }
        _lootGuide = new VBoxContainer { Name = "DefenseLootGuide" }; section.AddChild(_lootGuide);
        _lootGuide.AddThemeConstantOverride("separation", 12);
        Wrapped(_lootGuide, HelpCatalogue.SurvivalMapTips, 15, Ui.Muted);
        var drops = Ui.Table(2, "DefenseDropRates"); _lootGuide.AddChild(drops);
        Row(drops, "Monedas · oro compartido con todos", Percent(DefenseRules.GoldDropChance));
        Row(drops, "Pieza de equipo · por defensor", Percent(DefenseRules.EquipmentDropChance));
        Row(drops, "Reliquia pasiva · por defensor", Percent(DefenseRules.RelicDropChance));
        Wrapped(_lootGuide, "Cada categoría se sortea por separado: puedes recibir varias recogidas o ninguna. Equipo y reliquias se sortean por defensor; solo ves los tuyos.", 15, Ui.Muted);
        Wrapped(_lootGuide, "Monedas normales: 8 + 2 × dificultad, hasta 208 oro por defensor. Los especiales garantizan monedas con triple oro (hasta 624), dan doble EXP y triplican la probabilidad de equipo y reliquias. La calidad del equipo mantiene sus porcentajes. El botín dura 75 s de combate; al alcanzar 96 recogidas se retira la más antigua.", 15, Ui.Muted);
        Wrapped(_lootGuide, "Dos anillos: oro y magia, con efectos en todas las calidades. El mágico aporta capacidad de escudo y habilidad elemental, sin afijos. Repone el escudo y activa la habilidad cada 16–8 s; desde nivel 6 duplica el elemento. Su ficha muestra los efectos y cifras. Las mejoras usan oro de partida y se conservan al guardar.", 15, Ui.Muted);
        Wrapped(_lootGuide, $"Diamante y Mítico tienen {ItemAffixes.CombatEffectCount} posibles afijos de combate; la ficha explica sus cifras y condiciones. Los repetidos aplican solo el más fuerte. El anillo mágico no recibe afijos. Última barrera conserva su recarga al guardar, cambiar equipo o reconectar. Con seis piezas míticas, incluidos los anillos, los ojos mezclan los colores del equipo.", 15, Ui.Muted);
        Wrapped(_lootGuide, "El anillo de oro equipado da 1 extra cada 11 monedas en nivel 0, cada 6 en nivel 5 y cada moneda en nivel 10. Puede añadir +10 % en Diamante o +20 % en Mítico. Cada defensor aplica ambos bonos sobre su oro base; los restos se guardan. Excluye ventas y conversión por inventario lleno. Los afijos antiguos de oro de otras ranuras están inactivos.", 15, Ui.Muted);
        Wrapped(_lootGuide, "RANURAS DEL EQUIPO", 18, Ui.Gold);
        var slots = Ui.Table(3, "DefenseSlotRates"); _lootGuide.AddChild(slots);
        Row(slots, "Pieza", "Dentro del equipo", "Por baja", true);
        var positions = Enum.GetValues<EquipmentSlot>();
        foreach (var slot in positions)
            Row(slots, EquipmentCatalogue.SlotName(slot), Percent(100.0 / positions.Length),
                Percent((double)DefenseRules.EquipmentDropChance / positions.Length));
        Wrapped(_lootGuide, "CALIDAD · mismos porcentajes que PvP", 18, Ui.Gold);
        var tiers = Ui.Table(3, "DefenseTierRates"); _lootGuide.AddChild(tiers);
        Row(tiers, "Calidad", "Dentro del equipo", "Por baja", true);
        foreach (var tier in Enum.GetValues<ItemTier>())
            Row(tiers, EquipmentCatalogue.TierName(tier), Percent(EquipmentCatalogue.TierChance(tier)),
                Percent(DefenseRules.EquipmentDropChance * EquipmentCatalogue.TierChance(tier) / 100.0));
        Wrapped(_lootGuide, "El anillo mágico puede ser básico o de cualquiera de los ocho elementos, con el mismo peso, en todas las calidades. En las demás piezas, Plata, Oro y Platino son mixtos; Diamante y Mítico eligen entre las ocho familias elementales con el mismo peso.", 15, Ui.Muted);
        Wrapped(_lootGuide, string.Join(" · ", EquipmentCatalogue.FocusedFamilies.Select(EquipmentCatalogue.FamilyName)), 15);
        Wrapped(_lootGuide, "RELIQUIAS · mejoras acumulables hasta reiniciar", 18, Ui.Gold);
        Wrapped(_lootGuide, $"Cada una: {Percent(100.0 / RelicBuffs.Count)} dentro de las reliquias; {Percent((double)DefenseRules.RelicDropChance / RelicBuffs.Count)} por baja y defensor (redondeado).", 15, Ui.Muted);
        foreach (var buff in Enum.GetValues<BuffKind>())
        {
            var card = Card(_lootGuide);
            Wrapped(card, RelicBuffs.Name(buff), 16, Ui.Gold);
            Wrapped(card, buff == BuffKind.Vitality ? "+100 de vida máxima y actual por acumulación. En Defensa se conserva al morir, hasta reiniciar la partida."
                : RelicBuffs.Description(buff), 15);
        }
        Wrapped(_lootGuide, "Las bajas normales dan 10 EXP y los colosos 60 EXP a cada defensor, aunque no dejen botín. Las auras y las habilidades automáticas se compran en Poderes. Los premios permanentes dependen del tiempo activo y se consultan en Estadísticas.", 15, Ui.Muted);
        _enemyGuide = new VBoxContainer { Name = "DefenseEnemyGuide" }; section.AddChild(_enemyGuide);
        _enemyGuide.AddThemeConstantOverride("separation", 12);
        _enemyCards = new VBoxContainer { Name = "DefenseEnemyCards" }; _enemyCards.AddThemeConstantOverride("separation", 12); _enemyGuide.AddChild(_enemyCards);
        Wrapped(_enemyGuide, "ESPECIALES · Desde dificultad 10", 18, Ui.Gold);
        Wrapped(_enemyGuide, "Cualquier especie, incluido el coloso, puede aparecer como especial: +75 % de vida, +20 % de ataque y una sola habilidad. Aura eléctrica y cuerpo oscuro. Aparecen por azar (8 % por aparición elegible), con 30–50 s entre especiales y al menos 15 s tras una baja. Máximo simultáneo: 1 en dificultad 10, 2 en 15, 3 en 20, 4 en 25 y uno más cada cinco niveles.", 15, Ui.Muted);
        Wrapped(_enemyGuide, "Escudo frontal · Reduce un 75 % los impactos de su cono frontal durante 3 s de cada 9. Ataca por detrás o de lado; congelarlo o aturdirlo interrumpe el escudo. Las auras y quemaduras atraviesan esta defensa.", 15);
        Wrapped(_enemyGuide, "Detonación final · El círculo naranja anticipa su alcance; solo causa daño tras morir. Al morir se ilumina y explota 1,4 s después, en 4,5 m (6,1 m el coloso). Sal del círculo o interpón una pared. No daña a otros monstruos.", 15);
        _guideStatus = Wrapped(_enemyGuide, "", 15, Ui.Muted); _guideStatus.Name = "DefenseGuideStatus";
        Wrapped(_enemyGuide, "Cada tipo se descubre al aparecer. Su ficha conserva el último ejemplar, aunque muera. Los magos muestran su primer hechizo; consulta todas las variantes en Mi perfil → Bestiario. Daño base sin defensas, estados ni mejoras de capitán.", 15, Ui.Muted);
        ShowGuide(false);
    }

    private static string Percent(double value) => value.ToString("0.###") + " %";
    private static void Row(GridContainer table, string a, string b, bool header = false)
    { Ui.TableCell(table, a, header: header, size: 15); Ui.TableCell(table, b, header: header, number: !header, size: 15); }
    private static void Row(GridContainer table, string a, string b, string c, bool header = false)
    { Row(table, a, b, header); Ui.TableCell(table, c, header: header, number: !header, size: 15); }

    internal void ShowGuide(bool enemies)
    {
        _lootGuide.Visible = !enemies; _enemyGuide.Visible = enemies;
        _guideStatus.Visible = enemies;
        _lootGuideTab.AddThemeColorOverride("font_color", enemies ? Ui.Text : Ui.Gold);
        _enemyGuideTab.AddThemeColorOverride("font_color", enemies ? Ui.Gold : Ui.Text);
        if (_scroll != null) _scroll.ScrollVertical = 0;
        UpdateGuide();
    }

    private void UpdateGuide()
    {
        if (_state is not { } state) return;
        _guideStatus.Text = $"Dificultad {state.Difficulty} · {state.Minions.Length}/{state.MinionLimit} enemigos · {state.TotalKills} bajas · {state.Defenders.Length} defensores\n" +
            $"Especiales: {state.Minions.Count(m => m.SpecialAbility != DefenseSpecialAbility.None)}/{DefenseRules.SpecialLimit(state.Difficulty)} · " +
            $"Tope por rendimiento: {state.PerformanceLimit}. En local se ajusta a los FPS; online lo decide la simulación del servidor.";
        string stamp = string.Join('|', state.Bestiary.Select(e => e.ToString()));
        // La primera ficha vacía también se construye, sin revelar nombres aún no descubiertos.
        if (stamp == _bestiaryStamp && _enemyCards.GetChildCount() > 0) return;
        _bestiaryStamp = stamp;
        foreach (var child in _enemyCards.GetChildren()) { _enemyCards.RemoveChild(child); child.QueueFree(); }
        if (state.Bestiary.Length == 0)
            Wrapped(_enemyCards, "Todavía no has descubierto enemigos. Sus fichas aparecerán aquí al comenzar el combate.", 16);
        foreach (var enemy in state.Bestiary)
        {
            var card = Card(_enemyCards); card.Name = "DefenseEnemyCard" + enemy.Kind;
            Wrapped(card, DefenseRules.MinionName(enemy.Kind) + $" · dificultad {enemy.Difficulty}", 16, Ui.Gold);
            var summary = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            summary.AddThemeConstantOverride("separation", 8); card.AddChild(summary);
            var portrait = BestiaryPortrait.AddTo(summary, enemy.Kind, GetViewport().GetVisibleRect().Size.Y < 500 ? 44 : 64);
            portrait.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var table = Ui.Table(2, "DefenseEnemyStats" + enemy.Kind);
            table.SizeFlagsHorizontal = SizeFlags.ExpandFill; summary.AddChild(table);
            Row(table, "Vida máxima", $"{enemy.MaxHealth:0.#}");
            string attackName = enemy.Kind switch
            {
                MinionKind.Mage => "Primer haz · daño/s",
                MinionKind.Cryomancer => "Cono de frío · daño/s",
                MinionKind.Warlock => "Roca arcana · daño por impacto",
                MinionKind.Oracle => "Bombardeo · daño por cristal",
                _ => "Ataque base · daño por impacto"
            };
            Row(table, attackName, enemy.AttackMaximum != enemy.Attack
                ? $"{enemy.Attack:0.#}–{enemy.AttackMaximum:0.#}" : $"{enemy.Attack:0.#}");
            Row(table, "Pausa entre ataques", $"{enemy.AttackInterval:0.###} s");
            Row(table, "Velocidad al caminar", $"{enemy.Speed:0.##} m/s");
            Row(table, "Alcance contra defensores", $"{enemy.Range:0.#} m");
            Row(table, "Aparecidos / derrotados", $"{enemy.Spawned} / {enemy.Killed}");
            string description = enemy.Kind switch
            {
                MinionKind.Tank => "Mucha vida y movimiento lento; golpea cuerpo a cuerpo.",
                MinionKind.Captain => "Potencia un 35 % el daño de otros enemigos a menos de 8 m. No se potencia a sí mismo. Desde dificultad 5.",
                MinionKind.Archer => "Dispara proyectiles de tierra que pueden interceptarse con barreras.",
                MinionKind.Mage => $"Alterna haces y relámpagos de {DefenseRules.EnemyChannelDuration:0.##} s con conos de {DefenseRules.EnemySprayDuration:0.##} s. El rayo gana potencia al cargar y puede provocar quemaduras adicionales.",
                MinionKind.Boss => $"El Coloso avisa antes de pisotear. Al {DefenseRules.ColossusFissureHealth * 100:0} % de vida alterna pisotones y fisuras bajo los defensores cercanos. Sal de los círculos, interpón una barrera o congélalo para cortar el ataque. Derrotarlo da al equipo +{(DefenseRules.ColossusMomentumPower - 1) * 100:0} % de daño durante {DefenseRules.ColossusMomentumDuration:0} s.",
                MinionKind.Runner => "Corre un 45 % más que un minion básico, pero tiene menos vida y daño. Aparece desde dificultad 2.",
                MinionKind.Brute => "Mucha vida. Se detiene y avisa 0,9 s antes de golpear en un radio de 2,8 m. Puedes esquivarlo o interrumpirlo con congelación. Desde dificultad 4.",
                MinionKind.Bomber => "Se detiene y avisa 1,1 s antes de explotar en 3,2 m. Muere al explotar; matarlo o congelarlo interrumpe el aviso. Desde dificultad 4.",
                MinionKind.Shaman => $"Cada {DefenseRules.ShamanHealInterval:0} s cura a otro enemigo herido a {DefenseRules.ShamanHealRadius:0} m, sin atravesar muros. Curación base: {DefenseRules.ShamanHealAmount * enemy.Attack / DefenseRules.MinionMeleeAttack(MinionKind.Shaman):0.#}. Desde dificultad 3.",
                MinionKind.Cryomancer => BestiaryCatalogue.Description(enemy.Kind),
                MinionKind.Warlock => BestiaryCatalogue.Description(enemy.Kind),
                MinionKind.Sentinel => BestiaryCatalogue.Description(enemy.Kind),
                MinionKind.Prism => BestiaryCatalogue.Description(enemy.Kind),
                MinionKind.Oracle => BestiaryCatalogue.Description(enemy.Kind),
                _ => "Persigue a los jugadores por todo el mapa y ataca cuerpo a cuerpo."
            };
            Wrapped(card, description + (enemy.Kind != MinionKind.Boss ? " Puede obtener un impulso temporal de velocidad del 60 %." : ""), 15, Ui.Muted);
        }
    }
}

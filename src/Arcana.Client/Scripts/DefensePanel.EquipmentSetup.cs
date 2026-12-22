using Arcana.Core;
using Godot;

namespace Arcana.Client;

public partial class DefensePanel
{
    private const int NoAffixPriority = 1000;
    private OptionButton _setupElement = null!;
    private readonly List<OptionButton> _setupPriorities = [];
    private readonly List<ElementTextLabel> _setupPriorityDescriptions = [];
    private Button _setupApply = null!, _setupDisable = null!;
    private ElementTextLabel _setupStatus = null!, _setupAffixHint = null!;
    private SurvivalEquipmentSetup? _setupDisplayed, _setupSubmitted;
    private bool _setupEditing, _setupSaveFailed;
    private string _setupError = "";
    private ulong _setupSubmittedAt;

    private void EditEquipmentSetup()
    { _setupEditing = true; _setupError = ""; RefreshSetupAffixHighlights(); }

    private void BuildEquipmentSetup(Control section)
    {
        Wrapped(section, "CONFIGURACIÓN PREDETERMINADA EN SUPERVIVENCIA", 19, Ui.Gold);
        Wrapped(section, "Elige el elemento que quieres potenciar. Se comparan las seis ranuras y los bonos de conjunto: Vida prioriza curación; Escudo, absorción; los demás, potencia y daño del elemento.", 16);
        Wrapped(section, "Primero intenta reunir los afijos Míticos indicados, por orden de prioridad y sin valorar dos veces el mismo efecto. Después maximiza el elemento. Si aún no tienes esos afijos, equipa la mejor combinación disponible.", 16);
        Wrapped(section, "Puedes cambiar piezas manualmente en el inventario: esas ranuras conservan tu elección y el resto sigue en automático. Aplicar y activar vuelve a elegir todas las ranuras.", 16);
        Wrapped(section, "Al activar, equipa la mejor combinación y vende los descartes por oro temporal, también al mejorar una pieza automáticamente. Conserva Míticos, favoritos y las piezas que elijas, sustituyas o quites a mano. Puedes vender a mano las piezas protegidas cuando estén desequipadas y no sean favoritas. Esta configuración sustituye los límites por calidad mientras está activa y se recuerda entre partidas y guardados.", 16, Ui.Gold);
        Wrapped(section, "Elemento principal", 17);
        _setupElement = new ScrollOptionButton { Name = "SurvivalSetupElement", CustomMinimumSize = new(0, 48), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var element in Enum.GetValues<Element>()) _setupElement.AddItem(Ui.ElementName(element), (int)element);
        section.AddChild(_setupElement); _setupElement.ItemSelected += _ => EditEquipmentSetup();
        Wrapped(section, "Afijos Míticos prioritarios · 1 es la prioridad más alta", 17);
        _setupAffixHint = Wrapped(section, "", 15, Ui.Muted);
        _setupAffixHint.Name = "SurvivalSetupAffixHint";
        var affixGroups = Enum.GetValues<ItemAffixKind>().GroupBy(SetupAffixElement)
            .OrderBy(group => group.Key.HasValue ? (int)group.Key.Value : int.MaxValue).ToArray();
        for (int i = 0; i < SurvivalEquipmentSetup.MaximumPriorities; i++)
        {
            Wrapped(section, $"Prioridad {i + 1}", 15);
            var choice = new ScrollOptionButton { Name = "SurvivalSetupPriority" + i, CustomMinimumSize = new(0, 48), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            choice.AddThemeConstantOverride("icon_max_width", 24);
            choice.AddItem("Sin prioridad", NoAffixPriority);
            choice.GetPopup().AddThemeColorOverride("font_separator_color", Ui.Gold);
            foreach (var group in affixGroups)
            {
                choice.AddSeparator(group.Key is { } element ? Ui.ElementName(element) : "Oro");
                // Los IDs de encabezado no pueden coincidir con afijos guardados.
                choice.SetItemId(choice.ItemCount - 1, NoAffixPriority + choice.ItemCount);
                foreach (var kind in group.OrderBy(ItemAffixes.Name, StringComparer.CurrentCultureIgnoreCase))
                {
                    choice.AddItem(ItemAffixes.Name(kind), (int)kind);
                    choice.SetItemTooltip(choice.ItemCount - 1, SetupAffixDescription(kind));
                }
            }
            choice.ItemSelected += _ => EditEquipmentSetup(); section.AddChild(choice); _setupPriorities.Add(choice);
            var description = Wrapped(section, "", 15, Ui.Muted);
            description.Name = "SurvivalSetupPriorityDescription" + i;
            description.Visible = false; _setupPriorityDescriptions.Add(description);
        }
        _setupStatus = Wrapped(section, "", 16, Ui.Gold); _setupStatus.Name = "SurvivalSetupStatus";
        _setupApply = Ui.Button("Aplicar y activar · vende las piezas descartadas", () => SubmitEquipmentSetup(true));
        _setupApply.Name = "SurvivalSetupApply"; _setupApply.AutowrapMode = TextServer.AutowrapMode.WordSmart; section.AddChild(_setupApply);
        _setupDisable = Ui.Button("Desactivar selección y venta automáticas", () => SubmitEquipmentSetup(false));
        _setupDisable.Name = "SurvivalSetupDisable"; _setupDisable.AutowrapMode = TextServer.AutowrapMode.WordSmart; section.AddChild(_setupDisable);
        RefreshSetupAffixHighlights();
    }
    private static Element? SetupAffixElement(ItemAffixKind kind) => kind switch
    {
        ItemAffixKind.WaterShieldPool or ItemAffixKind.WaterSlow => Element.Water,
        ItemAffixKind.MendingWard => Element.Life,
        ItemAffixKind.ShieldBattery or ItemAffixKind.ShieldReprisal or ItemAffixKind.ShieldLeech or ItemAffixKind.ShieldReflection => Element.Shield,
        ItemAffixKind.LightningChain or ItemAffixKind.LightningStun => Element.Lightning,
        ItemAffixKind.BeamPierce or ItemAffixKind.ArcaneExecution or ItemAffixKind.ArcaneMark or ItemAffixKind.ArcaneEcho => Element.Arcane,
        ItemAffixKind.Icebreaker or ItemAffixKind.RockFragmentation or ItemAffixKind.AutomaticRock => Element.Earth,
        ItemAffixKind.DoubleBurn or ItemAffixKind.SteamImpact => Element.Fire,
        ItemAffixKind.CoinDividend or ItemAffixKind.GoldBonus => null,
        _ => throw new ArgumentException("Afijo desconocido.")
    };
    private static string SetupAffixDescription(ItemAffixKind kind)
    {
        int value = kind switch { ItemAffixKind.GoldBonus => 20, ItemAffixKind.BeamPierce => 3,
            ItemAffixKind.DoubleBurn or ItemAffixKind.WaterShieldPool or ItemAffixKind.CoinDividend => 1, _ => 2 };
        return ItemAffixes.Describe(new(kind, value));
    }
    private static string SetupAffixRelevance(ItemAffixKind kind, Element element) => (kind, element) switch
    {
        (ItemAffixKind.BeamPierce or ItemAffixKind.ArcaneExecution or ItemAffixKind.ArcaneMark or ItemAffixKind.ArcaneEcho, Element.Arcane)
            => "Potencia tus hechizos de Arcano.",
        (ItemAffixKind.LightningChain, Element.Lightning) => "Añade hasta dos saltos por descarga de Rayo: hasta cinco objetivos en total con el valor máximo.",
        (ItemAffixKind.LightningStun, Element.Lightning) => "Aturde brevemente tras un segundo de impactos continuos de Rayo.",
        (ItemAffixKind.WaterSlow, Element.Water) => "Mojar al enemigo reduce temporalmente su velocidad sin congelarlo.",
        (ItemAffixKind.DoubleBurn or ItemAffixKind.SteamImpact, Element.Fire) => "Potencia el daño de Fuego; consulta sus condiciones.",
        (ItemAffixKind.WaterShieldPool, Element.Water or Element.Shield) => "Mejora la combinación de Agua y Escudo.",
        (ItemAffixKind.MendingWard, Element.Life or Element.Shield) => "Tus curaciones directas reparan un escudo ya activo.",
        (ItemAffixKind.ShieldBattery or ItemAffixKind.ShieldReprisal or ItemAffixKind.ShieldLeech or ItemAffixKind.ShieldReflection, Element.Shield)
            => "Añade un efecto al escudo personal.",
        (ItemAffixKind.Icebreaker, Element.Earth) => "Potencia el impacto de Tierra contra enemigos congelados.",
        (ItemAffixKind.RockFragmentation, Element.Earth) => "Añade fragmentos a tus rocas.",
        (ItemAffixKind.AutomaticRock, Element.Earth) => "Lanza una roca cargada por cada dos bajas en Mítico, sin requerir Fragmentación de roca.",
        (ItemAffixKind.RockFragmentation, Element.Water or Element.Cold or Element.Fire)
            => "Requiere una mezcla con Tierra: los fragmentos conservan este elemento y dejan su área al impactar.",
        (ItemAffixKind.RockFragmentation, Element.Arcane or Element.Life)
            => "Requiere una mezcla con Tierra: los fragmentos conservan el impacto de este elemento.",
        _ => ""
    };
    private void RefreshSetupAffixHighlights()
    {
        var element = (Element)_setupElement.GetSelectedId();
        var color = Ui.ElementColor(element);
        _setupElement.AddThemeColorOverride("font_color", color);
        _setupAffixHint.Text = $"Cada mejora tiene un icono propio. «Afín» y el color de {Ui.ElementName(element)} señalan las que lo potencian. Las prioridades buscan piezas Míticas. Cada efecto solo puede elegirse una vez; su descripción indica si necesita una mezcla.";
        for (int priority = 0; priority < _setupPriorities.Count; priority++)
        {
            var choice = _setupPriorities[priority];
            for (int index = 1; index < choice.ItemCount; index++)
            {
                if (choice.IsItemSeparator(index)) continue;
                var kind = (ItemAffixKind)choice.GetItemId(index);
                int usedBy = _setupPriorities.FindIndex(other => other != choice && other.GetSelectedId() == (int)kind);
                choice.SetItemDisabled(index, usedBy >= 0);
                string reason = SetupAffixRelevance(kind, element);
                choice.SetItemIcon(index, EquipmentIcons.Affix(kind));
                choice.SetItemText(index, (reason.Length > 0 ? "Afín · " : "") + "Mítico · " + ItemAffixes.Name(kind));
                choice.GetPopup().SetItemIconModulate(index, reason.Length > 0 ? color : Ui.Muted);
                choice.GetPopup().SetItemIconMaxWidth(index, 24);
                choice.SetItemTooltip(index, (usedBy >= 0 ? $"Ya elegida en la prioridad {usedBy + 1}.\n\n" : "") +
                    (reason.Length > 0 ? reason + "\n\n" : "") + SetupAffixDescription(kind));
            }
            int selected = choice.GetSelectedId();
            var description = _setupPriorityDescriptions[priority];
            description.Visible = selected != NoAffixPriority;
            description.Text = selected == NoAffixPriority ? "" : SetupAffixDescription((ItemAffixKind)selected);
            if ((ItemAffixKind)selected is ItemAffixKind.BeamPierce or ItemAffixKind.LightningChain)
                description.Text = "Valor máximo en Mítico · " + description.Text;
            var tint = selected != NoAffixPriority && SetupAffixRelevance((ItemAffixKind)selected, element).Length > 0 ? color : Ui.Text;
            foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
                choice.AddThemeColorOverride(state, tint);
        }
    }
    private void UpdateEquipmentSetup()
    {
        if (_player == null) return;
        var setup = _player.EquipmentSetup;
        bool changed = _setupDisplayed?.SameAs(setup) != true;
        bool confirmed = _setupSubmitted?.SameAs(setup) == true;
        if (!confirmed && _setupSubmitted != null && Time.GetTicksMsec() - _setupSubmittedAt > 6000)
        { _setupSubmitted = null; _setupEditing = true; _setupError = "El servidor no ha confirmado el cambio. Puedes volver a aplicarlo."; }
        if (changed && (!_setupEditing || confirmed))
        {
            _setupElement.Select(_setupElement.GetItemIndex((int)setup.Element));
            for (int i = 0; i < _setupPriorities.Count; i++)
                _setupPriorities[i].Select(_setupPriorities[i].GetItemIndex(i < setup.Priorities.Length ? (int)setup.Priorities[i] : NoAffixPriority));
            _setupEditing = false;
            RefreshSetupAffixHighlights();
        }
        _setupDisplayed = setup.Copy();
        if (confirmed) { _setupSubmitted = null; _setupError = ""; }
        if (_setupSubmitted == null)
            _setupStatus.Text = _setupError.Length > 0 ? _setupError : setup.Enabled ? "ACTIVA · " + Ui.ElementName(setup.Element) + $" · {_player.AutoSold} ventas automáticas. Se protegen Míticos, favoritos y piezas de cambios manuales."
                : "DESACTIVADA · Puedes elegir y conservar equipo manualmente.";
        if (_setupSubmitted == null && _setupSaveFailed) _setupStatus.Text += "\nNo se pudo guardar la preferencia en el dispositivo; se conserva en esta partida.";
        if (_setupSubmitted == null && setup.Enabled && _player.ManualEquipmentSlots.Length > 0)
            _setupStatus.Text += "\nElección manual: " + string.Join(", ", _player.ManualEquipmentSlots.Select(EquipmentCatalogue.SlotName)) + ". Aplicar y activar restablece la selección automática.";
        _setupElement.AddThemeColorOverride("font_color", Ui.ElementColor((Element)_setupElement.GetSelectedId()));
        _setupElement.Disabled = _ended || _setupSubmitted != null;
        foreach (var priority in _setupPriorities) priority.Disabled = _ended || _setupSubmitted != null;
        _setupApply.Disabled = _ended || _setupSubmitted != null;
        _setupDisable.Disabled = _ended || !setup.Enabled || _setupSubmitted != null;
    }
    private async Task RevealSetupError()
    {
        // La descripción de los afijos puede dejar el aviso fuera del área visible.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (GodotObject.IsInstanceValid(this) && IsInsideTree() && _setupError.Length > 0 &&
            GodotObject.IsInstanceValid(_scroll) && GodotObject.IsInstanceValid(_setupStatus))
            _scroll.EnsureControlVisible(_setupStatus);
    }
    private void SubmitEquipmentSetup(bool enabled)
    {
        if (_player == null || _ended || _setupSubmitted != null) return;
        var settings = enabled ? new SurvivalEquipmentSetup { Enabled = true, Element = (Element)_setupElement.GetSelectedId(),
            Priorities = _setupPriorities.Select(p => p.GetSelectedId()).Where(id => id != NoAffixPriority).Select(id => (ItemAffixKind)id).ToArray() }
            : _player.EquipmentSetup with { Enabled = false };
        if (!settings.Valid)
        {
            _setupError = "Elige cada afijo una sola vez; las prioridades no pueden repetirse.";
            _setupStatus.Text = _setupError;
            _ = RevealSetupError();
            return;
        }
        if (_overviewPreview)
        {
            _setupEditing = false;
            _submit(new() { Type = "defense_equipment_setup", SurvivalEquipmentSetup = settings });
            _setupStatus.Text = "EJEMPLO APLICADO · " + Ui.ElementName(settings.Element) + " · No modifica tu configuración real.";
            return;
        }
        bool saved = _main.RememberSurvivalEquipmentSetup(settings);
        _setupSaveFailed = !saved;
        _setupSubmitted = settings.Copy(); _setupSubmittedAt = Time.GetTicksMsec(); _setupEditing = false; _setupError = "";
        _setupStatus.Text = saved ? "Aplicando configuración…" : "Aplicando en esta partida. No se pudo guardar la preferencia en el dispositivo.";
        _submit(new() { Type = "defense_equipment_setup", SurvivalEquipmentSetup = settings });
    }
}

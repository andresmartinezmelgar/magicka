extends "res://Menus/Combat/BattleEffects.gd"
## Las piezas siguen ancladas por SurvivalEquipmentHud. Su borde lo sigue
## eligiendo el cliente según la rareza y nunca se pierde al pulsar.
const Interior = preload("res://Menus/MenuInterior.gd")
const MYTHIC := Color("cf9cff")
const COLORS := [Art.CYAN, Art.AMETHYST, Color("ff9962"), Art.MINT, Art.GOLD, Color("f7adff"), Color("a6c4ff"), Color("ffd8a2")]
const GLYPHS := [6, 1, 7, 5, 9, 8, 2, 5]
var _items: Array[Button] = []
var _levels: Array[int] = []
var _mythics: Array[Button] = []
var _summary: Control
var _shop: Control
var _stats: Control
var _prev_level := 0
var _powers: Array[Button] = []
var _renderer: Node
var _next_sample := 0.0

func setup() -> void:
	var strip := host if host.name == &"SurvivalEquippedItems" else host.get_node("SurvivalEquippedItems")
	for b in strip.get_children():
		if b is Button and String(b.name).begins_with("SurvivalEquipped_"):
			_items.append(b)
			_levels.append(-1)
			b.draw.connect(_piece.bind(b))
			b.queue_redraw()
	if strip == host:
		return
	var main := get_tree().current_scene
	if main and main.get(&"_defensePanel") == host:
		_renderer = main.get(&"_renderer")
	_summary = host.get_node("DefenseSummary")
	_stats = _summary.get_child(0).get_child(0)
	Art.plate(_summary, Art.MINT)
	Art.button(_summary.find_child("DefenseShopButton", true, false), Art.GOLD)
	_shop = host.get_node("DefenseShop")
	Interior.new().attach(_shop, "Supervivencia", null)
	_shop.visibility_changed.connect(_modal)
	_decorate.call_deferred()

func _modal() -> void:
	_bursts.clear()
	queue_redraw()

func _piece(b: Button) -> void:
	var style := b.get_theme_stylebox("normal") as StyleBoxFlat
	var ink := style.border_color if style.border_width_left > 2 else Color("9587ba")
	var r := b.size
	Art.Style.fade(b, Rect2(4,4,r.x-8,r.y-8), Art.INK.lerp(ink,0.12), Color("171028e8"), true)
	if ink.is_equal_approx(MYTHIC):
		Art.gem(b, Vector2(r.x/2, 5), 4, MYTHIC)

func _decorate() -> void:
	if not is_inside_tree() or not is_instance_valid(_shop) or not _shop.is_inside_tree() or host.is_queued_for_deletion():
		return
	for i in [0, 1, 2, 3, 5, 7]:
		var b := _shop.find_child("DefenseTab%d" % i, true, false) as Button
		var color: Color = COLORS[i]
		var icon := Art.Style.icon(GLYPHS[i])
		Art.box(b, "normal", Art.INK.lerp(color, 0.1), Color(color, 0.65))
		b.draw.connect(_tab.bind(b, color, icon))
		b.queue_redraw()
	var section := _shop.find_child("DefenseSection2", true, false)
	for prefix in ["DefenseAura", "DefensePassive"]:
		for b: Button in section.find_children(prefix + "*", "Button", true, false):
			# Solo las compras numeradas, no las pestañas de navegación del menú.
			if not String(b.name).trim_prefix(prefix).is_valid_int():
				continue
			var card := b.get_parent().get_parent() as PanelContainer
			if not is_instance_valid(card):
				continue
			_powers.append(b)
			var color := Art.CYAN if prefix == "DefenseAura" else Art.AMETHYST
			Art.box(card, "panel", Art.INK.lerp(color, 0.085), color)
			b.draw.connect(_rank.bind(b, color))
	for key in ["DefenseEquipmentTotals", "DefenseProgressStatsTable", "DefenseTotals"]:
		var table := _shop.find_child(key, true, false)
		for entry in table.get_children():
			Art.cell(entry)
		table.child_entered_tree.connect(_row)

static func _row(item: Node) -> void:
	if item is Control:
		Art.cell.call_deferred(item)

func _tab(b: Button, ink: Color, icon: Texture2D) -> void:
	var s := b.size
	Art.Style.fade(b, Rect2(4,3,s.x-8,s.y-6), Color(ink,0.17), Color(ink,0))
	var length := b.get_theme_font("font").get_string_size(b.text, HORIZONTAL_ALIGNMENT_LEFT, -1,
		b.get_theme_font_size("font_size")).x
	if length < s.x - 100:
		var at := Vector2(32, s.y/2)
		b.draw_arc(at, 17, 0, TAU, 28, Color(ink,0.7), 1.4, true)
		b.draw_texture_rect(icon, Rect2(at-Vector2(12,12), Vector2(24,24)), false, ink)

func _rank(b: Button, ink: Color) -> void:
	var rank: Vector2i = b.get_meta(&"power_rank", Vector2i.ZERO)
	if rank.y < 1:
		return
	var w := minf(b.size.x * 0.55 / rank.y, 52)
	var left := (b.size.x - w * rank.y)/2
	for i in rank.y:
		b.draw_rect(Rect2(left + i*w, b.size.y-6, w-3, 3), ink if i < rank.x else Color("655779"))

func _check_powers() -> void:
	for b in _powers:
		if not b.is_visible_in_tree():
			continue
		var rank: Vector2i = b.get_meta(&"power_level", Vector2i.ZERO)
		if rank.y < 1 or rank == b.get_meta(&"power_rank", Vector2i.ZERO):
			continue
		var old: Vector2i = b.get_meta(&"power_rank",rank)
		b.set_meta(&"power_rank",rank)
		if rank.x > old.x:
			burst(b, Art.GOLD, Vector2(0.5, 0.8), 38)
		b.queue_redraw()

func update_effects() -> bool:
	if Quality.level == Quality.Level.AUTO and clock >= _next_sample and is_instance_valid(_renderer):
		_next_sample = clock + 0.25
		var count = _renderer.get(&"DefenseMinionVisualCount")
		if count is int:
			Quality.observe_enemies(count)
	if _shop and _shop.is_visible_in_tree():
		_check_powers()
		return false
	if _stats and _stats.is_visible_in_tree():
		var level := Art.text(_stats).get_slice(" ",1).to_int()
		if _prev_level > 0 and level > _prev_level:
			burst(_summary, Art.GOLD, Vector2(0.2,0.18), 37)
		_prev_level = level
	var had_light := not _mythics.is_empty()
	_mythics.clear()
	for i in _items.size():
		var b := _items[i]
		if not b.is_visible_in_tree():
			continue
		var indicator := b.get_child(-1)
		var level: int = indicator.get(&"_level")
		var style := b.get_theme_stylebox("normal") as StyleBoxFlat
		if _levels[i] >= 0 and level > _levels[i]:
			burst(b, style.border_color, Vector2(0.5,0.5), 44)
		_levels[i] = level
		if style.border_color.is_equal_approx(MYTHIC) and Quality.level != Quality.Level.OFF:
			_mythics.append(b)
	return had_light or not _mythics.is_empty()

func draw_effects() -> void:
	if _shop and _shop.is_visible_in_tree():
		return
	for b in _mythics:
		if not b.is_visible_in_tree():
			continue
		var rect := b.get_global_rect()
		var cycle := fposmod(clock * 0.45, 1.0)
		for phase in [0.0, 0.5]:
			var point := rect.get_center() + Vector2.from_angle((cycle + phase) * TAU) * rect.size.x * 0.46
			spark(to_local(point), 10, MYTHIC)
			Art.Style.star(self, to_local(point), 4, Color.WHITE)

static func relics(window: AcceptDialog) -> void:
	if not is_instance_valid(window) or not window.is_inside_tree():
		return
	# Ui.ConfigureDialog conserva el marco y los márgenes comunes de AcceptDialog.
	var close := window.get_ok_button()
	Art.button(close, Art.GOLD)
	for prop in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color"]:
		close.add_theme_color_override(prop, Art.GOLD)

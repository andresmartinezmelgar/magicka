extends "res://Menus/Combat/BattleEffects.gd"
## Presentación del HUD nativo. Solo lee las medidas, los textos y los valores
## confirmados por el cliente, también en el editor de controles.
const Controls = preload("res://Menus/Combat/SpellControls.gd")
const Notices = preload("res://Menus/Combat/MatchNotices.gd")
const CRITICAL := 0.25
var health: ProgressBar
var shield: ProgressBar
var charge: ProgressBar
var _header: Control
var _objective: Control
var _map: Control
var _spells: Control
var _status: Control
var _slots: Array[Control] = []
var _keys: Array[String] = []
var _gems: Array[Control] = []
var _previous_health := 0.0
var _previous_shield := 0.0
var _trail := 0.0
var _damage := -1.0
var _critical := false
var _mixing := false
var _last_time := ""
var _notices: Node2D

func setup() -> void:
	_status = host.find_child("PlayerStatusPanel", true, false)
	health = _status.find_child("HealthBar", true, false)
	shield = _status.find_child("ShieldBar", true, false)
	var energy := _status.find_child("EnergyValue", true, false).get_parent().get_child(0) as ProgressBar
	_spells = host.find_child("SpellControlsPanel", true, false)
	charge = _spells.find_child("ChargeBar", true, false)
	_header = host.find_child("HudTopScore", true, false)
	_objective = _header.get_node("MatchObjective")
	_map = host.find_child("MiniMapPanel", true, false)
	Art.plate(_status, Art.GOLD)
	Art.plate(_spells, Art.AMETHYST)
	Art.plate(_map, Art.GOLD)
	_map.draw.connect(_compass)
	_header.draw.connect(_dial)
	_header.queue_redraw()
	_meter(health, Art.RED)
	_meter(shield, Art.CYAN)
	_meter(energy, Art.AMETHYST)
	Art.box(charge, "background", Color("171327"), Color("756089"))
	Art.box(charge, "fill", Art.GOLD, Color.WHITE)
	_previous_health = health.value
	_previous_shield = shield.value
	health.value_changed.connect(_health_changed)
	shield.value_changed.connect(_shield_changed)
	_sync_warning()
	# Las tres ranuras ya tienen una identidad y un color asignados por Hud.Update.
	var stack := charge.get_parent()
	if host.get(&"MobileLayout"):
		stack.get_child(0).alignment = BoxContainer.ALIGNMENT_CENTER
	var row := stack.get_child(0).get_child(0)
	for cell: Control in row.get_children():
		_slots.append(cell)
		_keys.append("")
		cell.draw.connect(_socket.bind(cell))
	for tile in stack.get_child(2).get_children():
		if tile is PanelContainer:
			Controls.add_gem(tile, _gems)
	_notices = Notices.new()
	_notices.name = "MatchNotices"
	host.add_child(_notices)

func _meter(bar: ProgressBar, ink: Color) -> void:
	Art.box(bar, "background", Color("080b1b"), Color(Art.GOLD, 0.64))
	Art.box(bar, "fill", ink.darkened(0.35), ink.lightened(0.12))
	bar.draw.connect(_meter_finish.bind(bar, ink))
	bar.queue_redraw()

func _meter_finish(bar: ProgressBar, ink: Color) -> void:
	var s := bar.size
	if s.y < 8 or s.x < 34:
		return
	var edge := s.x * bar.ratio
	if edge > 8:
		Art.Style.fade(bar, Rect2(4, 2, edge - 8, s.y * 0.46),
			Color(ink.lightened(0.6), 0.56), Color(ink, 0.04), true)
		Art.Style.fade(bar, Rect2(4, s.y * 0.53, edge - 8, s.y * 0.43),
			Color(Art.INK, 0.04), Color(Art.INK, 0.48), true)
	if bar == health and _trail > bar.ratio:
		bar.draw_rect(Rect2(edge, 2, (_trail-bar.ratio)*s.x, s.y-4), Color("ffae7a95"))
	if bar == shield and edge > 18:
		var x := fposmod(clock * 61, s.x + 36) - 18
		if x > 8 and x < edge - 8:
			Art.Style.fade(bar, Rect2(x - 8, 3, 15, s.y - 6), Color(ink, 0), Color(ink, 0.63))
	for i in range(1, 10):
		var x := s.x * i / 10
		bar.draw_line(Vector2(x, s.y-2), Vector2(x, s.y-5), Color("ffedcb97"), 1)
	var radius := minf(12, s.y * 0.43)
	bar.draw_circle(Vector2(14, s.y/2), radius, Color("161129"))
	Art.gem(bar, Vector2(14, s.y/2), radius*0.88, ink if bar.value > 0 else ink.darkened(0.6))

func _health_changed(value: float) -> void:
	if value < _previous_health and health.max_value > 0:
		_trail = minf(_previous_health / health.max_value, 1)
		_damage = clock
		burst(health, Art.RED, Vector2(health.ratio, 0.5), 19)
	elif value > _previous_health and _previous_health > 0:
		burst(health, Art.MINT, Vector2(health.ratio, 0.5), 24)
	_previous_health = value
	_sync_warning()

func _sync_warning() -> void:
	_critical = health.value > 0 and health.ratio <= CRITICAL
	queue_redraw()

func _shield_changed(value: float) -> void:
	if value > _previous_shield:
		burst(shield, Art.CYAN, Vector2(shield.ratio, 0.5), 24)
	_previous_shield = value

func _dial() -> void:
	var s := _header.size
	if s.x < 40 or s.y < 24:
		return
	var at := s / 2
	var r := minf(s.x * 0.35, s.y * 0.49)
	_header.draw_rect(Rect2(Vector2.ZERO, s), Color("0d0b20dd"))
	Art.Style.fade(_header, Rect2(1, 1, s.x-2, s.y-2), Color("7054905d"), Color("16103100"), true)
	Art.sigil(_header, at, r, Color(Art.GOLD, 0.19), 0)
	Art.Decor.corners(_header, Art.GOLD, minf(s.y*0.22, 18), 2)
	Art.rail(_header, Vector2(at.x, 1), s.x * 0.46, Art.GOLD)
	var stamp := _last_time.split(":")
	if stamp.size() == 2 and stamp[0].is_valid_int() and stamp[1].is_valid_int():
		var second := stamp[1].to_int()
		var end := TAU * second / 60 - PI / 2
		if second > 0:
			_header.draw_arc(at, r, -PI/2, end, 48, Color(Art.GOLD, 0.54), 2.3, true)
		Art.Style.star(_header, at + Vector2.from_angle(end)*r, 4, Art.GOLD)

func _compass() -> void:
	# La brújula ocupa el margen. La proyección y los puntos del minimapa
	# pertenecen al control MiniMap y permanecen visibles.
	var half := _map.size/2
	for axis in [Vector2.UP, Vector2.RIGHT, Vector2.DOWN, Vector2.LEFT]:
		var at: Vector2 = half + axis * (half - Vector2.ONE * 9)
		var ink := Art.CYAN if axis == Vector2.UP else Art.GOLD
		_map.draw_colored_polygon(PackedVector2Array([at + axis*7, at - axis*4 + axis.orthogonal()*5,
			at - axis, at - axis*4 - axis.orthogonal()*5]), ink)
		if axis == Vector2.UP:
			_map.draw_string(ThemeDB.fallback_font, at + Vector2(9, 5), "N", HORIZONTAL_ALIGNMENT_LEFT, -1, 12, ink)

func _socket(cell: Control) -> void:
	var ink: Color = cell.get_theme_stylebox("panel").border_color
	var at := cell.size / 2
	var r := minf(at.x, at.y) - 3
	if r > 3:
		cell.draw_circle(at, r, Color(ink, 0.13))
		Art.sigil(cell, at, r, Color(ink, 0.86), clock * 0.78 if _mixing and Quality.level != Quality.Level.OFF else 0, 8)
		Art.Decor.corners(cell, ink, 10, 2)

func _selection() -> void:
	var mixing := charge.value > 0
	for i in _slots.size():
		var cell := _slots[i]
		var key := Art.text(cell.get_child(0).get_child(1))
		var index := Art.KEYS.find(key)
		if index >= 0:
			mixing = true
			if _keys[i] != key:
				var ink: Color = cell.get_theme_stylebox("panel").border_color
				burst(cell, ink)
				if index < _gems.size():
					burst(_gems[index], ink)
		if key != _keys[i] or (mixing or _mixing) and Quality.level != Quality.Level.OFF:
			cell.queue_redraw()
		_keys[i] = key
	_mixing = mixing

func update_effects() -> bool:
	var active := false
	if _header.is_visible_in_tree():
		var stamp := Art.text(_objective).get_slice(" ", 0)
		if _last_time != stamp:
			_last_time = stamp
			_header.queue_redraw()
	var was_mixing := _mixing
	if _spells.is_visible_in_tree():
		_selection()
		var elements_shown := not _gems.is_empty() and _gems[0].is_visible_in_tree()
		active = (elements_shown or _mixing) and Quality.level != Quality.Level.OFF
	else:
		_mixing = false
	active = active or was_mixing != _mixing
	if _status.is_visible_in_tree():
		if _trail > 0:
			_trail = move_toward(_trail, health.ratio, 0.046)
			if _trail <= health.ratio:
				_trail = 0
			health.queue_redraw()
		if shield.value > 0 and Quality.level != Quality.Level.OFF:
			shield.queue_redraw()
	return active or _critical or clock - _damage < 0.54

func draw_effects() -> void:
	if _spells.is_visible_in_tree() and Quality.level != Quality.Level.OFF:
		Controls.draw_orbits(self, _gems, clock)
		if _mixing:
			_cast_ring()
	if not _status.is_visible_in_tree():
		return
	var flash := maxf(0, 1.0 - (clock - _damage) / 0.48)
	var pulse := 0.48 + 0.34*sin(clock * 4.1) if _critical else 0.0
	if maxf(pulse, flash) > 0:
		var rect := Rect2(to_local(_status.global_position), _status.get_global_rect().size / global_scale)
		draw_rect(rect.grow(-3), Color(Art.RED, maxf(pulse, flash)), false, 4, true)
		var w := minf(host.size.x * 0.07, 92)
		var ink := Color(Art.RED, maxf(pulse, flash) * 0.24)
		Art.Style.fade(self, Rect2(0, 0, w, host.size.y), ink, Color(ink, 0))
		Art.Style.fade(self, Rect2(host.size.x-w, 0, w, host.size.y), Color(ink, 0), ink)

func _cast_ring() -> void:
	# Las runas de las tres cargas envían chispas hacia el sello central.
	var middle := _slots[1]
	var center := to_local(middle.get_global_rect().get_center())
	var s := middle.get_global_rect().size / global_scale
	var angle := clock * (1.1 + charge.ratio)
	var r := s.y * 0.53
	for i in 3:
		if not Art.KEYS.has(_keys[i]):
			continue
		var ink: Color = _slots[i].get_theme_stylebox("panel").border_color
		var start := angle + TAU * i/3
		draw_arc(center, r, start, start + PI * 0.52, 16, Color(ink,0.93), 1.6, true)
		spark(center + Vector2.from_angle(start)*r, 7*global_scale.y, ink)
		if i != 1:
			var from := to_local(_slots[i].get_global_rect().get_center())
			spark(from.lerp(center, fposmod(clock*1.6, 1.0)), 6, Color(ink,0.85))

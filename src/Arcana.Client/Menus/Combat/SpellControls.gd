extends "res://Menus/Combat/BattleEffects.gd"
## Las dos palancas usan su centro activo, incluso si el dedo las desplaza.
## El controlador nativo conserva sus gestos, los límites y los rótulos.
var _gems: Array[Control] = []
var _hidden: Array = []
var _editor := false
var _pressed := 0

func setup() -> void:
	_editor = host.get(&"EditorMode")
	_read_hidden()
	visibility_changed.connect(_read_hidden)
	for child in host.get_children():
		if not child is PanelContainer:
			continue
		var key := String(child.name)
		if key.begins_with("TouchElement"):
			add_gem(child, _gems)
		elif key.begins_with("Touch"):
			var ink := Art.GOLD
			if key.begins_with("TouchUtility"):
				ink = Color("c4b8ef")
			elif key in ["TouchSelf", "TouchSpellDefense"]:
				ink = Art.MINT
			Art.plate(child, ink)
	# El mismo dibujo recibe los cambios de radio, arrastre y reposo de C#.
	host.draw.connect(queue_redraw)
	host.queue_redraw()

func _read_hidden() -> void:
	if not host.is_visible_in_tree() or _editor:
		return
	_hidden.clear()
	# DevicePreferences escribe una copia completa al guardar el editor.
	if FileAccess.file_exists("user://touch-controls.json"):
		var prefs = JSON.parse_string(FileAccess.get_file_as_string("user://touch-controls.json"))
		if prefs is Dictionary and prefs.get("HiddenControls") is Array:
			_hidden = prefs.HiddenControls
	host.queue_redraw()

func _sticks() -> void:
	for moving in [true, false]:
		if ("Move" if moving else "Aim") in _hidden:
			continue
		var center: Vector2 = host.get(&"_moveCenter" if moving else &"_aimCenter")
		var radius: float = host.get(&"MoveRadius" if moving else &"AimRadius")
		if radius < 10:
			continue
		var direction: Vector2 = host.get(&"_move" if moving else &"_aimKnob")
		var ink := Art.CYAN if moving else Art.GOLD
		var held: bool = host.get(&"_moveFinger" if moving else &"_aimFinger") >= 0
		var angle := direction.angle() if held else 0.0
		var knob := center + direction * radius * (1.0 - 27.0 / 82.0)
		var k := 27.0 * radius / 82.0
		# La banda superior queda libre para los textos del gesto actual.
		draw_arc(center, radius - 3, 0, TAU, 56, Color(Art.INK, 0.68), 4, true)
		draw_arc(center, radius * 0.62, 0, TAU, 44, Color(ink, 0.38), 1.4, true)
		for j in 20:
			var axis := Vector2.from_angle(j * TAU / 20)
			if axis.y < -0.46:
				continue
			var at := center + axis * radius * 0.81
			var h := radius * 0.062
			draw_polyline(PackedVector2Array([at - axis.orthogonal()*h, at + axis*h,
				at + axis.orthogonal()*h]), Color(ink, 0.72), 1.3, true)
			if j % 4 == 0:
				Art.Style.star(self, at - axis * h, h, Color(ink, 0.9))
		if held:
			draw_arc(center, radius - 4, angle - 0.42, angle + 0.42, 18, ink.lightened(0.4), 4, true)
			draw_line(center, knob, Color(ink, 0.62), 3, true)
		draw_circle(knob, k * 0.88, Color(Art.INK, 0.6), true, -1, true)
		Art.sigil(self, knob, k, Color(ink, 0.93), angle, 8)
		Art.gem(self, knob, k * 0.58, ink)

static func add_gem(tile: PanelContainer, list: Array[Control]) -> void:
	var ink: Color = tile.get_theme_stylebox("panel").border_color
	Art.box(tile, "panel", Art.INK.lerp(ink, 0.06), Color(ink, 0.62), 10)
	var icon := tile.get_child(0).get_child(0) as Control
	if icon is HBoxContainer:
		icon = icon.get_child(0)
	list.append(icon)
	tile.draw.connect(_gem_back.bind(tile, icon, ink))
	tile.resized.connect(tile.queue_redraw)
	icon.item_rect_changed.connect(tile.queue_redraw)
	icon.get_parent().sort_children.connect(tile.queue_redraw)
	tile.queue_redraw()

static func _gem_back(tile: Control, icon: Control, ink: Color) -> void:
	var s := tile.size
	var center := tile.get_global_transform().affine_inverse() * (icon.get_global_transform() * (icon.size / 2))
	var r := minf(18, minf(center.y - 1, s.x * 0.2))
	if r < 5:
		return
	Art.Style.fade(tile, Rect2(5, 3, s.x - 10, s.y - 6), Color(ink, 0.18), Color(ink, 0), true)
	tile.draw_circle(center, r, Color(Art.INK, 0.88), true, -1, true)
	tile.draw_arc(center, r, 0, TAU, 36, ink, 1.1, true)
	for sign_x in [-1, 1]:
		var start := center + Vector2(sign_x * r, 0)
		var end := center + Vector2(sign_x * minf(s.x * 0.36, r + 16), 0)
		if end.x > 4 and end.x < s.x - 4 and absf(center.x - s.x/2) < 3:
			tile.draw_line(start, end, Color(ink, 0.5), 1, true)
			Art.Style.star(tile, end, 3.5, ink)
	Art.Decor.corners(tile, ink.lightened(0.3), 12, 4)

func update_effects() -> bool:
	var mask := 0
	for i in _gems.size():
		var tile := _gems[i].get_parent().get_parent() as Control
		if tile.is_visible_in_tree() and tile.modulate.r > 1.01:
			mask |= 1 << i
			if not (_pressed & (1 << i)):
				burst(_gems[i], tile.get_theme_stylebox("panel").border_color, Vector2(0.5,0.5), 28)
	_pressed = mask
	return Quality.level != Quality.Level.OFF

func draw_effects() -> void:
	_sticks()
	if Quality.level != Quality.Level.OFF:
		draw_orbits(self, _gems, clock)

static func draw_orbits(layer: Node2D, gems: Array[Control], phase: float) -> void:
	for i in gems.size():
		var icon := gems[i]
		if not icon.is_visible_in_tree() or icon.size.x < 2:
			continue
		var at := layer.to_local(icon.get_global_transform() * (icon.size / 2))
		var radius := minf(18.0, icon.size.y * 0.71) * icon.get_global_transform().get_scale().y / layer.global_scale.y
		var pos := at + Vector2.from_angle(phase * (0.95 + i * 0.04) + i * 1.8) * radius
		Art.Style.star(layer, pos, 2.8 + sin(phase*3 + i), Color("ffedc5"))

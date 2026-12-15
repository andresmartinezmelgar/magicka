extends Button

const Style = preload("res://Menus/Skin.gd")
const WIZARDS = ["balanced", "pyromancer", "cryomancer", "stormcaller", "geomancer"]
const SEALS = ["fire", "ice", "arcane", "solar"]
const TINT = [Color("ff976d"), Color("6beafa"), Color("d4a0ff"), Color("ffcf71")]
const DEEP = [Color("310f25"), Color("07243c"), Color("201339"), Color("341d1a")]
const LIGHT = [Color("b53627"), Color("0684a8"), Color("7035b0"), Color("b66211")]

@export_range(0, 3) var kind := 0
@export var title := ""
@export var detail := ""
var _art: Texture2D
var _rival: Texture2D
var _seal: Texture2D
var _margin := MarginContainer.new()
var _title := Label.new()
var _detail := Label.new()

func _ready() -> void:
	Style.clear_button(self)
	accessibility_name = title
	accessibility_description = detail
	_seal = load("res://Assets/CapturePoints/%s.png" % SEALS[kind])
	match kind:
		0:
			_art = _wizard(1)
			_rival = _wizard(3)
		1: _art = _wizard(2)
		2: set_wizard(0)
		3: _art = _wizard(4)
	add_child(_margin)
	_margin.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_margin.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var column := VBoxContainer.new()
	column.alignment = BoxContainer.ALIGNMENT_CENTER
	column.mouse_filter = Control.MOUSE_FILTER_IGNORE
	column.add_theme_constant_override("separation", 0)
	_margin.add_child(column)
	_title.text = title
	_title.name = "Title"
	_title.add_theme_font_override("font", Style.DISPLAY)
	_title.add_theme_color_override("font_color", Color("fff3dc"))
	_detail.text = detail
	_detail.name = "Description"
	_detail.add_theme_color_override("font_color", Color("ede9f7"))
	for label in [_title, _detail]:
		label.add_theme_constant_override("shadow_outline_size", 4)
		label.add_theme_constant_override("shadow_offset_y", 2)
		label.add_theme_color_override("font_shadow_color", Color("070817cc"))
		column.add_child(label)
	resized.connect(_layout)
	_layout()

func _wizard(index: int) -> Texture2D:
	return load("res://Assets/Wizards/%s.png" % WIZARDS[index])

func set_wizard(index: int) -> void:
	_art = _wizard(index if index >= 0 and index < WIZARDS.size() else 0)
	queue_redraw()

func _upright() -> bool:
	return size.y > size.x * 0.70

func _layout() -> void:
	var stacked := _upright()
	var scale_factor := minf(size.x / 550, size.y / 195)
	if stacked:
		scale_factor = minf(size.x / 385, size.y / 360)
	var inset := roundi(clampf(size.x * 0.065, 14, 46))
	_margin.add_theme_constant_override("margin_top", roundi(size.y * 0.50) if stacked else 0)
	for label in [_title, _detail]:
		label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER if stacked else HORIZONTAL_ALIGNMENT_LEFT
	_margin.add_theme_constant_override("margin_left", inset)
	_margin.add_theme_constant_override("margin_right", inset)
	_title.add_theme_font_size_override("font_size", roundi(clampf(46 * scale_factor, 23, 58)))
	_detail.add_theme_font_size_override("font_size", roundi(clampf(18.5 * scale_factor, 13, 23)))
	queue_redraw()

func _outline(inset: float, cut: float) -> PackedVector2Array:
	var x := size.x - inset
	var y := size.y - inset
	var c := inset + cut
	return PackedVector2Array([Vector2(c, inset), Vector2(x - cut, inset), Vector2(x, c),
		Vector2(x, y - cut), Vector2(x - cut, y), Vector2(c, y), Vector2(inset, y - cut), Vector2(inset, c)])

func _draw() -> void:
	if not is_node_ready() or minf(size.x, size.y) < 40:
		return
	var edge: Color = TINT[kind]
	var deep: Color = DEEP[kind]
	var light: Color = LIGHT[kind]
	var highlighted := has_focus() or is_hovered()
	var cut := clampf(size.y * 0.068, 9, 20)
	var path := _outline(1, cut)
	var shadow := path.duplicate()
	for i in shadow.size():
		shadow[i] += Vector2(0, 4)
	draw_colored_polygon(shadow, Color("00000a99"))
	draw_polygon(path, PackedColorArray([deep, light, light, deep, deep, Style.INK, Style.INK, deep]))
	_illustrate(edge)
	if highlighted or button_pressed:
		draw_colored_polygon(path, Color(edge, 0.09) if not button_pressed else Color("06051655"))
	path.append(path[0])
	draw_polyline(path, Style.GOLD if highlighted else edge.darkened(0.13), 3 if highlighted else 1.6, true)

func _illustrate(edge: Color) -> void:
	var h := minf(size.y, size.x * 0.41)
	var center := Vector2(size.x * 0.766, size.y * 0.50)
	if _upright():
		h = minf(size.y * 0.50, size.x * 0.76)
		center = Vector2(size.x * 0.50, size.y * 0.31)
	var radius := h * 0.47
	draw_texture_rect(_seal, Rect2(center - Vector2.ONE * radius, Vector2.ONE * radius * 2), false,
		Color(1, 1, 1, 0.68 if kind != 0 else 0.45))
	var rng := RandomNumberGenerator.new()
	rng.seed = 991 + kind
	for i in (10 if size.x < 370 else 22):
		var point := Vector2(size.x * rng.randf_range(0.48, 0.94), size.y * rng.randf_range(0.065, 0.93))
		if _upright():
			point = Vector2(size.x * rng.randf_range(0.06, 0.94), size.y * rng.randf_range(0.07, 0.54))
		var ink := Color(edge.lightened(0.35), rng.randf_range(0.25, 0.95))
		if i % 11 == 0:
			Style.star(self, point, rng.randf_range(1.8, 4.7), ink)
		else:
			draw_circle(point, rng.randf_range(0.5, 1.35), ink, true, -1, true)
	match kind:
		0:
			_pose(_rival, 12, center + Vector2(-h * 0.345, 0), h * 0.79)
			_pose(_art, 4, center + Vector2(h * 0.185, 0), h * 0.79)
		1: _pose(_art, 3, center + Vector2(-h * 0.08, h * 0.01), h * 0.95)
		2: _pose(_art, 0, center, h * 0.99)
		3: _pose(_art, 7, center, h * 0.97)

func _pose(atlas: Texture2D, frame: int, center: Vector2, height: float) -> void:
	# Los originales del juego tienen cuatro orientaciones y cuatro poses por fila.
	var cell := atlas.get_size() / 4.0
	var offset := Vector2(frame % 4, floori(frame / 4.0)) * cell
	var dest := Rect2(center - Vector2.ONE * height / 2, Vector2.ONE * height)
	var source := Rect2(offset + Vector2.ONE, cell - Vector2.ONE * 2)
	# La fila siguiente del geomante invade los últimos ocho píxeles de esta celda.
	if kind == 3:
		dest.size.y *= (source.size.y - 10.0) / source.size.y
		source.size.y -= 10.0
	draw_texture_rect_region(atlas, dest, source)

extends RefCounted

const DISPLAY = preload("res://Menus/Art/CormorantGaramond_700Bold.ttf")
const GLYPHS = preload("res://Menus/Art/Glyphs.svg")
const GOLD = Color("ffdb91")
const INK = Color("0a0c1e")

static func icon(index: int) -> AtlasTexture:
	var texture := AtlasTexture.new()
	texture.atlas = GLYPHS
	texture.region = Rect2(index * 96, 0, 96, 96)
	texture.filter_clip = true
	return texture

static func clear_button(button: Button) -> void:
	var blank := StyleBoxEmpty.new()
	for state in ["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"]:
		button.add_theme_stylebox_override(state, blank)
	button.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND

static func fade(rect: CanvasItem, box: Rect2, a: Color, b: Color, vertical := false) -> void:
	var corners := PackedVector2Array([box.position, Vector2(box.end.x, box.position.y),
		box.end, Vector2(box.position.x, box.end.y)])
	rect.draw_polygon(corners, PackedColorArray([a, a, b, b] if vertical else [a, b, b, a]))

static func star(canvas: CanvasItem, at: Vector2, radius: float, color: Color) -> void:
	var points := PackedVector2Array()
	for i in 8:
		points.append(at + Vector2.from_angle(i * PI / 4.0) * radius * (1.0 if i % 2 == 0 else 0.29))
	canvas.draw_colored_polygon(points, color)

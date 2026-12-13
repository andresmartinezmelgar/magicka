extends RefCounted
## Dibujo en coordenadas locales. Las decoraciones no participan en el tamaño
## mínimo, el cálculo de las zonas táctiles ni la captura de eventos.
const Style = preload("res://Menus/Skin.gd")
const Decor = preload("res://Menus/MenuArt.gd")
const GOLD := Color("ffdb91")
const CYAN := Color("71e4ff")
const RED := Color("ff5862")
const AMETHYST := Color("c29aff")
const MINT := Color("64f9bd")
const INK := Color("0d0c20")
const KEYS := ["Q", "W", "E", "R", "A", "S", "D", "F"]

static func text(label: Control) -> String:
	return str(label.get(&"Text"))

static func box(c: Control, state: String, fill: Color, edge: Color, radius := 6) -> void:
	var old := c.get_theme_stylebox(state) as StyleBoxFlat
	if not old:
		return
	var style := old.duplicate() as StyleBoxFlat
	style.bg_color = fill
	style.border_color = edge
	style.set_corner_radius_all(radius)
	c.add_theme_stylebox_override(state, style)

static func plate(c: Control, ink: Color, alpha := 0.94) -> void:
	box(c, "panel", Color(INK, alpha), ink.darkened(0.39), 8)
	c.draw.connect(trim.bind(c, ink))
	c.queue_redraw()

static func trim(c: Control, ink: Color) -> void:
	var s := c.size
	if s.x < 45 or s.y < 18:
		return
	Style.fade(c, Rect2(4, 3, s.x - 8, minf(s.y - 6, 90)), Color(ink, 0.12), Color(ink, 0), true)
	Decor.corners(c, ink, minf(18, s.y * 0.28), 3)
	rail(c, Vector2(s.x / 2, 1.8), minf(s.x * 0.28, 146), ink)

static func rail(c: CanvasItem, at: Vector2, width: float, ink: Color) -> void:
	Style.fade(c, Rect2(at - Vector2(width, 0), Vector2(width, 1)), Color(ink, 0), ink)
	Style.fade(c, Rect2(at, Vector2(width, 1)), ink, Color(ink, 0))
	Style.star(c, at + Vector2(0, 1), 4, ink)

static func gem(c: CanvasItem, at: Vector2, r: float, ink: Color) -> void:
	# Bisel, cuatro caras y el reflejo del cristal.
	var d := PackedVector2Array([at + Vector2(0, -r), at + Vector2(r * 0.79, 0),
		at + Vector2(0, r), at - Vector2(r * 0.79, 0), at + Vector2(0, -r)])
	var center := at + Vector2(-0.2, -0.28) * r
	var faces := [ink.lightened(0.58), ink, ink.darkened(0.52), ink.lightened(0.14)]
	for i in 4:
		c.draw_colored_polygon(PackedVector2Array([center, d[i], d[i+1]]), faces[i])
	c.draw_polyline(d, GOLD, 1.25, true)
	Style.star(c, center, r * 0.34, Color.WHITE)

static func sigil(c: CanvasItem, at: Vector2, radius: float, ink: Color, angle: float, count := 12) -> void:
	if radius < 5:
		return
	c.draw_arc(at, radius, 0, TAU, 56, ink, 1.35, true)
	c.draw_arc(at, radius * 0.76, 0, TAU, 44, Color(ink, ink.a * 0.6), 1.0, true)
	for i in count:
		var axis := Vector2.from_angle(angle + i * TAU / count)
		var normal := axis.orthogonal()
		var base := at + axis * radius * 0.875
		var h := radius * 0.072
		var points := PackedVector2Array()
		match i % 4:
			0:
				points = PackedVector2Array([base - normal*h, base + axis*h, base + normal*h, base - axis*h, base - normal*h])
			1:
				points = PackedVector2Array([base - normal*h - axis*h, base + axis*h, base + normal*h - axis*h])
			2:
				points = PackedVector2Array([base - axis*h, base + axis*h, base + normal*h])
			3:
				points = PackedVector2Array([base - normal*h, base + axis*h, base + normal*h])
		c.draw_polyline(points, ink, 1.3, true)

static func button(b: Button, ink: Color) -> void:
	for state in ["normal", "hover", "pressed", "disabled"]:
		var intensity := 0.09 if state == "normal" else (0.03 if state == "disabled" else 0.23)
		box(b, state, INK.lerp(ink, intensity), Color(ink, 0.55 if state == "normal" else 0.85))
	b.draw.connect(button_edge.bind(b, ink))
	b.queue_redraw()

static func button_edge(b: Button, ink: Color) -> void:
	if not b.disabled:
		Decor.corners(b, GOLD if b.is_hovered() or b.has_focus() else ink, 12, 3)

static func cell(item: Control) -> void:
	if not is_instance_valid(item) or not item.is_inside_tree() or not item.has_theme_stylebox_override("normal"):
		return
	var table := item.get_parent() as GridContainer
	if not table:
		return
	var row := floori(float(item.get_index()) / table.columns)
	var fill := Color("332744") if row == 0 else Color("1e1b34" if row % 2 else "121328")
	# TableCell aplica el mismo fondo a la etiqueta que mide el texto y a su RichTextLabel.
	var style := item.get_theme_stylebox("normal") as StyleBoxFlat
	if style:
		style.bg_color = fill
		style.border_color = Color("695678" if row == 0 else "423954")

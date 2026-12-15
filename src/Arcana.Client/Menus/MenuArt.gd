extends RefCounted
## Ilustraciones del menú. El cielo se pinta una vez por cambio de tamaño o sección.
const Style = preload("res://Menus/Skin.gd")
const SKY = preload("res://Menus/Art/Twilight.webp")
const SEAL = preload("res://Menus/Art/Seal.svg")
const SOLAR = preload("res://Assets/CapturePoints/solar.png")
const ICE = preload("res://Assets/CapturePoints/ice.png")
const ARCANE = preload("res://Assets/CapturePoints/arcane.png")
const FIRE = preload("res://Assets/CapturePoints/fire.png")
const CRYOMANCER = preload("res://Assets/Wizards/cryomancer.png")
const PYROMANCER = preload("res://Assets/Wizards/pyromancer.png")
const STORMCALLER = preload("res://Assets/Wizards/stormcaller.png")
const HUES = {
	"Inicio": Color("a7dfff"), "PvP": Color("ff9875"), "Salas PvP": Color("ff9875"),
	"Sala de espera": Color("ff9875"), "Contra la IA": Color("6beafa"),
	"Mi perfil": Color("ce9aff"), "Inventario": Color("bc99ff"),
	"Ayuda": Color("ffd080"), "Tienda": Color("ffbe6e"),
	"Bestiario": Color("81e5bf"), "Estadísticas": Color("8ed8ff"),
	"Controles táctiles": Color("99baff"), "Carga": Color("7ce3ff"),
	"Supervivencia": Color("edbf78")
}
const TOPICS = {
	"HelpTopicStart": [9, Color("ffcd82")], "HelpTopicControls": [-2, Color("85cbff")],
	"HelpTopicSpells": [-3, Color("dfa5ff")], "HelpTopicElements": [7, Color("64eee1")],
	"HelpTopicModes": [6, Color("ff927a")], "HelpTopicEquipment": [1, Color("acceff")],
	"HelpTopicRelics": [-1, Color("ffbf76")], "HelpTopicWizards": [8, Color("ae9aff")]
}

static func hue(section: String) -> Color:
	return HUES.get(section, Style.GOLD)

static func panorama(canvas: Control, section: String) -> void:
	var s := canvas.size
	if s.x < 1 or s.y < 1:
		return
	var scaled := SKY.get_size() * maxf(s.x / SKY.get_width(), s.y / SKY.get_height())
	var sky := Rect2((s - scaled) / 2.0, scaled)
	canvas.draw_texture_rect(SKY, sky, false)
	if section == "Inicio":
		return
	var rect := Rect2(Vector2.ZERO, s)
	var ink := hue(section)
	var alpha := 0.6 if section in ["Estadísticas", "Bestiario", "Mi perfil"] else 0.28
	Style.fade(canvas, rect, Color(Style.INK, alpha), Color("05051bc7"), true)
	Style.fade(canvas, rect, Color(ink, 0.055), Color(ink, 0.0))

static func stamp(canvas: Control, texture: Texture2D, center: Vector2, radius: float, opacity: float) -> void:
	var r := Vector2.ONE * radius
	canvas.draw_texture_rect(texture, Rect2(center - r, 2 * r), false, Color(1,1,1,opacity))

static func corners(c: Control, ink: Color, reach: float, inset: float) -> void:
	for k in [Vector2(1, 1), Vector2(-1, 1), Vector2(1, -1), Vector2(-1, -1)]:
		var origin: Vector2 = c.size * (Vector2.ONE - k) / 2 + k * inset
		var point: Vector2 = origin + k * reach * 0.16
		c.draw_polyline(PackedVector2Array([origin + k * Vector2(reach, 0), point,
			origin + k * Vector2(0, reach)]), ink, 1.15, true)
		Style.star(c, point, clampf(reach * 0.16, 1.6, 4), Style.GOLD)

static func panel(c: Control, outer: bool, accent: Color) -> void:
	var s := c.size
	if s.x < 70 or s.y < 30:
		return
	if outer:
		Style.fade(c, Rect2(0, 0, s.x, minf(s.y, 150)), Color(accent, 0.085), Color(accent, 0), true)
		corners(c, accent, 20, 3)
	if c.name == &"EquipmentAvatarPane":
		stamp(c, ARCANE, s * Vector2(0.5, 0.46), minf(s.x, s.y) * 0.49, 0.65)

static func topic_icon(b: Button, topic: String) -> void:
	var entry: Array = TOPICS[topic]
	var accent: Color = entry[1]
	var radius := clampf(b.size.y * 0.25, 16, 25)
	var at := Vector2(36, b.size.y / 2)
	b.draw_arc(at, radius + 1, 0, TAU, 48, Color(accent, 0.58), 1.2, true)
	if entry[0] == -2:
		var stick := at + Vector2(6, -6)
		b.draw_arc(at + Vector2(-4, 3), 9, 0, TAU, 26, accent, 1.8, true)
		b.draw_line(at + Vector2(-4, 3), stick, accent, 2.2, true)
		b.draw_circle(stick, 5, accent, true, -1, true)
	elif entry[0] == -3:
		Style.star(b, at + Vector2(-4, 1), 12, accent)
		Style.star(b, at + Vector2(8, -8), 6, accent)
	elif entry[0] == -1:
		stamp(b, SEAL, at, radius * 0.78, 1.0)
	else:
		var r := Vector2.ONE * radius * 0.65
		b.draw_texture_rect(Style.icon(entry[0]), Rect2(at - r, r * 2), false, accent)

static func empty_rooms(c: Control, rows: Node) -> void:
	if rows.get_child_count() == 0 and c.size.y > 64:
		wizards(c, c.size * 0.5, minf(c.size.y - 5, 160), true)

static func wizards(c: Control, at: Vector2, h: float, duel: bool) -> void:
	var edge := hue("PvP" if duel else "Contra la IA")
	var extent := minf(c.size.x * 0.44, 2 * h)
	for direction in [-1, 1]:
		var origin := at + Vector2(direction * h * (0.72 if duel else 0.51), 0)
		var end := at + Vector2(direction * extent, 0)
		if origin.distance_to(end) > 22:
			c.draw_line(origin, end, Color(edge, 0.48), 1.1, true)
			Style.star(c, end, 4.5, Style.GOLD)
	if duel:
		stamp(c, FIRE, at, h * 0.49, 0.75)
		_pose(c, STORMCALLER, 12, at - Vector2(h * 0.28, 0), h * 0.86)
		_pose(c, PYROMANCER, 4, at + Vector2(h * 0.28, 0), h * 0.86)
	else:
		stamp(c, ICE, at, h * 0.49, 0.88)
		_pose(c, CRYOMANCER, 3, at, h * 0.90)

static func _pose(c: Control, atlas: Texture2D, frame: int, at: Vector2, h: float) -> void:
	var cell := atlas.get_size() / 4.0
	var offset := Vector2(frame % 4, floori(frame / 4.0)) * cell
	c.draw_texture_rect_region(atlas, Rect2(at - Vector2.ONE * h * 0.5, Vector2.ONE * h),
		Rect2(offset + Vector2.ONE, cell - Vector2.ONE * 2))

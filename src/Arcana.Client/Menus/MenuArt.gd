extends RefCounted
## Ilustraciones del menú. El cielo se pinta una vez por cambio de tamaño o sección.
const Style = preload("res://Menus/Skin.gd")
const SKY = preload("res://Menus/Art/Twilight.webp")
const BOOK = preload("res://Menus/Art/Grimoire.svg")
const SEAL = preload("res://Menus/Art/Seal.svg")
const CRYSTAL = preload("res://Assets/CapturePoints/crystal.png")
const SOLAR = preload("res://Assets/CapturePoints/solar.png")
const ICE = preload("res://Assets/CapturePoints/ice.png")
const ARCANE = preload("res://Assets/CapturePoints/arcane.png")
const FIRE = preload("res://Assets/CapturePoints/fire.png")
const NATURE = preload("res://Assets/CapturePoints/nature.png")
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

static func sigil(section: String) -> Texture2D:
	match section:
		"PvP", "Salas PvP", "Sala de espera": return FIRE
		"Mi perfil", "Inventario": return ARCANE
		"Contra la IA", "Carga": return ICE
		"Bestiario": return NATURE
		"Ayuda", "Tienda": return SOLAR
	return CRYSTAL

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
	if section == "Mi perfil" and s.x >= 1220:
		# La ficha ocupa la columna central. Los sellos flanquean los márgenes libres.
		var radius := minf(165, (s.x - 900) * 0.2)
		for side in [0.0, 1.0]:
			var center := Vector2(absf(s.x * side - radius * 1.12), s.y * 0.5)
			stamp(canvas, ARCANE, center, radius, 0.55)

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

static func panel(c: Control, section: String, outer: bool, accent: Color) -> void:
	var s := c.size
	if s.x < 70 or s.y < 30:
		return
	var hero := c.name in [&"OptionAHero", &"ShopHero"]
	var portrait := c.name == &"EquipmentAvatarPane"
	var glow := 0.25 if hero else (0.12 if outer else 0.08)
	var cap := minf(s.y - 6, 190.0)
	Style.fade(c, Rect2(4, 3, s.x - 8, cap), Color(accent, glow), Color(accent, 0.0), true)
	if hero or outer or portrait:
		corners(c, accent, 25 if outer else 15, 3)
		var center := Vector2(s.x * 0.5, 1.5)
		var length := minf(s.x * 0.30, 210)
		Style.fade(c, Rect2(center - Vector2(length, 0), Vector2(length, 1)), Color(accent, 0), accent)
		Style.fade(c, Rect2(center, Vector2(length, 1)), accent, Color(accent, 0))
		Style.star(c, center + Vector2(0, 1), 5, Style.GOLD)
	if portrait:
		stamp(c, ARCANE, s * Vector2(0.5, 0.46), minf(s.x, s.y) * 0.49, 0.72)
	elif hero and s.x > 620:
		var at := Vector2(s.x * (0.85 if c.name == &"OptionAHero" else 0.62), s.y * 0.50)
		stamp(c, sigil(section), at, s.y * 0.48, 0.76)
		if c.name == &"OptionAHero":
			var r := Vector2.ONE * s.y * 0.26
			c.draw_texture_rect(Style.icon(6 if section == "PvP" else 7), Rect2(at - r, 2 * r), false, Color.WHITE)
	elif outer and s.y > 260 and s.x > 380:
		var r := minf(s.y * 0.44, s.x * 0.27)
		var at := Vector2(s.x - r * 1.1, s.y * 0.50)
		stamp(c, sigil(section), at, r, 0.15 if section in ["Salas PvP", "Mi perfil"] else 0.075)
		if section == "Ayuda":
			var book_size := Vector2(1, 0.7) * r * 1.3
			c.draw_texture_rect(BOOK, Rect2(at - book_size * 0.5, book_size), false, Color(1, 1, 1, 0.10))

static func action(b: Button, ink: Color, gilded: bool, topic: String) -> void:
	var s := b.size
	if s.x < 56 or s.y < 32:
		return
	var bright := b.is_hovered() or b.has_focus()
	if not topic.is_empty():
		var entry: Array = TOPICS[topic]
		var accent: Color = entry[1]
		Style.fade(b, Rect2(4, 2, s.x - 8, s.y - 4), Color(accent, 0.17), Color(accent, 0.02))
		var radius := clampf(s.y * 0.25, 16, 27)
		var at := Vector2(40, s.y / 2)
		b.draw_arc(at, radius + 1, 0, TAU, 48, Color(accent, 0.65), 1.2, true)
		b.draw_arc(at, radius + 5, -0.5, 2.1, 20, Color(accent, 0.5), 1.0, true)
		if entry[0] == -2:
			var stick := at + Vector2(6, -6)
			b.draw_arc(at + Vector2(-4, 3), 9, 0, TAU, 26, accent, 1.8, true)
			b.draw_line(at + Vector2(-4, 3), stick, accent, 2.2, true)
			b.draw_circle(stick, 5, accent, true, -1, true)
		elif entry[0] == -3:
			Style.star(b, at + Vector2(-4, 1), 12, accent)
			Style.star(b, at + Vector2(8, -8), 6, accent)
			Style.star(b, at + Vector2(8, 8), 4, accent)
		elif entry[0] == -1:
			stamp(b, SEAL, at, radius * 0.78, 1.0)
		else:
			var r := Vector2.ONE * radius * 0.65
			b.draw_texture_rect(Style.icon(entry[0]), Rect2(at - r, r * 2), false, accent)
		Style.star(b, at + Vector2(0, -radius - 1), 3.8, Style.GOLD)
		return
	if b.disabled:
		return
	var edge := Color("fff0bc") if gilded else ink
	if gilded or bright:
		corners(b, edge, 11, 3)
	elif s.x > 124:
		var l := minf(s.x * 0.36, 74)
		Style.fade(b, Rect2(8, 1, l, 1), Color(edge, 0.7), Color(edge, 0))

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

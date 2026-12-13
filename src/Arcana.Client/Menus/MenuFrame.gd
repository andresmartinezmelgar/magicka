extends VBoxContainer

const Style = preload("res://Menus/Skin.gd")
const Interior = preload("res://Menus/MenuInterior.gd")
const Art = preload("res://Menus/MenuArt.gd")
var interior := Interior.new()
var selected := 0
var section := ""
var show_account := true

func _ready() -> void:
	interior.attach(%ResponsiveContentHost, "Inicio", %ResponsiveContentHost, self)
	%Section.add_theme_font_override("font", Style.DISPLAY)
	%Section.add_theme_font_size_override("font_size", 24)
	%Brand.add_theme_font_override("font", Style.DISPLAY)
	%Brand.add_theme_color_override("font_color", Style.GOLD)
	%AccountMark.texture = Style.icon(5)
	%AccountMark.modulate = Style.GOLD
	%OptionAHeader.draw.connect(_bar.bind(%OptionAHeader, true))
	%OptionAFooter.draw.connect(_bar.bind(%OptionAFooter, false))
	for b: Button in %Nav.get_children():
		Style.clear_button(b)
		interior.dust.bind_button(b)
		# Etiqueta e icono se centran juntos incluso al repartir el ancho de forma uniforme.
		b.accessibility_name = b.text
		b.text = ""
		var group := HBoxContainer.new()
		group.name = "Group"
		group.alignment = BoxContainer.ALIGNMENT_CENTER
		group.mouse_filter = Control.MOUSE_FILTER_IGNORE
		b.add_child(group)
		group.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		var glyph := TextureRect.new()
		glyph.name = "Glyph"
		glyph.texture = Style.icon(b.get_index())
		glyph.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		glyph.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
		glyph.mouse_filter = Control.MOUSE_FILTER_IGNORE
		group.add_child(glyph)
		var caption := Label.new()
		caption.name = "Caption"
		caption.text = b.accessibility_name
		caption.add_theme_color_override("font_color", Color.WHITE)
		group.add_child(caption)
		b.draw.connect(_tab.bind(b))
	resized.connect(_layout)
	select_page(0, "Inicio", true)

func select_page(page: int, title: String, account: bool) -> void:
	selected = 0 if page in [1, 2] else page
	section = title
	interior.select(section)
	%Section.add_theme_color_override("font_color", Art.hue(section))
	%OptionAHeader.queue_redraw()
	%OptionAFooter.queue_redraw()
	show_account = account
	for b: Button in %Nav.get_children():
		b.queue_redraw()
	_layout()

func _active(b: Button) -> bool:
	return b.name == StringName("OptionANav%d" % selected)

func _layout() -> void:
	var compact := size.x < 900 or size.y < 580
	var margin := roundi(clampf(size.x * 0.038, 12, 72))
	var height := 56 if compact else 74
	for bar: MarginContainer in [%OptionAHeader, %OptionAFooter]:
		bar.custom_minimum_size.y = height
		bar.add_theme_constant_override("margin_left", margin)
		bar.add_theme_constant_override("margin_right", margin)
		bar.queue_redraw()
	%Seal.custom_minimum_size = Vector2.ONE * (39 if compact else 54)
	%Brand.text = "ARCANA" if size.x < 560 else "ARCANA ARENA"
	%Brand.add_theme_font_size_override("font_size", 23 if compact else 32)
	%Section.text = "  ·  " + section
	%Section.visible = size.x >= 1120 and section != "Inicio"
	%AccountMark.visible = show_account and size.x >= 580
	%OptionAAccountSummary.visible = show_account
	%OptionAAccountSummary.add_theme_font_size_override("font_size", 14 if compact else 17)
	_size_account()
	%OptionANav4.get_node("Group/Caption").text = "Equipo" if compact else "Inventario"
	for b: Button in %Nav.get_children():
		var group := b.get_node("Group") as HBoxContainer
		group.add_theme_constant_override("separation", 6 if compact else 11)
		var caption := group.get_node("Caption") as Label
		caption.add_theme_font_size_override("font_size", 14 if compact else 19)
		caption.visible = size.x >= 490
		var glyph := group.get_node("Glyph") as TextureRect
		glyph.visible = size.x >= 600 or not caption.visible
		glyph.custom_minimum_size.x = 21 if compact else 28
		b.tooltip_text = "" if caption.visible else b.accessibility_name

func set_account(summary: String) -> void:
	if %OptionAAccountSummary.text != summary:
		%OptionAAccountSummary.text = summary
		_size_account()

func _size_account() -> void:
	var account: Label = %OptionAAccountSummary
	var length := account.get_theme_font("font").get_string_size(account.text,
		HORIZONTAL_ALIGNMENT_LEFT, -1, account.get_theme_font_size("font_size")).x
	var limit := maxi(140, mini(450, int(size.x * 0.42)))
	account.custom_minimum_size = Vector2(clampi(ceili(length) + 2, 140, limit), 40)

func _bar(bar: Control, top: bool) -> void:
	var s := bar.size
	var y := s.y - 1.0 if top else 0.0
	var tint := Color("17182f") if section == "Inicio" else Color("17132e").lerp(Art.hue(section), 0.095)
	Style.fade(bar, Rect2(Vector2.ZERO, s), tint, Style.INK, true)
	Style.fade(bar, Rect2(0, y, s.x / 2, 1), Color("684f42"), Style.GOLD)
	Style.fade(bar, Rect2(s.x / 2, y, s.x / 2, 1), Style.GOLD, Color("684f42"))

func _tab(b: Button) -> void:
	var s := b.size
	if b.get_index() > 0:
		b.draw_line(Vector2(0, s.y * 0.29), Vector2(0, s.y * 0.71), Color("524958"))
	var active := _active(b)
	b.get_node("Group").modulate = Style.GOLD if active or b.is_hovered() or b.has_focus() else Color("dde0ef")
	if active or b.is_hovered() or b.has_focus():
		var tint := Style.GOLD if active else Color("a6c5ff")
		Style.fade(b, Rect2(Vector2.ZERO, s), Color(tint, 0.28 if b.button_pressed else 0.14), Color(tint, 0), true)
		b.draw_rect(Rect2(s.x * 0.09, 0, s.x * 0.82, 3), tint)
		if b.has_focus():
			b.draw_rect(Rect2(Vector2.ONE * 3, s - Vector2.ONE * 6), tint, false, 2)

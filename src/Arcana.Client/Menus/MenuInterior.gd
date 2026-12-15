extends Node
## Se instala únicamente en el contenido de una pantalla de interfaz.
## El controlador C# conserva las medidas, los datos y las acciones.
const Art = preload("res://Menus/MenuArt.gd")
const Style = preload("res://Menus/Skin.gd")
const Sparks = preload("res://Menus/SpellDust.gd")
const VANILLA_GOLD = Color("f1cd83")
var dust: Sparks
var _host: Control
var _section := ""
var _accent := Style.GOLD
var _back: Control
var _settings_panels: Array[PanelContainer] = []

func attach(host: Control, section: String, back: Control, feedback_root: Control = null) -> void:
	_host = host
	_back = back
	name = "MenuInterior"
	host.add_child(self)
	if _back:
		_back.draw.connect(_sky)
	dust = Sparks.new()
	dust.feedback_root = feedback_root
	host.add_child(dust)
	if back == host:
		host.move_child(dust, 0)
	else:
		host.move_child(dust, 1 if host.get_child(0) is ColorRect else 0)
	select(section)
	# Dejar terminar Build(), que reubica controles y asigna sus márgenes.
	_mount.call_deferred()

func _sky() -> void:
	Art.panorama(_back, _section)

func select(section: String) -> void:
	if _section == section:
		return
	_section = section
	# El formulario es común a ambos modos. Los marcos siguen la sección activa.
	_accent = Color("bcacdc") if section in ["Inicio", "PvP", "Contra la IA"] else Art.hue(section)
	for panel in _settings_panels:
		if is_instance_valid(panel):
			_tint_settings(panel)
	dust.accent = Art.hue(section)
	if _back:
		_back.queue_redraw()

func _mount() -> void:
	if not is_inside_tree():
		return
	_host.child_entered_tree.connect(_queue_child)
	for child in _host.get_children():
		_visit(child)

func _queue_child(child: Node) -> void:
	if child is Control:
		_visit.call_deferred(child)

func _visit(node: Node) -> void:
	if not is_instance_valid(node) or not node is Control or node == dust or \
			node.is_queued_for_deletion() or not _host.is_ancestor_of(node):
		return
	var c := node as Control
	if c.name == &"Home":
		for b: Button in c.find_children("*", "Button", true, false):
			dust.bind_button(b)
		return
	if c.has_meta(&"_arcana_skin"):
		return
	c.set_meta(&"_arcana_skin", true)
	if c is BaseButton:
		dust.bind_button(c)
		if c is Button and not c is CheckBox and not c is CheckButton:
			_button(c)
		return
	if c is LineEdit:
		_field(c)
		return
	if c is ProgressBar:
		_box(c, "background", Color("0d0b20"), _accent.darkened(0.52))
		_box(c, "fill", _accent.darkened(0.15), Style.GOLD)
		return
	if c is HSlider:
		_box(c, "slider", Color("14122c"), _accent.darkened(0.47))
		for key in ["grabber_area", "grabber_area_highlight"]:
			_box(c, key, _accent, Style.GOLD)
		return
	if c.theme_type_variation == &"Label":
		_label(c)
		return
	if c is Label or c is RichTextLabel or c is TextureRect or c is ColorRect:
		return
	if c is PanelContainer:
		_panel(c)
	elif c is TabContainer:
		_box(c, "panel", Color("0d1026ab"), _accent.darkened(0.5))
		_box(c, "tab_selected", Color("15334b"), _accent)
		_box(c, "tab_unselected", Color("18182e"), _accent.darkened(0.52))
	elif c is ScrollContainer:
		_scroll(c.get_v_scroll_bar())
		_scroll(c.get_h_scroll_bar())
		if c.name == &"RoomListScroll" and c.get_child_count() > 0:
			var rows := c.get_child(0)
			rows.child_order_changed.connect(c.queue_redraw)
			c.draw.connect(Art.empty_rooms.bind(c, rows))
	# También reciben estilo las tarjetas que se generan tras cargar una cuenta,
	# cambiar de pestaña o filtrar resultados. No se recorre el árbol en cada frame.
	c.child_entered_tree.connect(_queue_child)
	for child in c.get_children():
		_visit(child)

func _box(control: Control, state: String, fill: Color, stroke: Color) -> void:
	var source := control.get_theme_stylebox(state)
	if not source is StyleBoxFlat:
		return
	var style := source.duplicate() as StyleBoxFlat
	style.bg_color = fill
	style.border_color = stroke
	if state == "panel" and (control is TabContainer or
			(control is PanelContainer and control.get_meta(&"plain_surface", false))):
		style.set_border_width_all(0)
	style.set_corner_radius_all(mini(7, style.corner_radius_top_left))
	control.add_theme_stylebox_override(state, style)

func _label(c: Control) -> void:
	var px := c.get_theme_font_size("font_size")
	var color := c.get_theme_color("font_color")
	# Las etiquetas semánticas conservan sus afinidades y los importes su color.
	if px >= 18 and color.is_equal_approx(VANILLA_GOLD) and not c.has_theme_stylebox_override("normal"):
		c.add_theme_font_override("font", Style.DISPLAY)
		c.add_theme_color_override("font_color", Style.GOLD)
		if px >= 21:
			c.add_theme_font_size_override("font_size", px + (4 if _host.size.x >= 940 else 2))
	elif color.is_equal_approx(Color("b0bfd4")):
		c.add_theme_color_override("font_color", Color("cfcee2"))

func _field(c: LineEdit) -> void:
	_box(c, "normal", Color("090c21f5"), Color("655876").lerp(_accent, 0.18))
	_box(c, "focus", Color("141531"), Style.GOLD)
	c.add_theme_color_override("caret_color", Style.GOLD)
	c.add_theme_color_override("font_placeholder_color", Color("bfbed2"))
	c.add_theme_color_override("selection_color", Color(_accent, 0.36))

func _scroll(bar: ScrollBar) -> void:
	_box(bar, "scroll", Color("0c0d23c7"), Color("39324e"))
	_box(bar, "grabber", _accent.darkened(0.31), _accent.darkened(0.14))
	_box(bar, "grabber_highlight", _accent, Style.GOLD)
	_box(bar, "grabber_pressed", Style.GOLD, Style.GOLD)

func _panel(c: PanelContainer) -> void:
	var key := String(c.name)
	if Art.TOPICS.has(key):
		for child in c.get_children():
			if child is MarginContainer:
				child.add_theme_constant_override("margin_left", 80)
		return
	var old := c.get_theme_stylebox("panel") as StyleBoxFlat
	if not old:
		return
	var outer := c.name in [&"OptionAFullWidthPanel", &"GoogleAccountCard", &"WaitingRoomPanel",
			&"ReleaseUpdateCard", &"PersonalDamageCard"] or \
			c.get_parent() is MarginContainer or c.get_parent() is CenterContainer
	var edge := _accent
	# Conservar colores de equipos, afinidad elemental, calidad y ofertas.
	var marked := key.begins_with("ShopOffer_") or key.begins_with("ShopProduct_") or \
			key.begins_with("EquipmentCard_") or (key.begins_with("Waiting") and not outer) or old.border_width_bottom > 1
	if marked:
		edge = old.border_color
	if key in ["EquipmentAvatarPane", "EquipmentItemsPane", "ShopHero"] or key.begins_with("WaitingPlayer"):
		outer = false
		marked = false
	c.set_meta(&"plain_surface", not marked or outer)
	var tint := Color("17132c").lerp(edge, 0.067)
	var fill := Color("0a0a20bf") if outer else Color(tint, 0.88)
	if c.name == &"EquipmentAvatarPane":
		fill = Color("1e123599")
	if c.name == &"EquipmentItemsPane":
		fill = Color("100f26b0")
	if c.name == &"ShopHero":
		fill = Color("16122ac7")
	_box(c, "panel", fill, edge if marked or outer else Color(edge, 0.46))
	if outer or c.name == &"EquipmentAvatarPane":
		c.draw.connect(_ornament.bind(c, outer, edge))
		c.queue_redraw()
	if c.name == &"OptionAFullWidthPanel" or c.get_parent().name == &"OptionASettingsColumns":
		_settings_panels.append(c)
		_tint_settings(c)
		if c.get_parent().name == &"OptionASettingsColumns" and c.get_index() == 0:
			var column := c.get_child(0) as VBoxContainer
			var scroll := c.find_parent("LauncherSettingsScroll") as ScrollContainer
			column.sort_children.connect(c.queue_redraw)
			if scroll:
				scroll.resized.connect(c.queue_redraw)
			c.draw.connect(_training_art.bind(c, column, scroll))

func _tint_settings(c: PanelContainer) -> void:
	var tint := Art.hue(_section)
	var frame := c.name == &"OptionAFullWidthPanel"
	_box(c, "panel", Color("0a0a2087") if frame else Color("100f25a8"), Color(tint, 0.88 if frame else 0.45))
	c.queue_redraw()

func _training_art(c: Control, column: VBoxContainer, scroll: ScrollContainer) -> void:
	var top := 0.0
	for child: Control in column.get_children():
		if child.visible:
			top = maxf(top, column.position.y + child.position.y + child.size.y)
	var bottom := c.size.y
	if scroll:
		# La altura del formulario incluye campos que quedan bajo la zona visible.
		# Medir el hueco inicial sin desplazar el dibujo al hacer scroll.
		bottom = minf(bottom, scroll.get_global_rect().end.y - c.global_position.y - scroll.scroll_vertical)
	var available := bottom - top - 26
	if available > 86:
		Art.wizards(c, Vector2(c.size.x / 2, top + 12 + available / 2),
			minf(available, c.size.x * 0.56), _section == "PvP")

func _ornament(c: PanelContainer, outer: bool, edge: Color) -> void:
	Art.panel(c, outer, Art.hue(_section) if c in _settings_panels else edge)

func _button(b: Button) -> void:
	var old := b.get_theme_stylebox("normal") as StyleBoxFlat
	if not old:
		return
	var topic := String(b.get_parent().name)
	if not Art.TOPICS.has(topic):
		topic = ""
	var key := String(b.name)
	if key.begins_with("EquipmentEquip_"):
		# La columna de iconos comparte el ancho de la leyenda «Desequipar».
		var column := b.get_parent() as VBoxContainer
		if column and column.get_child_count() > 1:
			var caption := column.get_child(1) as Control
			var font := caption.get_theme_font("font")
			var size := caption.get_theme_font_size("font_size")
			var width := font.get_string_size(str(caption.get(&"Text")), HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
			column.custom_minimum_size.x = ceilf(width) + 6
	# Los objetos, las pestañas seleccionadas y las ofertas gestionan su estado
	# desde C#. El estilo de su borde transmite información de juego.
	if key.begins_with("EquipmentSlot") or key.begins_with("ShopProductBuy_") or \
			key.begins_with("ShopArea") or key.begins_with("EquipmentItem_"):
		return
	var gilded := old.bg_color.is_equal_approx(Color("a6874e"))
	var edge := _accent
	if not topic.is_empty():
		edge = Art.TOPICS[topic][1]
	var normal := Color("19182f").lerp(edge, 0.072)
	if b is OptionButton:
		normal = Color("101127")
	var hover := normal.lerp(edge, 0.2)
	if gilded:
		normal = Color("f2c16f")
		hover = Color("ffe1a0")
		for prop in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"]:
			b.add_theme_color_override(prop, Color("20152c"))
	_box(b, "normal", normal, Style.GOLD if gilded else Color(edge, 0.53))
	_box(b, "hover", hover, Style.GOLD)
	_box(b, "pressed", normal.darkened(0.1) if gilded else normal.lerp(edge, 0.28), Style.GOLD)
	_box(b, "disabled", Color("14132abd"), Color("4a435b"))
	if not topic.is_empty():
		b.draw.connect(Art.topic_icon.bind(b, topic))
	b.queue_redraw()

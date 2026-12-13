extends SceneTree
## Prueba de la presentación nativa. Los clics comprueban señales, sin activar servicios del cliente.

const FRAME = preload("res://Menus/MenuFrame.tscn")
const HOME = preload("res://Menus/Home.tscn")
const SIZES = [Vector2i(640, 450), Vector2i(720, 540), Vector2i(800, 600), Vector2i(900, 580),
	Vector2i(960, 450), Vector2i(1024, 640), Vector2i(1280, 720), Vector2i(1440, 900),
	Vector2i(1600, 720), Vector2i(1600, 900), Vector2i(1920, 1080), Vector2i(2560, 1440)]
const CAPTURES = [Vector2i(640, 450), Vector2i(1440, 900), Vector2i(1600, 720)]
const NAV = ["OptionANav0", "OptionANav4", "OptionANav7", "OptionANav5", "OptionANav6"]
const CARDS = ["HomePvp", "HomeAi", "HomeProfile", "HomeHelp"]
var frame: Control
var home: Control
var pressed: Array[String] = []
var failed := false
var clicks := 0

func _initialize() -> void:
	_run.call_deferred()

func _check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error("%s / %s" % [root.size, message])

func _settle() -> void:
	for i in 5:
		await process_frame
	await RenderingServer.frame_post_draw

func _button(id: String) -> Button:
	return (frame if id in NAV else home).get_node("%" + id)

func _test_bounds() -> void:
	var screen := Rect2(Vector2.ZERO, Vector2(root.size)).grow(1)
	var host: Rect2 = frame.get_node("%ResponsiveContentHost").get_global_rect()
	var header: Rect2 = frame.get_node("%OptionAHeader").get_global_rect()
	var footer: Rect2 = frame.get_node("%OptionAFooter").get_global_rect()
	var account: Label = frame.get_node("%OptionAAccountSummary")
	_check(screen.encloses(header) and screen.encloses(footer) and screen.encloses(host) and
		not host.intersects(footer) and not host.intersects(header), "Las barras invaden el contenido")
	_check(header.encloses(account.get_global_rect()) and account.size.x >= 140, "Cuenta fuera de la cabecera")
	var occupied: Array[Rect2] = []
	for id in NAV + CARDS + ["TutorialMode"]:
		var button := _button(id)
		if not button.is_visible_in_tree():
			continue
		var rect := button.get_global_rect()
		var zone: Rect2 = footer if id in NAV else host
		_check(zone.grow(1).encloses(rect) and rect.size.x >= 44 and rect.size.y >= 44, id + " fuera de área " + str(rect))
		for other in occupied:
			_check(not other.intersects(rect), "Solapamiento en " + id)
		occupied.append(rect)
		for label: Label in button.find_children("*", "Label", true, false):
			if label.is_visible_in_tree():
				_check(rect.grow(1).encloses(label.get_global_rect()) and
					label.get_minimum_size().x <= label.size.x + 1, id + " recorta " + label.text)
	_check(not home.get_node("%HomeScroll").get_v_scroll_bar().visible, "Inicio exige desplazamiento")

func _click(id: String) -> void:
	var button := _button(id)
	pressed.clear()
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		event.position = button.get_global_rect().get_center()
		event.global_position = event.position
		root.push_input(event, true)
	await process_frame
	_check(pressed == [id], "Pulsación " + id + " recibida por " + str(pressed))
	clicks += 1

func _save(out: String, size: Vector2i, suffix := "") -> void:
	var image := root.get_texture().get_image()
	var name := "Arcana-Arena-%dx%d%s.png" % [size.x, size.y, suffix]
	_check(image.get_size() == size and image.save_png(out.path_join(name)) == OK, "Captura " + name)
	print("CAPTURE ", name)

func _run() -> void:
	if DisplayServer.get_name() == "headless" or OS.get_cmdline_user_args().size() != 1:
		push_error("La captura requiere una pantalla y un directorio de salida")
		quit(1)
		return
	var out := OS.get_cmdline_user_args()[0]
	frame = FRAME.instantiate()
	root.add_child(frame)
	home = HOME.instantiate()
	frame.get_node("%ResponsiveContentHost").add_child(home)
	frame.call("select_page", 0, "Inicio", true)
	for id in NAV + CARDS + ["TutorialMode"]:
		_button(id).pressed.connect(pressed.append.bind(id))
	for size: Vector2i in SIZES:
		root.content_scale_size = size
		root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_EXPAND
		root.size = size
		root.gui_release_focus()
		Input.warp_mouse(Vector2(2, 2))
		frame.call("set_account", "Mago invitado · Sin Google")
		home.call("set_modes", true, true)
		_button("HomeProfile").call("set_wizard", 0)
		_button("TutorialMode").visible = true
		await _settle()
		_check(_button("TutorialMode").is_visible_in_tree() and _button("TutorialMode").size.y >= 48,
			"Tutorial oculto o demasiado pequeño")
		_test_bounds()
		_check(home.get_node("%OptionAHomeCards").columns == 2, "Se perdió la cuadrícula 2 × 2")
		if size in CAPTURES:
			_save(out, size)
		for id in NAV + CARDS + ["TutorialMode"]:
			await _click(id)
		_button("TutorialMode").visible = false
		frame.call("set_account", "Nombre de prueba largo · Google sin perfil")
		for mask in 3:
			var online := bool(mask & 1)
			var local := bool(mask & 2)
			home.call("set_modes", online, local)
			await _settle()
			_check(_button("HomePvp").is_visible_in_tree() == online and
				_button("HomeAi").is_visible_in_tree() == local and
				_button("HomeProfile").is_visible_in_tree() and _button("HomeHelp").is_visible_in_tree(),
				"Disponibilidad incorrecta")
			_test_bounds()
			if mask == 2 and size == Vector2i(1280, 720):
				frame.call("set_account", "Mago invitado · Sin Google")
				root.gui_release_focus()
				await _settle()
				_save(out, size, "-local")
		print("MENU ", size)
	for index in 5:
		_button("HomeProfile").call("set_wizard", index)
		await process_frame
	for id in [1, 2, 3, 4, 5, 7]:
		home.hide()
		frame.call("select_page", id, "Mi perfil" if id == 3 else "Inventario", id != 3)
		await _settle()
		_check(frame.get_node("%OptionAAccountSummary").visible == (id != 3), "Estado de la cuenta")
		_check(not _button("HomeProfile").is_visible_in_tree(), "Inicio tapa otra pantalla")
		await _click("OptionANav0")
	if not failed:
		print("MENU_OK ", SIZES.size(), " tamaños, 4 combinaciones de modos, ", clicks, " pulsaciones")
	quit(1 if failed else 0)

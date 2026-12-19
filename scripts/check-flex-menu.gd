extends SceneTree
## Prueba de la presentación nativa. Los clics comprueban señales, sin activar servicios del cliente.

const Overlays = preload("res://Menus/MenuOverlays.gd")
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const FRAME = preload("res://Menus/MenuFrame.tscn")
const HOME = preload("res://Menus/Home.tscn")
const SIZES = [Vector2i(640, 450), Vector2i(720, 540), Vector2i(800, 600), Vector2i(900, 580),
	Vector2i(960, 450), Vector2i(1024, 640), Vector2i(1280, 720), Vector2i(1440, 900),
	Vector2i(1600, 720), Vector2i(1600, 900), Vector2i(1920, 1080), Vector2i(2560, 1440)]
const CAPTURES = [Vector2i(640, 450), Vector2i(1280, 720), Vector2i(1440, 900), Vector2i(1600, 720)]
const NAV = ["OptionANav0", "OptionANav4", "OptionANav7", "OptionANav5", "OptionANav6"]
const CARDS = ["HomePvp", "HomeAi", "HomeSurvival", "HomeProfile"]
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
	if DisplayServer.get_name() != "headless":
		await RenderingServer.frame_post_draw

func _button(id: String) -> Button:
	return (frame if id in NAV else home).get_node("%" + id)

func _test_particles() -> void:
	var dust := frame.get_node("%ResponsiveContentHost/SpellDust") as Control
	var feedback := frame.get_node("PressFeedback") as Node2D
	_check(dust.is_processing() and dust.mouse_filter == Control.MOUSE_FILTER_IGNORE,
		"El polvo no se anima o bloquea los botones")
	var start: float = dust.get("_time")
	await create_timer(0.15).timeout
	_check(dust.get("_time") > start, "Las partículas están inmóviles")
	var bursts: Array = dust.get("_bursts")
	var shop := _button("OptionANav7")
	shop.button_down.emit()
	_check(bursts.size() == 1, "La barra inferior debe generar un solo destello por pulsación")
	if bursts.size() == 1:
		var origin := feedback.to_global(Vector2(bursts[0].x, bursts[0].y))
		_check(shop.get_global_rect().has_point(origin), "Destello fuera de Tienda")
	for i in 6:
		_button("HomeSurvival").button_down.emit()
	_check(bursts.size() == 3, "Se perdió el límite de destellos simultáneos")
	# La caducidad depende del tiempo, incluso con pantallas de alta frecuencia.
	await create_timer(0.75).timeout
	for i in 12:
		if bursts.is_empty():
			break
		await process_frame
	_check(bursts.is_empty(), "Los destellos no caducan")
	_button("HomeProfile").button_down.emit()
	var overlay: Control = FRAME.instantiate()
	root.add_child(overlay)
	await _settle()
	var second := overlay.get_node("%ResponsiveContentHost/SpellDust") as Control
	_check(second.is_processing() and not dust.is_processing() and bursts.is_empty(),
		"La pantalla cubierta conserva efectos activos")
	overlay.hide()
	await _settle()
	_check(dust.is_processing() and not second.is_processing(), "Inicio no recupera sus partículas")
	overlay.queue_free()
	frame.hide()
	await _settle()
	_check(not dust.is_processing(), "Las partículas siguen activas con el menú oculto")
	frame.show()
	await _settle()
	_check(dust.is_processing(), "Las partículas no se reanudan al volver al menú")

func _test_restore() -> void:
	var scene := Node.new()
	root.add_child(scene)
	var observer := Overlays.new()
	scene.add_child(observer)
	var layer := CanvasLayer.new()
	scene.add_child(layer)
	var ui := Control.new()
	layer.add_child(ui)
	var old := Quality.level
	for level in [Quality.Level.LOW, Quality.Level.OFF, Quality.Level.AUTO]:
		Quality.level = level
		for key in ["PauseMenu", "MatchLootPanel", "GameLoadingScreen", "PlayerEquipmentPanel"]:
			var screen := Control.new()
			screen.name = key
			ui.add_child(screen)
			await _settle()
			var skin := screen.get_node_or_null("MenuInterior")
			observer.notification(Node.NOTIFICATION_APPLICATION_FOCUS_OUT)
			observer.notification(Node.NOTIFICATION_APPLICATION_RESUMED)
			observer.notification(Node.NOTIFICATION_APPLICATION_FOCUS_IN)
			await _settle()
			_check(skin != null and screen.get_node_or_null("MenuInterior") == skin and
				screen.find_children("MenuInterior*", "", false, false).size() == 1,
				"Se perdió o duplicó el diseño de " + key)
			screen.queue_free()
			await process_frame
	Quality.level = old
	scene.queue_free()
	await _settle()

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
	for id in NAV + CARDS:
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
	if out.is_empty():
		return
	var image := root.get_texture().get_image()
	var name := "Arcana-Arena-%dx%d%s.png" % [size.x, size.y, suffix]
	_check(image.get_size() == size and image.save_png(out.path_join(name)) == OK, "Captura " + name)
	print("CAPTURE ", name)

func _run() -> void:
	if DisplayServer.get_name() != "headless" and OS.get_cmdline_user_args().size() != 1:
		push_error("La captura requiere una pantalla y un directorio de salida")
		quit(1)
		return
	var out := "" if DisplayServer.get_name() == "headless" else OS.get_cmdline_user_args()[0]
	frame = FRAME.instantiate()
	root.add_child(frame)
	home = HOME.instantiate()
	frame.get_node("%ResponsiveContentHost").add_child(home)
	frame.call("select_page", 0, "Inicio", true)
	for id in NAV + CARDS:
		_button(id).pressed.connect(pressed.append.bind(id))
	for size: Vector2i in SIZES:
		root.content_scale_size = size
		root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_EXPAND
		root.size = size
		root.gui_release_focus()
		Input.warp_mouse(Vector2(2, 2))
		frame.call("set_account", "Invitado")
		home.call("set_modes", true, true)
		_button("HomeProfile").call("set_wizard", 0)
		await _settle()
		if size == SIZES[0]:
			await _test_particles()
			await _test_restore()
		_check(_button("HomeAi").is_visible_in_tree() and home.find_child("TutorialMode", true, false) == null,
			"Falta el acceso local contra IA o aparece un acceso ajeno")
		_test_bounds()
		_check(home.get_node("%OptionAHomeCards").columns in [2, 4], "Las cuatro tarjetas no se distribuyen en filas completas")
		if size in CAPTURES:
			_save(out, size)
		for id in NAV + CARDS:
			await _click(id)
		frame.call("set_account", "Nombre de prueba largo · Google sin perfil")
		for mask in 4:
			var online := bool(mask & 1)
			var survival := bool(mask & 2)
			home.call("set_modes", online, survival)
			await _settle()
			_check(_button("HomePvp").is_visible_in_tree() == online and
				_button("HomeProfile").is_visible_in_tree() and _button("HomeAi").is_visible_in_tree() and
				_button("HomeSurvival").is_visible_in_tree() == survival,
				"Disponibilidad incorrecta")
			_test_bounds()
			if mask == 1 and size == Vector2i(1280, 720):
				frame.call("set_account", "Invitado")
				root.gui_release_focus()
				await _settle()
				_save(out, size, "-online")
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

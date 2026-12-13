extends SceneTree
## Recorrido del cliente con sus escenas y ensamblados existentes.
## Requiere una pantalla y un directorio de capturas. Ver docs/MENU-FLEX.md.

const SIZE := Vector2i(1280, 720)
var output := OS.get_environment("CAPTURE_DIR")
var record := OS.get_environment("RECORD_MENUS") == "yes"
var frames := 0
var screens := 0
var failed := false

func _initialize() -> void:
	_run.call_deferred()

func _check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func _ticks(count: int, save := false) -> void:
	for i in count:
		await process_frame
		await RenderingServer.frame_post_draw
		if save and record:
			_save("motion/%05d.png" % frames)
			frames += 1

func _save(path: String) -> void:
	var shot := root.get_texture().get_image()
	_check(shot.get_size() == SIZE and shot.save_png(output.path_join(path)) == OK,
		"No se pudo guardar " + path)

func _active() -> Control:
	var layers := get_nodes_in_group("arcana_menu_particles")
	var running := layers.filter(func(node): return node.is_processing())
	_check(running.size() == 1, "Capas de partículas activas " + str(running.size()))
	return running.back() if running else null

func _capture(filename: String, section: String) -> void:
	await _ticks(6)
	var layer := _active()
	if not layer:
		quit(1)
		return
	var frame: Control = layer.get("feedback_root")
	_check(frame and frame.get("section") == section, "Pantalla inesperada en " + filename)
	var before: float = layer.get("_time")
	await _ticks(3)
	_check(layer.get("_time") > before, "Partículas detenidas en " + section)
	_save(filename + ".png")
	print("SCREEN ", filename)
	screens += 1
	if record:
		await _ticks(32, true)

func _click(id: String) -> void:
	var layer := _active()
	if not layer:
		quit(1)
		return
	var frame: Control = layer.get("feedback_root")
	var button := frame.find_child(id, true, false) as Button
	if not button or not button.is_visible_in_tree() or button.disabled:
		push_error("No se puede pulsar " + id)
		quit(1)
		return
	var pos := button.get_global_rect().get_center()
	Input.warp_mouse(pos)
	await _ticks(2)
	for down in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.pressed = down
		event.position = pos
		event.global_position = pos
		root.push_input(event, true)
		if down:
			_check(layer.get("_bursts").size() == 1, "Se esperaba un destello en " + id)
			await _ticks(5 if record else 1, true)
	Input.warp_mouse(Vector2(2, 2))
	await _ticks(5)

func _run() -> void:
	if DisplayServer.get_name() == "headless" or not output.is_absolute_path() or \
			DirAccess.make_dir_recursive_absolute(output.path_join("motion")) != OK:
		push_error("Se requiere una pantalla y CAPTURE_DIR con una ruta absoluta de salida")
		quit(1)
		return
	root.size = SIZE
	root.content_scale_size = SIZE
	root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_EXPAND
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	current_scene = main
	root.size = SIZE
	root.content_scale_size = SIZE
	Input.warp_mouse(Vector2(2, 2))
	await _ticks(7)
	var first := main.find_child("ResponsiveMenuShell", true, false)
	if not first:
		push_error("No aparece Inicio. Comprueba los ensamblados del cliente.")
		quit(1)
		return
	var launcher := first.get_parent().get_parent()
	await _capture("01-inicio", "Inicio")
	await _click("HomeAi")
	await _capture("02-entrenamiento", "Contra la IA")
	# Mostrar la configuración PvP local del cliente sin abrir una sala en el servidor.
	launcher.call("OpenMobileSmokePage", 1)
	await _capture("03-pvp", "PvP")
	await _click("OptionANav0")
	await _ticks(12, true)
	await _click("HomeProfile")
	await _capture("04-perfil", "Mi perfil")
	main.call("OpenTouchSettings")
	await _capture("05-controles", "Controles táctiles")
	await _click("TouchSettingsCancel")
	main.call("OpenBestiary")
	await _capture("06-bestiario", "Bestiario")
	await _click("OptionANav5")
	await _capture("07-ayuda", "Ayuda")
	await _click("OptionANav7")
	await _capture("08-tienda", "Tienda")
	await _click("OptionANav4")
	await _capture("09-inventario", "Inventario")
	await _click("OptionANav0")
	await _ticks(14, true)
	await _ticks(10)
	var last := _active()
	_check(last and first.is_ancestor_of(last), "Inicio no recupera los efectos")
	main.queue_free()
	await _ticks(4)
	print("MENU_TOUR ", screens, " pantallas, ", frames, " fotogramas")
	quit(1 if failed else 0)

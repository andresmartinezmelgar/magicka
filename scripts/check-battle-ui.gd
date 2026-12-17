extends SceneTree
## Recorrido del cliente real. Ejecutar con un perfil de prueba aislado,
## --preview-menu --mobile y, para guardar PNG, CAPTURE_DIR.
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const Air = preload("res://Biomes/Motes.gd")
const SMALL := Vector2i(640, 450)
const HD := Vector2i(1280, 720)
var main: Node
var hud: Control
var touch: Control
var output := OS.get_environment("CAPTURE_DIR")
var capture := not output.is_empty() and DisplayServer.get_name() != "headless"
var film := false
var frame := 0
var failed := false

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if not args.has("--preview-menu") or not args.has("--mobile"):
		printerr("Se requieren --preview-menu --mobile con un perfil temporal.")
		quit(2)
		return
	if capture:
		DirAccess.make_dir_recursive_absolute(output.path_join("motion"))
	_run.call_deferred()

func _check(ok: bool, label: String) -> bool:
	print("PASS " if ok else "FAIL ", label)
	failed = failed or not ok
	return ok

func _wait(n: int) -> void:
	for i in n:
		await process_frame
		if film:
			await RenderingServer.frame_post_draw
			_write("motion/%05d" % frame)
			frame += 1

func _write(key: String) -> void:
	var result := root.get_texture().get_image().save_png(output.path_join(key + ".png"))
	if result != OK:
		_check(false, "No se pudo guardar " + key)

func _shot(key: String) -> void:
	if capture:
		await RenderingServer.frame_post_draw
		_write(key)
		print("SHOT ", key)

func _size(s: Vector2i) -> void:
	root.size = s
	root.content_scale_size = s

func _play(survival: bool) -> bool:
	_size(SMALL)
	await _wait(4)
	main.call("StartPractice", "Arcana", 0, 3 if survival else 0, 0 if survival else 1, 0, 6 if survival else 0, 1, 0)
	for i in 520:
		await process_frame
		if main.get("_playing"):
			break
	if not _check(main.get("_playing"), "Inicio de partida local"):
		return false
	_size(HD)
	await _wait(8)
	hud = main.get("_hud")
	touch = main.get("_touch")
	var map := main.find_child("MapGeometry",true,false)
	if survival:
		_check(map != null and map.has_meta("landscape_ready") and map.has_node("BiomeMotes"),
			"Bioma preparado al entrar en Supervivencia")
	else:
		_check(map != null and not map.has_meta("landscape_ready") and not main.find_child("BiomeMotes",true,false),
			"Sin decoración de Supervivencia en el duelo")
	return _check(hud.has_node("BattleStyle") and touch.has_node("BattleStyle"), "Capas del HUD y los controles")

func _table(defense: Control) -> void:
	var processing := touch.is_processing_input()
	var color := touch.modulate
	hud.set("ScoreOpen", true)
	await _wait(5)
	var panel := hud.get_node("ScoreCenter/ScorePanel") as Control
	_check(panel.is_visible_in_tree() and root.get_visible_rect().grow(1).encloses(panel.get_global_rect()),
		"Clasificación dentro de %s" % root.content_scale_size)
	_check(not touch.is_processing_input() and touch.modulate.a == 0, "Los mandos no interceptan la tabla")
	if defense:
		_check(not defense.get_node("DefenseSummary").visible, "Resumen oculto durante la consulta")
	await _shot("02-clasificacion" if defense else "09-tabla-compacta")
	var close := panel.find_child("CloseMatchScore", true, false) as Button
	var exits := panel.find_children("*", "Button", true, false).filter(
		func(b: Button) -> bool: return b.is_visible_in_tree() and b.text == "Cerrar")
	_check(exits.size() == 1 and exits[0] == close, "Un solo cierre de la clasificación")
	if _check(close != null and close.is_visible_in_tree(), "Salida táctil de la tabla"):
		close.pressed.emit()
	else:
		hud.set("ScoreOpen", false)
	await _wait(4)
	_check(not hud.get("ScoreOpen") and touch.is_processing_input() == processing and touch.modulate == color,
		"Restauración de los controles")
	if defense:
		_check(defense.get_node("DefenseSummary").is_visible_in_tree(), "Resumen restaurado")

func _spells() -> void:
	var effects := hud.get_node("BattleStyle")
	_check(touch.get_node("BattleStyle").get("_gems").size() == 8, "Ocho elementos")
	film = capture and OS.get_environment("RECORD_HUD") == "yes"
	await _wait(10 if film else 2)
	for key in ["Water", "Cold", "Earth"]:
		var button := touch.find_child("TouchElement" + key, true, false) as Control
		var point := button.get_global_rect().get_center()
		_check(touch.call("Touch", 7, point, true, false), "Pulsación " + key)
		await _wait(5 if film else 2)
		touch.call("Touch", 7, point, false, false)
		await _wait(6 if film else 2)
	var move: Vector2 = touch.get("_moveCenter")
	touch.call("Touch", 6, move, true, false)
	touch.call("Drag", 6, move + Vector2(45, -38))
	await _wait(6)
	_check(Array(effects.get("_keys")) == ["Q", "R", "D"], "Tres elementos en el orden de entrada")
	await _shot("01-supervivencia")
	if film:
		for i in 24:
			touch.call("Drag", 6, move + Vector2.from_angle(-0.7 + 0.065 * i) * 55)
			await _wait(1)
	touch.call("Touch", 6, move, false, false)
	if film:
		var aim: Vector2 = touch.get("_aimCenter")
		touch.call("Touch", 8, aim, true, false)
		touch.call("Drag", 8, aim + Vector2(58, -34))
		await _wait(17)
		touch.call("Touch", 8, aim, false, false)
		await _wait(19)
	film = false

func _options() -> void:
	main.call("TogglePause")
	await _wait(6)
	var pause := main.find_child("PauseMenu", true, false)
	var settings := pause.find_child("PauseSettings", true, false) as Button
	if _check(settings != null and not settings.button_pressed, "Ajustes de pausa plegados"):
		settings.button_pressed = true
		await _wait(4)
	var select := pause.find_child("InterfaceParticles", true, false) as OptionButton
	if _check(select != null and select.is_visible_in_tree() and select.item_count == 4, "Cuatro niveles de partículas"):
		var scroll := select.get_parent()
		while scroll and not scroll is ScrollContainer:
			scroll = scroll.get_parent()
		if scroll:
			scroll.ensure_control_visible(select)
		await _wait(4)
		await _shot("06-pausa")
		var previous := select.selected
		var existed := FileAccess.file_exists(Quality.SAVE)
		var effects := hud.get_node("BattleStyle")
		var air := main.find_child("BiomeMotes",true,false) as MultiMeshInstance3D
		for index in [Quality.Level.HIGH, Quality.Level.LOW, Quality.Level.OFF]:
			select.select(index)
			select.item_selected.emit(index)
			var expected := Air.FULL if index == Quality.Level.HIGH else Air.LOW
			_check(air != null and air.visible == (index != Quality.Level.OFF) and
				(not air.visible or air.multimesh.visible_instance_count == expected), "Partículas del bioma %d" % index)
			var cfg := ConfigFile.new()
			_check(cfg.load(Quality.SAVE) == OK and cfg.get_value("interface", "particles") == index, "Preferencia %d" % index)
			for i in 10:
				effects.call("burst", select, Color.WHITE)
			_check(effects.get("_bursts").size() == [0,5,2,0][index], "Límite de efectos %d" % index)
		select.select(previous)
		select.item_selected.emit(previous)
		if not existed:
			DirAccess.remove_absolute(ProjectSettings.globalize_path(Quality.SAVE))
	main.call("OpenRelics")
	await _wait(5)
	await _shot("07-reliquias")
	main.call("CloseRelics")
	main.call("TogglePause")
	await _wait(4)

func _feedback(defense: Control) -> void:
	# Pruebas sobre las barras de presentación después de todas las capturas.
	# Ningún cambio se envía al jugador ni a la simulación.
	var renderer: Node = defense.get_node("BattleStyle").get("_renderer")
	_check(renderer != null and renderer.get("DefenseMinionVisualCount") is int, "Lectura del número de enemigos visibles")
	var effects := hud.get_node("BattleStyle")
	var hp: ProgressBar = effects.get("health")
	var shield: ProgressBar = effects.get("shield")
	var initial := Vector2(hp.value, shield.value)
	var previous := Quality.level
	Quality.level = Quality.Level.AUTO
	Quality.observe_enemies(12)
	_check(Quality.reduced() and Quality._busy_until > Time.get_ticks_msec(), "Reducción por oleada")
	Quality.level = Quality.Level.HIGH
	effects.call("quality_changed")
	hp.value = hp.max_value * 0.2
	_check(effects.get("_critical") and effects.get("_trail") > hp.ratio, "Aviso crítico y rastro de daño")
	hp.value = hp.max_value
	var flashes: Array = effects.get("_bursts")
	_check(not effects.get("_critical") and not flashes.is_empty() and flashes.back().ink.g > flashes.back().ink.r, "Curación")
	shield.value = 0
	shield.value = shield.max_value
	_check(not flashes.is_empty() and flashes.back().node == shield, "Activación del escudo")
	hp.value = initial.x
	shield.value = initial.y
	Quality.level = previous
	effects.call("quality_changed")

func _survival() -> void:
	var defense := main.find_child("DefensePanel", true, false) as Control
	if not _check(defense != null and defense.has_node("BattleStyle"), "Supervivencia"):
		return
	var pieces: Array = defense.get_node("BattleStyle").get("_items")
	var clock := hud.find_child("HudTopScore", true, false) as Control
	var left := 0
	var right := 0
	for b: Control in pieces:
		var rect := b.get_global_rect()
		if rect.end.x <= clock.get_global_rect().position.x + 1:
			left += 1
		if rect.position.x >= clock.get_global_rect().end.x - 1:
			right += 1
	_check(left == 3 and right == 3, "Tres piezas a cada lado del reloj")
	await _spells()
	await _table(defense)
	hud.set("ScoreOpen", true)
	await _wait(3)
	hud.find_child("PersonalDamageButton", true, false).pressed.emit()
	await _wait(6)
	_check(main.find_child("PersonalDamagePanel", true, false) != null, "Informe de daño")
	await _shot("03-estadisticas")
	main.call("NavigateBack")
	await _wait(4)
	defense.call("OpenShop")
	await _wait(6)
	await _shot("04-tienda")
	defense.call("ShowSection", 2, 0)
	await _wait(6)
	var powers: Array = defense.get_node("BattleStyle").get("_powers")
	_check(powers.any(func(b): return b.is_visible_in_tree() and b.has_meta("power_rank")), "Progreso de los poderes")
	await _shot("05-poderes")
	defense.call("CloseShop")
	await _wait(4)
	await _options()
	_feedback(defense)

func _run() -> void:
	root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_EXPAND
	_size(HD)
	main = load("res://Main.tscn").instantiate()
	root.add_child(main)
	current_scene = main
	await _wait(7)
	var profile := main.find_child("HomeProfile", true, false) as Button
	if _check(profile != null, "Acceso al perfil"):
		profile.pressed.emit()
		await _wait(6)
		var account := main.find_child("AccountProfilePanel", true, false)
		_check(account != null and account.find_child("InterfaceParticles", true, false) != null, "Preferencias en Mi perfil")
		main.call("NavigateBack")
		await _wait(4)
	if await _play(true):
		await _survival()
		main.call("ReturnToLauncher", "")
		await _wait(7)
		if await _play(false):
			await _shot("08-duelo")
			_size(SMALL)
			await _wait(5)
			await _table(null)
			main.call("ReturnToLauncher", "")
			await _wait(5)
	main.queue_free()
	await _wait(3)
	print("HUD_FAILED" if failed else "HUD_OK", " frames=", frame)
	quit(1 if failed else 0)

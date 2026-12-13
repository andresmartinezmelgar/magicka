extends RefCounted
## Preferencia gráfica local y compartida entre pausa, perfil y partida.
enum Level { AUTO, HIGH, LOW, OFF }
const SAVE := "user://arcana-visual.cfg"
const SELECTORS := &"arcana_particle_selectors"
static var level := Level.AUTO
static var _loaded := false
static var _busy_until := 0

static func observe_enemies(visible_count: int) -> void:
	# La pausa breve evita oscilar cuando un enemigo cruza el borde de la cámara.
	if visible_count >= 12:
		_busy_until = Time.get_ticks_msec() + 750

static func load_once() -> void:
	if _loaded:
		return
	_loaded = true
	var cfg := ConfigFile.new()
	if cfg.load(SAVE) == OK:
		var value = cfg.get_value("interface", "particles")
		if value is int and value >= Level.AUTO and value <= Level.OFF:
			level = value

static func reduced() -> bool:
	return level == Level.LOW or (level == Level.AUTO and (Engine.get_frames_per_second() < 45 or Time.get_ticks_msec() < _busy_until))

static func mount(menu: Control) -> void:
	var sound := menu.find_child("AudioSettings", true, false) as VBoxContainer
	if not sound or sound.has_node("InterfaceParticles"):
		return
	load_once()
	var label := Label.new()
	label.text = "Partículas de la interfaz"
	label.add_theme_font_size_override("font_size", 16)
	label.add_theme_color_override("font_color", Color("ffdb91"))
	sound.add_child(label)
	var select := OptionButton.new()
	select.name = "InterfaceParticles"
	select.custom_minimum_size = Vector2(0, 48)
	select.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	select.fit_to_longest_item = false
	select.add_theme_font_size_override("font_size", 17)
	for option in ["Automáticas", "Altas", "Reducidas", "Desactivadas"]:
		select.add_item(option)
	select.select(level)
	select.tooltip_text = "Se guarda en este dispositivo. El modo automático reduce las partículas si baja la fluidez."
	sound.add_child(select)
	select.add_to_group(SELECTORS)
	select.item_selected.connect(_change.bind(select))

static func _change(index: int, select: OptionButton) -> void:
	var cfg := ConfigFile.new()
	cfg.set_value("interface", "particles", index)
	if cfg.save(SAVE) != OK:
		select.select(level)
		if select.has_node("../ParticleSaveError"):
			select.get_node("../ParticleSaveError").show()
		else:
			_warn(select)
		return
	if select.has_node("../ParticleSaveError"):
		select.get_node("../ParticleSaveError").hide()
	level = index
	var tree := select.get_tree()
	tree.call_group(SELECTORS, &"select", index)
	tree.call_group(&"arcana_menu_particles", &"_select_front")
	tree.call_group(&"arcana_battle_effects", &"quality_changed")

static func _warn(select: OptionButton) -> void:
	var error := Label.new()
	error.name = "ParticleSaveError"
	error.text = "No se pudo guardar la calidad de partículas."
	error.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	select.get_parent().add_child(error)

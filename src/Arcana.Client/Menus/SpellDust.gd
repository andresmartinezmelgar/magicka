extends Control
## Capa de dibujo exclusiva de la interfaz. No crea nodos por partícula.
const Style = preload("res://Menus/Skin.gd")
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const GROUP := &"arcana_menu_particles"
const STEP := 1.0 / 30.0
const MAX_MOTES := 62
const LIFETIME := 0.62
var accent := Style.GOLD
var feedback_root: Control
var _speed := PackedFloat32Array()
var _seed := PackedVector2Array()
var _glow: GradientTexture2D
var _flashes := Node2D.new()
var _dirty_time := 0.0
var _time := 0.0
var _bursts: Array[Vector3] = []
var _active := false
var _suspended := false

func _ready() -> void:
	Quality.load_once()
	name = "SpellDust"
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	focus_mode = Control.FOCUS_NONE
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	# El pie está fuera del recorte de contenido. Los destellos se dibujan
	# en el marco completo, sin controles que intercepten las pulsaciones.
	_flashes.name = "PressFeedback"
	_flashes.z_index = 1
	(feedback_root if feedback_root else self).add_child(_flashes)
	_flashes.draw.connect(_draw_flashes)
	# Una textura radial pequeña, compartida por el polvo y los destellos.
	var gradient := Gradient.new()
	gradient.offsets = PackedFloat32Array([0.0, 0.10, 0.24, 0.52, 1.0])
	gradient.colors = PackedColorArray([Color.WHITE, Color.WHITE, Color(1,1,1,0.42),
		Color(1,1,1,0.12), Color.TRANSPARENT])
	_glow = GradientTexture2D.new()
	_glow.gradient = gradient
	_glow.width = 48
	_glow.height = 48
	_glow.fill = GradientTexture2D.FILL_RADIAL
	_glow.fill_from = Vector2(0.5, 0.5)
	_glow.fill_to = Vector2(1, 0.5)
	var random := RandomNumberGenerator.new()
	random.seed = 721
	for i in MAX_MOTES:
		_seed.append(Vector2(random.randf(), random.randf()))
		_speed.append(random.randf_range(0.6, 1.55))
	set_process(false)
	add_to_group(GROUP)
	get_parent().visibility_changed.connect(_refresh)
	get_parent().tree_exiting.connect(_refresh)
	_refresh()

func _exit_tree() -> void:
	# La pantalla anterior puede seguir instanciada debajo de la actual.
	remove_from_group(GROUP)
	_refresh()

func _refresh() -> void:
	if is_inside_tree():
		get_tree().call_group_flags(SceneTree.GROUP_CALL_DEFERRED | SceneTree.GROUP_CALL_UNIQUE,
			GROUP, &"_select_front")

func _layer(item: CanvasItem) -> int:
	var layer := item.get_canvas_layer_node()
	return layer.layer if layer else 0

func _select_front() -> void:
	var front: Node
	for field in get_tree().get_nodes_in_group(GROUP):
		if field.get_parent().is_visible_in_tree() and not field.is_queued_for_deletion():
			if not front or _layer(field) >= _layer(front):
				front = field
	_active = front == self and Quality.level != Quality.Level.OFF
	visible = _active
	if not _active:
		_bursts.clear()
		_flashes.queue_redraw()
	set_process(_active and not _suspended)
	queue_redraw()

func _notification(what: int) -> void:
	if what in [NOTIFICATION_APPLICATION_PAUSED, NOTIFICATION_APPLICATION_FOCUS_OUT]:
		_suspended = true
		set_process(false)
	elif what in [NOTIFICATION_APPLICATION_RESUMED, NOTIFICATION_APPLICATION_FOCUS_IN]:
		_suspended = false
		set_process(_active)

func bind_button(b: BaseButton) -> void:
	var start := _on_press.bind(b)
	if not b.button_down.is_connected(start):
		b.button_down.connect(start)

func _on_press(b: BaseButton) -> void:
	if not _active or _suspended or not b.is_visible_in_tree():
		return
	var pointer := b.get_local_mouse_position()
	if not Rect2(Vector2.ZERO, b.size).has_point(pointer):
		pointer = Vector2(b.size.x * 0.8, b.size.y * 0.5)
	var p := _flashes.get_global_transform().affine_inverse() * b.get_global_transform() * pointer
	if _bursts.size() >= 3:
		_bursts.pop_front()
	_bursts.append(Vector3(p.x, p.y, _time))
	_flashes.queue_redraw()

func _process(delta: float) -> void:
	_dirty_time += delta
	if _dirty_time < STEP * (1.5 if Quality.reduced() else 1.0):
		return
	_time += minf(_dirty_time, 0.1)
	_dirty_time = 0.0
	if feedback_root or not _bursts.is_empty():
		_flashes.queue_redraw()
	while not _bursts.is_empty() and _time - _bursts[0].z >= LIFETIME:
		_bursts.pop_front()
	queue_redraw()

func _spark(canvas: CanvasItem, p: Vector2, radius: float, tint: Color, star: bool) -> void:
	var r := Vector2.ONE * radius
	canvas.draw_texture_rect(_glow, Rect2(p - r, 2 * r), false, tint)
	if star:
		Style.star(canvas, p, radius * 0.47, tint.lightened(0.43))

func _draw() -> void:
	if not _active or not _glow or size.x < 1 or size.y < 1:
		return
	var count := clampi(roundi(size.x * size.y / 19500.0), 22, MAX_MOTES)
	if Quality.reduced():
		count = ceili(count * 0.5)
	# Predominan los bordes. El centro queda despejado para los textos.
	for i in count:
		var seed_xy := _seed[i]
		var phase := _time * _speed[i]
		var life := fposmod(seed_xy.y + phase * 0.056, 1.0)
		var x := seed_xy.x if i % 4 == 0 else absf((i % 2) - seed_xy.x * 0.18)
		var p := Vector2(size.x * x + 12 * sin(phase * 0.68 + i), size.y * (1.0 - life))
		var strength := sin(PI * life) * (0.65 + 0.33 * sin(phase * 2.0 + i))
		var ink := Color(Style.GOLD if i % 3 else accent, strength * (0.45 if i % 4 == 0 else 0.98))
		_spark(self, p, 4.0 + _speed[i] * 5.0, ink, i % 5 == 1)

func _draw_flashes() -> void:
	if not _active:
		return
	if feedback_root:
		# Dos estelas en cada filete dorado siguen visibles incluso cuando
		# una lista larga o un formulario ocupan todo el fondo.
		var origin := _flashes.to_local(global_position)
		for i in 4:
			var top := i < 2
			var side := 1.0 if i % 2 else -1.0
			var phase := fposmod(_time * 0.118 + (0.18 if top else 0.63), 1.0)
			var head := Vector2(size.x * (0.5 + side * phase * 0.5), -1 if top else size.y)
			var alpha := sin(phase * PI) * 0.92
			_spark(_flashes, origin + head, 13.0, Color(Style.GOLD, alpha), true)
			for j in (2 if Quality.reduced() else 5):
				var tail := Vector2(-side * (j + 1) * 7.0, (j + 1) * sin(_time * 3 + j * 2.4))
				_spark(_flashes, origin + head + tail, 7.0 - j * 0.7,
					Color(accent, alpha * (0.88 - j * 0.16)), false)
	for burst in _bursts:
		var life := (_time - burst.z) / LIFETIME
		var rays := 6 if Quality.reduced() else 12
		for i in rays:
			var dir := Vector2.from_angle(i * TAU / rays + life * 0.32)
			var p := Vector2(burst.x, burst.y) + dir * (6 + (1 - pow(1 - life, 3)) * (19 + i % 4 * 9))
			p.y -= 24 * life
			_spark(_flashes, p, 10.0 - 4.0 * life, Color(Style.GOLD if i % 2 else accent, 1 - life), i % 3 == 0)

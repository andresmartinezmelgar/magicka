extends Node2D
## Capa local sin zonas de entrada. Solo se conserva una lista acotada de
## efectos breves, nunca un nodo, una textura o un temporizador por partícula.
const Art = preload("res://Menus/Combat/RuneArt.gd")
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const LIFE := 0.62
const LIMIT := 5
var clock := 0.0
var _step := 0.0
var _sleeping := false
var _bursts: Array[Dictionary] = []
var _glow: GradientTexture2D
var host: Control

func _ready() -> void:
	host = get_parent()
	Quality.load_once()
	add_to_group(&"arcana_battle_effects")
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([0, 0.14, 0.35, 1])
	g.colors = PackedColorArray([Color.WHITE, Color.WHITE, Color(1,1,1,0.28), Color.TRANSPARENT])
	_glow = GradientTexture2D.new()
	_glow.width = 32
	_glow.height = 32
	_glow.gradient = g
	_glow.fill = GradientTexture2D.FILL_RADIAL
	_glow.fill_from = Vector2(0.5, 0.5)
	_glow.fill_to = Vector2(1, 0.5)
	setup()
	visibility_changed.connect(_refresh)
	_refresh()

func _notification(what: int) -> void:
	if what in [NOTIFICATION_APPLICATION_PAUSED, NOTIFICATION_APPLICATION_FOCUS_OUT]:
		_sleeping = true
		_refresh()
	elif what in [NOTIFICATION_APPLICATION_RESUMED, NOTIFICATION_APPLICATION_FOCUS_IN]:
		_sleeping = false
		_refresh()

func _refresh() -> void:
	if not is_node_ready():
		return
	set_process(is_visible_in_tree() and not _sleeping)
	if not is_processing():
		_bursts.clear()
	queue_redraw()

func quality_changed() -> void:
	_bursts.clear()
	queue_redraw()

func _process(delta: float) -> void:
	_step += delta
	if _step < (1.0 / 18 if Quality.reduced() else 1.0 / 30):
		return
	clock += minf(_step, 0.15)
	_step = 0.0
	var dirty := not _bursts.is_empty()
	while not _bursts.is_empty() and clock - _bursts.front().start >= LIFE:
		_bursts.pop_front()
	if update_effects() or dirty:
		queue_redraw()

func setup() -> void:
	pass

func update_effects() -> bool:
	return false

func draw_effects() -> void:
	pass

func burst(target: Control, color: Color, anchor := Vector2(0.5, 0.5), spread := 25.0) -> void:
	if Quality.level == Quality.Level.OFF or _sleeping or not target.is_visible_in_tree():
		return
	var limit := 2 if Quality.reduced() else LIMIT
	while _bursts.size() >= limit:
		_bursts.pop_front()
	_bursts.append({"node": target, "anchor": anchor, "start": clock, "ink": color, "spread": spread})
	queue_redraw()

func spark(at: Vector2, radius: float, color: Color) -> void:
	var r := Vector2.ONE * radius
	draw_texture_rect(_glow, Rect2(at - r, r*2), false, color)

func _draw() -> void:
	if _sleeping or not is_instance_valid(host):
		return
	draw_effects()
	var rays := 5 if Quality.reduced() else 10
	for event in _bursts:
		if not is_instance_valid(event.node):
			continue
		var c: Control = event.node
		if not c.is_visible_in_tree():
			continue
		var age: float = clampf((clock - event.start) / LIFE, 0, 1)
		var center: Vector2 = to_local(c.get_global_transform() * (c.size * event.anchor))
		var scale_factor := c.get_global_transform().get_scale().x / global_scale.x
		var travel: float = event.spread * scale_factor * (0.25 + 0.75 * (1 - pow(1 - age, 3)))
		for i in rays:
			var dir := Vector2.from_angle(i * TAU / rays + age * 0.47)
			var p := center + dir * travel * (0.7 + 0.12 * (i % 4)) - Vector2(0, age * 21 * scale_factor)
			var tint := Color(event.ink if i % 3 else Art.GOLD, 1 - age)
			spark(p, (9 - 3 * age) * scale_factor, tint)
			var radius := 4 * (1 - age) * scale_factor
			if i % 3 == 0 and radius >= 1.0:
				Art.Style.star(self, p, radius, tint.lightened(0.33))

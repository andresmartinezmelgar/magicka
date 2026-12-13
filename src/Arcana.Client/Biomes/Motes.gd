extends MultiMeshInstance3D
## Polvo, hojas, nieve y brasas en una sola llamada de dibujo. El material
## anima las partículas en el mundo aunque el centro de la cámara se mueva.
const Air = preload("res://Biomes/Motes.gdshader")
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const FULL := 88
const LOW := 26
var _remaining := 0.0

func create(theme: int, color: Color, extent: Vector2i) -> void:
	name = &"BiomeMotes"
	add_to_group(&"arcana_battle_effects")
	var rng := RandomNumberGenerator.new()
	rng.seed = 1909 + theme
	var plane := PlaneMesh.new()
	plane.size = Vector2.ONE
	var cloud := MultiMesh.new()
	cloud.transform_format = MultiMesh.TRANSFORM_3D
	cloud.use_custom_data = true
	cloud.mesh = plane
	cloud.instance_count = FULL
	for i in FULL:
		cloud.set_instance_transform(i,Transform3D.IDENTITY)
		cloud.set_instance_custom_data(i,Color(rng.randf(),rng.randf(),rng.randf(),rng.randf()))
	multimesh = cloud
	var material := ShaderMaterial.new()
	material.shader = Air
	material.set_shader_parameter("biome",theme)
	material.set_shader_parameter("tint",color)
	material_override = material
	custom_aabb = AABB(Vector3(-extent.x,0,-extent.y),Vector3(2*extent.x,1,2*extent.y))
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	Quality.load_once()
	quality_changed()

func _process(delta: float) -> void:
	_remaining -= delta
	if _remaining <= 0.0:
		_remaining = 0.32
		quality_changed()

func quality_changed() -> void:
	set_process(Quality.level == Quality.Level.AUTO)
	visible = Quality.level != Quality.Level.OFF
	var n := LOW if Quality.reduced() else FULL
	if multimesh.visible_instance_count != n:
		multimesh.visible_instance_count = n

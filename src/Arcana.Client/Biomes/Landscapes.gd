extends Node
## Se conecta solo al renderizador del cliente. El juego conserva la geometría
## compartida con el servidor y la propiedad de cada sector y cada material.
const Terrain = preload("res://Biomes/Terrain.gdshader")
const Rim = preload("res://Biomes/Rim.gdshader")
const Scenery = preload("res://Biomes/Scenery.gd")
const Motes = preload("res://Biomes/Motes.gd")
const SECTOR := 24

# El orden coincide con ArenaTheme en Arcana.Core.
# Sombra, suelo, luz, acento, exterior, zócalo, remate.
const PALETTES := [
	["1f4239","3c6446","889c55","efc673","112f30","523128","c08e57"],
	["182535","384459","657381","d19553","141e2e","36405a","8d8274"],
	["213735","565e4d","938564","9bac4d","1c322d","424237","a59774"],
	["1d264e","34447b","6778a4","edc27a","10182f","40345e","b9a2c2"],
	["754537","9c734c","c9a76b","57bca1","1f5051","985537","f3bc75"],
	["1e3a58","42728e","80a9bc","bde5f2","123555","315980","9bcde1"],
	["231a29","43313e","62403f","ff8435","401329","291c2b","9b5042"],
	["241d47","443673","6561aa","64e3e3","120f30","3c2a61","a58bd2"],
	["153638","316354","719350","83e6ba","102b32","3a342f","948359"],
	["321e46","563a67","926092","ee8fa8","21112f","533360","ae7499"]
]
var _noise: ImageTexture
var _root: Node3D
var _sectors: Array[Node3D] = []
var _mask: Image
var _offset: Vector2i
var _exterior: MeshInstance3D
var _floor: ShaderMaterial
var _walls: ShaderMaterial
var _theme: int

func _ready() -> void:
	get_parent().child_entered_tree.connect(_main_child)

func _main_child(node: Node) -> void:
	if node is Node3D and node.get_script() and node.get_script().resource_path == "res://Scripts/ArenaRenderer.cs":
		node.child_entered_tree.connect(_geometry)

func _geometry(child: Node) -> void:
	if child.name == &"MapGeometry":
		child.child_entered_tree.connect(_map_part)
		child.tree_exiting.connect(_release.bind(child), CONNECT_ONE_SHOT)

func _release(map: Node) -> void:
	if map != _root:
		return
	_sectors.clear()
	_exterior = null
	_root = null
	_floor = null
	_walls = null
	_mask = null

func _map_part(node: Node) -> void:
	var map := node.get_parent()
	if not map.has_meta(&"survival_biome"):
		return
	# Esperar a que BuildSurvivalSector haya terminado de agrupar sus mallas.
	if node is MeshInstance3D and node.mesh is PlaneMesh:
		_start.call_deferred(map, node)
	elif node is Node3D and String(node.name).begins_with("SurvivalSector_"):
		_sector.call_deferred(node)

func _start(map: Node3D, outside: MeshInstance3D) -> void:
	if not is_instance_valid(map) or not map.is_inside_tree():
		return
	_root = map
	_theme = map.get_meta(&"survival_biome")
	_exterior = outside
	_offset = Vector2i(outside.mesh.size.ceil() * 0.5)
	_mask = Image.create_empty(_offset.x * 2, _offset.y * 2, false, Image.FORMAT_L8)
	_walls = ShaderMaterial.new()
	_walls.shader = Rim
	var colors: Array = PALETTES[_theme]
	_walls.set_shader_parameter("biome", _theme)
	_walls.set_shader_parameter("base", Color(colors[5]))
	_walls.set_shader_parameter("trim", Color(colors[6]))
	_walls.set_shader_parameter("accent", Color(colors[3]))

func _sector(sector: Node3D) -> void:
	if not is_instance_valid(sector) or not _root or sector.get_parent() != _root:
		return
	_sectors.append(sector)
	for part in sector.get_children():
		if not part is MeshInstance3D or not part.mesh:
			continue
		if part.mesh is PlaneMesh and part.material_override is ShaderMaterial:
			_floor = part.material_override
			var rect := Rect2i(Vector2i(Vector2(part.position.x, part.position.z) - part.mesh.size * 0.5) + _offset, Vector2i(part.mesh.size))
			_mask.fill_rect(rect, Color.WHITE)
		elif part.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF and (part.mesh is BoxMesh or part.mesh is ArrayMesh):
			part.material_override = _walls
	# Las vistas de carga preparan todos los sectores, incluidos los invisibles.
	# La máscara se sube una sola vez. Un portal solo conmuta su visibilidad.
	if _sectors.size() == _root.get_parent().get(&"TotalSurvivalSectors") and _floor:
		_finish()

func _finish() -> void:
	if not _noise:
		var noise := FastNoiseLite.new()
		noise.seed = 9323
		noise.noise_type = FastNoiseLite.TYPE_SIMPLEX_SMOOTH
		noise.frequency = 0.034
		noise.fractal_octaves = 5
		var field := noise.get_seamless_image(384, 384, false, false, 0.25)
		field.generate_mipmaps()
		_noise = ImageTexture.create_from_image(field)
	var props := Scenery.new()
	var shape := props.build(_theme, _mask, _offset, _sectors, SECTOR)
	shape.generate_mipmaps()
	# Conservar el recurso compartido que usa y comprueba el cliente .NET.
	_floor.shader = Terrain
	_floor.set_shader_parameter("biome", _theme)
	_floor.set_shader_parameter("shape", ImageTexture.create_from_image(shape))
	_floor.set_shader_parameter("field", _noise)
	var colors: Array = PALETTES[_theme]
	var keys := [&"shade", &"earth", &"light_tint", &"accent", &"outside"]
	for i in keys.size():
		_floor.set_shader_parameter(keys[i], Color(colors[i]))
	_exterior.material_override = _floor
	var air := Motes.new()
	air.create(_theme, Color(colors[3]), _offset)
	_root.add_child(air)
	_mask = null
	_root.set_meta(&"landscape_ready", true)
	if OS.get_cmdline_user_args().has("--survival-biomes-smoke"):
		print("LANDSCAPE_OK ", _theme, " sectors=", _sectors.size(), " props=", props.count, " batches=", props.batches)

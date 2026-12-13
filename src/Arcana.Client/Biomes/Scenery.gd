extends RefCounted
## Una única malla de escenografía por sector ocupado, sin física ni lógica por objeto.
const Kit = preload("res://Biomes/PropKit.gd")
var count := 0
var batches := 0
var _stride: int
var _cells := PackedInt32Array()
var _reserved: Image
var _footprints := PackedFloat32Array()
var _shape: Image
var _models: Array[ArrayMesh] = []
var _material := StandardMaterial3D.new()

func build(theme: int, mask: Image, offset: Vector2i, sectors: Array[Node3D], span: int) -> Image:
	_index(mask)
	var kit := Kit.new()
	for i in 4:
		var model := kit.make(theme, i)
		_models.append(model)
		# Proyección máxima del modelo en cualquier giro. La cámara mira
		# desde (0,27,21) y la base descansa a -0.22, como el plano exterior.
		var reach := 0.0
		for v: Vector3 in model.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			reach = maxf(reach, Vector2(v.x,v.z).length() + v.y*21.0/27.0)
		_footprints.append(reach)
	_material.vertex_color_use_as_albedo = true
	_material.vertex_color_is_srgb = true
	_material.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	_material.cull_mode = BaseMaterial3D.CULL_DISABLED
	_shape = Image.create_from_data(mask.get_width(),mask.get_height(),false,Image.FORMAT_R8,mask.get_data())
	_shape.convert(Image.FORMAT_RG8)
	# Dejar sitio a la escenografía que ya generó el cliente, también la agrupada.
	for sector in sectors:
		for piece: MeshInstance3D in sector.find_children("*", "MeshInstance3D", true, false):
			if piece.cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_OFF:
				continue
			var box: AABB = piece.global_transform * piece.get_aabb()
			var low := Vector2i(floori(box.position.x),floori(box.position.z)) + offset
			var high := Vector2i(ceili(box.end.x),ceili(box.end.z)) + offset
			_reserved.fill_rect(Rect2i(low, high-low).grow(1),Color.WHITE)
	# El orden de precarga depende de la cámara. Fijar el orden antes de reservar
	# espacio impide que una misma semilla cambie junto a las juntas de sector.
	var ordered := sectors.duplicate()
	ordered.sort_custom(func(a: Node3D, b: Node3D) -> bool: return String(a.name) < String(b.name))
	for sector in ordered:
		var parts := String(sector.name).split("_")
		var base := Vector2i(parts[1].to_int(),parts[2].to_int()) * span
		_populate(sector, theme, base, span, offset)
	return _shape

# Suma acumulada de las celdas transitables. Cuatro consultas comprueban todo
# el margen de un modelo, incluso si cae entre dos sectores o en una esquina.
func _index(mask: Image) -> void:
	var w := mask.get_width()
	var h := mask.get_height()
	_stride = w+1
	_reserved = Image.create_empty(w, h, false, Image.FORMAT_L8)
	_cells.resize(_stride*(h+1))
	var pixels := mask.get_data()
	for y in h:
		var row := 0
		for x in w:
			row += int(pixels[y*w+x] != 0)
			var pos := y*_stride+x+1
			_cells[pos+_stride] = _cells[pos]+row

func _clear(cell: Vector2i, radius: int) -> bool:
	var a := (cell.y-radius)*_stride + cell.x-radius
	var b := (cell.y+radius+1)*_stride + cell.x-radius
	var width := radius*2+1
	return _cells[b+width]-_cells[b] == _cells[a+width]-_cells[a]

func _populate(sector: Node3D, theme: int, base: Vector2i, span: int, offset: Vector2i) -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = (theme+2)*12345 ^ base.x*73856093 ^ base.y*19349663
	var surface := SurfaceTool.new()
	surface.begin(Mesh.PRIMITIVE_TRIANGLES)
	var initial := count
	var formal := theme == Kit.Biome.CITY or theme == Kit.Biome.SANCTUARY
	for y in span:
		for x in span:
			var point := base+Vector2i(x,y)
			var cell := point+offset
			# El plano exterior incluye un margen de 24 unidades.
			if cell.x < 4 or cell.y < 4 or cell.x+4 >= _reserved.get_width() or cell.y+4 >= _reserved.get_height():
				continue
			if not _clear(cell,1) or _clear(cell,4) or _reserved.get_pixelv(cell).r > 0.0:
				continue
			var large := _clear(cell,2)
			if rng.randf() > (0.18 if large else 0.31):
				continue
			var variant := rng.randi_range(0,1) + (0 if large else 2)
			var angle := 0.0 if formal else rng.randf_range(-PI,PI)
			var room := 3.5 if _clear(cell,3) else (2.5 if large else 1.5)
			var size := minf(rng.randf_range(0.80,1.06), (room-0.03)/_footprints[variant])
			var origin := Vector3(point.x+0.5,-0.22,point.y+0.5)
			var transform := Transform3D(Basis(Vector3.UP,angle).scaled(Vector3.ONE*size),origin)
			surface.append_from(_models[variant],0,transform)
			# El canal verde se difumina con los mipmaps de la silueta para
			# pintar la sombra de contacto sin otra textura ni otra pasada.
			_shape.set_pixelv(cell,Color(0,1.0 if large else 0.46,0))
			var margin := 2 if large else 1
			_reserved.fill_rect(Rect2i(cell-Vector2i.ONE*margin,Vector2i.ONE*(margin*2+1)),Color.WHITE)
			count += 1
	if initial != count:
		var batch := MeshInstance3D.new()
		batch.name = &"BiomeScenery"
		batch.mesh = surface.commit()
		batch.material_override = _material
		sector.add_child(batch)
		batches += 1

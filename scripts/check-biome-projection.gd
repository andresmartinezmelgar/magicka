extends SceneTree
## Ejecuta la misma escena y el mismo recorrido .NET que la prueba de biomas.
## Verifica el lote nuevo contra los planos del cliente, sin leer el shader.
func _initialize() -> void:
	if not OS.get_cmdline_user_args().has("--survival-biomes-smoke"):
		quit(2)
		return
	node_added.connect(_on_added)
	_launch.call_deferred()

func _launch() -> void:
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	current_scene = main

func _on_added(item: Node) -> void:
	if item.name != &"BiomeMotes" or not item is MultiMeshInstance3D:
		return
	var map := item.get_parent()
	var size: Vector2i = Vector2i(item.custom_aabb.size.x,item.custom_aabb.size.z)
	var mask := Image.create_empty(size.x,size.y,false,Image.FORMAT_L8)
	var center := size / 2
	var batches: Array[MeshInstance3D] = []
	for n: MeshInstance3D in map.find_children("*","MeshInstance3D",true,false):
		if n.mesh is PlaneMesh and n.position.y == 0:
			var corner: Vector2 = Vector2(n.position.x,n.position.z) - n.mesh.size * 0.5
			mask.fill_rect(Rect2i(Vector2i(corner)+center,Vector2i(n.mesh.size)),Color.WHITE)
		elif n.name == &"BiomeScenery":
			batches.append(n)
	var count := 0
	var hits := 0
	# El vector de la cámara ortográfica apunta al origen desde (0,27,21).
	for batch in batches:
		var points: PackedVector3Array = batch.mesh.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]
		var transform := batch.global_transform
		for point in points:
			var v := transform * point
			var x := floori(v.x)+center.x
			var y := floori(v.z)+center.y
			var z := floori(v.z-v.y*21.0/27.0)+center.y
			if mask.get_pixel(x,y).r > 0.1 or mask.get_pixel(x,z).r > 0.1:
				hits += 1
			count += 1
	print("PROJECTION ", map.get_meta("survival_biome"), " vertices=",count," hits=",hits)
	if hits > 0 or count == 0 or mask.get_used_rect().has_area() == false:
		push_error("Proyección sobre suelo transitable o geometría incompleta")

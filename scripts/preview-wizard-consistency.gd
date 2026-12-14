extends SceneTree
## Captura CPU del remuestreo, sin compilar ni ejecutar el cliente C#.
## godot --headless --path <proyecto con los recursos del cliente> --script <este fichero> -- <repo> <salida>

const SIDE := 160
const PAD := 24.0
const ROWS := [0, 3, 2, 1]
var project: String
var destination: String
var art: Dictionary = {}
const Wardrobe = preload("res://Menus/Equipment/WornGear.gd")
var wardrobe := Wardrobe.new()

func load_art(path: String) -> Image:
	path = path.replace("res://", project + "/src/Arcana.Client/")
	if not art.has(path):
		var image := Image.load_from_file(path)
		assert(image != null and not image.is_empty(), "No se pudo leer " + path)
		image.convert(Image.FORMAT_RGBA8)
		art[path] = image
	return art[path]

func assemble(spec: Dictionary, outfit: Array = [null, null, null, null]) -> Dictionary:
	if int(spec.Type) != 0:
		return {"image": load_art(spec.Texture), "origins": spec.CastOrigins, "staff": []}
	var families := Vector4i.ZERO
	var tiers := Vector4i.ZERO
	for slot in 4:
		if outfit[slot] != null:
			tiers[slot] = 5
			families[slot] = outfit[slot]
	var pixels := wardrobe.compose(0,tiers,families,Vector4i.ZERO)
	var anchors := []
	var origins := []
	for p in wardrobe.tips(0,tiers,families):
		anchors.append({"AnchorX":p.x, "AnchorY":p.y})
		if anchors.size()%4 == 0:
			origins.append(anchors.back())
	return {"image":pixels, "origins":origins, "staff":anchors}

func smooth(value: float) -> float:
	value = clampf(value, 0, 1)
	return value * value * (3 - 2 * value)

func sample_pixel(image: Image, x: int, y: int, left: float, top: float, cell: float, bottom: float) -> Color:
	if x < 0 or y < 0 or x >= image.get_width() or y >= image.get_height() or x + .5 < left or x + .5 >= left + cell or y + .5 < top or y + .5 >= top + cell or y + .5 > top + bottom:
		return Color.TRANSPARENT
	var value := image.get_pixel(x, y)
	return Color(value.r * value.a, value.g * value.a, value.b * value.a, value.a)

func render_cell(spec: Dictionary, source: Dictionary, direction: int, pose: int) -> Image:
	var image: Image = source.image
	var cell: float = spec.Width / 4.0
	var pixels := (cell + PAD * 2) / SIDE
	var row: int = ROWS[int((direction + 3) / 6) % 4]
	var frame := row * 4 + pose
	var feet: Dictionary = spec.Frames[frame]
	var eyes: Array = spec.EyeAnchors[frame]
	var head_y: float = feet.AnchorY - cell * .51
	if not eyes.is_empty():
		head_y = 0
		for eye in eyes:
			head_y += eye.AnchorY / eyes.size()
	var head_bottom := head_y + cell * .28
	var staff_x: float = source.origins[row].AnchorX if source.staff.is_empty() else source.staff[frame].AnchorX
	var depth := cell * .025
	var inner := cell * .02
	var outer := cell * .18
	var amount := sin(((direction + 3) % 6 - 3) * TAU / 24.0)
	var anchor := depth * (1 - smooth((absf(feet.AnchorX - staff_x) - inner) / (outer - inner)))
	var output := Image.create(SIDE, SIDE, false, Image.FORMAT_RGBA8)
	output.fill(Color.TRANSPARENT)
	var left := pose * cell
	var top := row * cell
	var bottom: float = cell if int(spec.Type) == 0 else feet.AnchorY + 6
	for y in SIDE:
		var sy := (y + .5) * pixels - PAD
		var body := depth * smooth((feet.AnchorY - sy) / maxf(1, feet.AnchorY - head_bottom))
		var offset := amount * (body - anchor)
		var staff := amount * (depth - body)
		for x in SIDE:
			var target := (x + .5) * pixels - PAD
			var sx := target - offset
			if staff != 0:
				sx = target
				for repeat in 8:
					sx = target - offset - staff * (1 - smooth((absf(sx - staff_x) - inner) / (outer - inner)))
			if sx < 0 or sy < 0 or sx >= cell or sy >= cell or sy > bottom:
				continue
			var px := left + sx - .5
			var py := top + sy - .5
			var ix := int(floor(px))
			var iy := int(floor(py))
			var tx := px - ix
			var ty := py - iy
			var a := sample_pixel(image, ix, iy, left, top, cell, bottom).lerp(sample_pixel(image, ix + 1, iy, left, top, cell, bottom), tx)
			var b := sample_pixel(image, ix, iy + 1, left, top, cell, bottom).lerp(sample_pixel(image, ix + 1, iy + 1, left, top, cell, bottom), tx)
			var color := a.lerp(b, ty)
			if color.a < 1.0 / 255:
				continue
			output.set_pixel(x, y, Color(color.r / color.a, color.g / color.a, color.b / color.a, color.a))
	return output

func place_grounded(sheet: Image, spec: Dictionary, source: Dictionary, direction: int, pose: int, at: Vector2i) -> void:
	var row: int = ROWS[int((direction + 3) / 6) % 4]
	var feet: Dictionary = spec.Frames[row * 4 + pose]
	var pixels: float = (spec.Width / 4.0 + PAD * 2) / SIDE
	# Referencia fija de suelo. Los pies no se mueven bajo la proyección.
	var offset := Vector2i(roundi(SIDE / 2.0 - (feet.AnchorX + PAD) / pixels),
		roundi(SIDE - 13.0 - (feet.AnchorY + PAD) / pixels))
	var marker := Image.create(26, 2, false, Image.FORMAT_RGBA8)
	marker.fill(Color("52667c"))
	sheet.blit_rect(marker, Rect2i(0, 0, 26, 2), at + Vector2i(SIDE / 2 - 13, SIDE - 12))
	sheet.blend_rect(render_cell(spec, source, direction, pose), Rect2i(0, 0, SIDE, SIDE), at + offset)

func save_sheet(sheet: Image, name: String, roster: Array) -> void:
	assert(sheet.save_png(destination + "/" + name) == OK)
	roster.append(name)
	print("SPRITE_CONSISTENCY_CAPTURE: " + name)

func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	assert(args.size() == 2, "Indicar repositorio y carpeta de salida")
	project = args[0]
	destination = args[1]
	DirAccess.make_dir_recursive_absolute(destination)
	var specs: Array = JSON.parse_string(FileAccess.get_file_as_string(project + "/src/Arcana.Client/Assets/Wizards/atlases.json"))
	if not wardrobe.setup():
		push_error("No se pudo leer el atlas de piezas")
		quit(1)
		return
	var roster: Array = []
	var overview := Image.create(SIDE * specs.size(), SIDE * 4, false, Image.FORMAT_RGBA8)
	overview.fill(Color("1c2c43"))
	for spec in specs:
		var source := assemble(spec)
		for pose in 4:
			var sheet := Image.create(SIDE * 6, SIDE * 4, false, Image.FORMAT_RGBA8)
			sheet.fill(Color("1c2c43"))
			for direction in 24:
				var cell := render_cell(spec, source, direction, pose)
				sheet.blend_rect(cell, Rect2i(0, 0, SIDE, SIDE), Vector2i(direction % 6, int(direction / 6)) * SIDE)
			var name := "wizard-%d-pose-%d.png" % [int(spec.Type), pose]
			save_sheet(sheet, name, roster)
			place_grounded(overview, spec, source, pose * 6, pose, Vector2i(int(spec.Type), pose) * SIDE)
	save_sheet(overview, "wizard-consistency-overview.png", roster)
	var gear := Image.create(SIDE * 8, SIDE * 4, false, Image.FORMAT_RGBA8)
	gear.fill(Color("1c2c43"))
	for family in range(1, 9):
		var source := assemble(specs[0], [family, family, family, family])
		if OS.get_environment("GEAR_TURNTABLE") == "1":
			var atlas := Image.create_empty(SIDE*8,SIDE*12,false,Image.FORMAT_RGBA8)
			for angle in 24:
				for n in 4:
					var sprite := render_cell(specs[0],source,angle,n)
					var frame := angle*4+n
					assert(sprite.get_used_rect().size.y>72)
					atlas.blit_rect(sprite,Rect2i(0,0,SIDE,SIDE),Vector2i(frame%8,int(frame/8))*SIDE)
			save_sheet(atlas,"gear-%d.png" % family,roster)
		for pose in 4:
			place_grounded(gear, specs[0], source, pose * 6 + 2, pose, Vector2i(family - 1, pose) * SIDE)
	save_sheet(gear, "wizard-equipment-consistency.png", roster)
	var mixed := Image.create(SIDE * 4, SIDE * 2, false, Image.FORMAT_RGBA8)
	mixed.fill(Color("1c2c43"))
	var outfits := [[1, 3, 5, 8], [null, 2, 7, 4]]
	for index in outfits.size():
		var source := assemble(specs[0], outfits[index])
		for pose in 4:
			place_grounded(mixed, specs[0], source, pose * 6 + 3, pose, Vector2i(pose, index) * SIDE)
	save_sheet(mixed, "wizard-mixed-equipment-consistency.png", roster)
	var report := {"generator": "Godot CPU; no cliente C#", "angles": 24, "poses": 4, "types": specs.size(),
		"families": 8, "mixed_outfits": outfits, "files": roster,
		"wardrobe_source": FileAccess.get_sha256("res://Menus/Equipment/WornGear.gd"),
		"projection_source": FileAccess.get_sha256(project + "/src/Arcana.Client/Scripts/WizardDirectionalAtlas.cs"),
		"metadata_source": FileAccess.get_sha256(project + "/src/Arcana.Client/Assets/Wizards/atlases.json")}
	FileAccess.open(destination + "/manifest.json", FileAccess.WRITE).store_string(JSON.stringify(report, "  "))
	quit(0)

extends SceneTree
## Galería de pruebas. Instancia las mismas escenas que usa EquipmentIcons.
## No crea objetos del inventario ni inicia sesión.
const Icons = preload("res://Menus/Equipment/Relics.gd")
const Plate = preload("res://Menus/Equipment/ItemPlate.tscn")
const Drop = preload("res://Menus/Equipment/GroundItem.tscn")
const Display = preload("res://Menus/Art/CormorantGaramond_700Bold.ttf")
const INK := Color("0d0e23")
const CREAM := Color("ffeaca")
const GOLD := Color("f7c879")
const MUTED := Color("b4bcdc")
var path := OS.get_environment("CAPTURE_DIR")
var page: Control
var fail := false
var mode := 0
var count := 0
var stamps := {}
var grays := {}
var profiles := {}
var checked_profiles := 0
const SHEETS := ["Familias","Calidades","Mejoras","Anillos","Evolucion","Siluetas","Maximo","Monturas"]
const TITLES := ["Familias elementales","Calidades del equipo","Niveles de mejora","Anillos mágicos",
	"Evolución de cada pieza","Siluetas sin color","Equipo en nivel máximo","Monturas del anillo mágico"]

func _initialize() -> void:
	_run.call_deferred()

func _test(ok: bool, message: String) -> void:
	if not ok:
		fail = true
		push_error(message)

func _run() -> void:
	root.size = Vector2i(1280,720)
	root.content_scale_size = root.size
	root.content_scale_aspect = Window.CONTENT_SCALE_ASPECT_KEEP
	if not path.is_empty():
		DirAccess.make_dir_recursive_absolute(path)
	_verify()
	for view in SHEETS.size():
		mode = view
		page = Control.new()
		root.add_child(page)
		page.size = Vector2(1280,720)
		page.draw.connect(_back)
		match view:
			2:
				for n in 11:
					_add(Vector4i(Icons.Slot.RING,4,Icons.Family.FIRE,n),Vector2(52+(n%3)*397,145+floori(n/3.0)*132),Vector2(380,84))
			3:
				for f in 9:
					_add(Vector4i(Icons.Slot.RING,4,f,6),Vector2(52+(f%3)*397,175+floori(f/3.0)*166),Vector2(380,84))
			4:
				for s in 6:
					for i in 5:
						var level: int = [0,3,6,9,10][i]
						_add(Vector4i(s,3,4,level),Vector2(261+i*203,160+s*82),Vector2(78,78),"hud")
			6:
				for s in 6:
					for f in range(1,9):
						_add(Vector4i(s,4,f,10),Vector2(202+(f-1)*129,157+s*82),Vector2(78,78),"hud")
		for i in 3:
			await process_frame
		if DisplayServer.get_name() != "headless":
			await RenderingServer.frame_post_draw
			var png := root.get_texture().get_image()
			if view == 2:
				var medallions := {}
				for card in page.get_children():
					# Comparar solo el dibujo, excluyendo número, título y barra.
					var region := Rect2i(Vector2i(card.position),Vector2i(84,84))
					var digest := png.get_region(region).get_data().hex_encode().sha256_text()
					medallions[digest] = true
				_test(medallions.size()==11,"Hay niveles con el mismo medallón")
				print("MEDALLIONS ",medallions.size())
			if not path.is_empty():
				var file := path.path_join(SHEETS[view]+".png")
				_test(png.save_png(file)==OK,file)
		page.queue_free()
		await process_frame
	print("ART_FAILED" if fail else "ART_OK"," styles=",count," distinct=",stamps.size(),
		" levels=11 drops=30 profiles=",checked_profiles)
	quit(1 if fail else 0)

func _verify() -> void:
	var plate: TextureRect = Plate.instantiate()
	var drops := {}
	root.add_child(plate)
	_test(plate.mouse_filter==Control.MOUSE_FILTER_IGNORE,"La ilustración captura el toque")
	for slot in 6:
		for family in 9:
			for n in 11:
				var trim := Icons.ornament(slot,n,family)
				_test((not trim and n<3) or (n>=3 and trim and trim.get_image().get_used_rect().has_area()),
					"Adorno %s familia %s +%s" % [slot,family,n])
		var ring_tiers := {}
		for tier in 5:
			var silhouettes := {}
			var drop: Sprite3D = Drop.instantiate()
			drop.call("present",slot,tier)
			_test(drop.texture != null and drop.billboard == BaseMaterial3D.BILLBOARD_ENABLED and drop.cast_shadow == 0,"Botín sin configurar")
			drops[drop.texture.get_image().get_data().hex_encode().sha256_text()] = true
			drop.free()
			for family in 9:
				var k := Vector4i(slot,tier,family,0)
				var tex := Icons.icon(k)
				plate.call("present",k,"hud")
				_test(plate.texture==tex and plate.visible,"Icono de la barra")
				_test(plate.get("style")==k and plate.name==&"ItemPlate","Identificador de la pieza")
				var image := tex.get_image()
				var rect := image.get_used_rect()
				_test(rect.size.x>65 and rect.size.y>65 and image.has_mipmaps(),"Ilustración incompleta %s" % k)
				var hash_key := image.get_data().hex_encode().sha256_text()
				_test(not stamps.has(hash_key),"Estilos idénticos %s y %s" % [k,stamps.get(hash_key)])
				stamps[hash_key] = k
				if family>0 and (tier>=Icons.Tier.DIAMOND or slot==Icons.Slot.RING):
					var footprint := _check_profile(image,k,silhouettes)
					if slot==Icons.Slot.RING:
						var ring_id := str(family)+footprint
						_test(not ring_tiers.has(ring_id),"Mismo aro para dos calidades %s" % k)
						ring_tiers[ring_id] = true
				count += 1
				k.w = 10
				_test(Icons.icon(k)==tex,"La mejora creó otra textura")
	_test(drops.size()==30,"Se repiten diseños de botín")
	plate.call("present",Vector4i(2,-1,0,0),"hud")
	_test(plate.visible and not plate.texture,"La barra conserva el icono anterior")
	for level in 11:
		plate.call("present",Vector4i(2,3,7,level),"slot")
		_test(plate.accessibility_name.ends_with("Nivel %d de 10" % level),"Nivel incorrecto")
	plate.call("present",Vector4i(2,-1,0,0),"slot")
	_test(not plate.visible and not plate.texture and plate.accessibility_name.is_empty(),"Ranura vacía conserva el objeto")
	plate.call("present",Vector4i(2,1,0,1),"slot")
	_test(plate.visible and plate.accessibility_name.contains("Mixto"),"Ranura reutilizada")
	plate.free()

func _check_profile(image: Image, k: Vector4i, silhouettes: Dictionary) -> String:
	# Usar solo la cobertura a 28 px, sin contar matiz, luminosidad ni texto.
	image.clear_mipmaps()
	var id := Vector2i(k.x,k.z)
	if k.y==Icons.Tier.MYTHIC:
		var gray := image.duplicate() as Image
		gray.convert(Image.FORMAT_LA8)
		gray.generate_mipmaps()
		grays[id] = ImageTexture.create_from_image(gray)
	image.resize(28,28,Image.INTERPOLATE_LANCZOS)
	var mask := Image.create_empty(28,28,false,Image.FORMAT_RGBA8)
	for y in 28:
		for x in 28:
			if image.get_pixel(x,y).a>=0.5:
				mask.set_pixel(x,y,Color.WHITE)
	var footprint := mask.get_data().hex_encode().sha256_text()
	_test(not silhouettes.has(footprint),"Contorno repetido %s con %s" % [k,silhouettes.get(footprint)])
	silhouettes[footprint] = k
	checked_profiles += 1
	if k.y==Icons.Tier.MYTHIC:
		profiles[id] = ImageTexture.create_from_image(mask)
	return footprint

func _add(k: Vector4i, pos: Vector2, dimensions: Vector2, form := "heading") -> void:
	var card: TextureRect = Plate.instantiate()
	card.call("present",k,form)
	page.add_child(card)
	card.position = pos
	card.size = dimensions

func _label(text: String, x: float,y: float, px: int, color: Color, width := -1.0, serif := false) -> void:
	var font: Font = Display if serif else ThemeDB.fallback_font
	var alignment := HORIZONTAL_ALIGNMENT_CENTER if width>0 else HORIZONTAL_ALIGNMENT_LEFT
	page.draw_string(font, Vector2(x,y),text,alignment,width,px,color)

func _icon(key: Vector4i, x: float, y: float, side: float) -> void:
	page.draw_texture_rect(Icons.icon(key),Rect2(x-side*0.5,y-side*0.5,side,side),false)

func _back() -> void:
	page.draw_rect(Rect2(0,0,1280,720),INK)
	page.draw_line(Vector2(50,108),Vector2(1230,108),Color("66536a"),1.0)
	_label("A R C A N A   A R E N A     /     E Q U I P A M I E N T O",50,33,13,GOLD)
	_label(TITLES[mode],48,87,46,CREAM,-1,true)
	_label("%02d   /   %02d" % [mode+1,SHEETS.size()],1133,78,18,MUTED)
	if mode==0:
		for f in 9:
			var x := 258+f*114
			_label(Icons.NAMES[f],x-56,141,16,Color(Icons.COLORS[f]),112)
			for s in 6:
				var y := 196+s*82
				if f==0:
					_label(Icons.SLOTS[s],51,y+6,17,CREAM)
				page.draw_rect(Rect2(x-54,y-39,108,78),INK.lerp(Color(Icons.COLORS[f]),0.075 if s%2==0 else 0.045))
				_icon(Vector4i(s,2 if f==0 else 4,f,0),x,y,75)
		_label("Mixto en Platino y las ocho familias en Mítico. Cada columna conserva su emblema en las seis ranuras.",50,694,16,MUTED)
	elif mode==1 or mode==4:
		for tier in 5:
			var x := 300+tier*203
			var color := Color(Icons.METAL[tier]) if mode==1 else GOLD if tier==4 else CREAM
			var caption: String = Icons.RANKS[tier] if mode==1 else ["+0","+3","+6","+9","+10"][tier]
			_label(caption,x-99,142,18,color,198)
			page.draw_rect(Rect2(x-95,154,190,2),color)
			for s in 6:
				var y := 199+s*82
				if tier==0:
					_label(Icons.SLOTS[s],51,y+6,17,CREAM)
				page.draw_rect(Rect2(x-95,y-39,190,78),INK.lerp(color,0.07 if s%2==0 else 0.04))
				if mode==1:
					_icon(Vector4i(s,tier,3 if tier>=3 or s==5 else 0,0),x,y,78)
		var note := "El anillo mágico conserva Fuego en las cinco calidades. Las demás piezas empiezan a especializarse en Diamante."
		if mode==4:
			note = "Equipo de Agua en Diamante. Los adornos cambian con el nivel de mejora y se conservan en la barra de partida."
		_label(note,50,694,16,MUTED)
	elif mode==2:
		_label("Anillo mágico de Fuego",856,570,23,CREAM)
		_label("Misma pieza, once grados de mejora.",856,601,17,MUTED)
		_label("Cada segmento representa una mejora. El nivel máximo añade el destello dorado.",51,692,16,MUTED)
	elif mode==3:
		_label("La misma ranura, calidad y mejora. Solo cambia la familia.",51,691,16,MUTED)
	elif mode==7:
		for f in range(1,9):
			var x := 241+(f-1)*129
			_label(Icons.NAMES[f],x-63,142,16,Color(Icons.COLORS[f]),126)
			for tier in 5:
				var y := 205+tier*98
				if f==1:
					_label(Icons.RANKS[tier],51,y+6,17,Color(Icons.METAL[tier]))
				page.draw_rect(Rect2(x-62,y-46,124,92),INK.lerp(Color(Icons.METAL[tier]),0.065))
				_icon(Vector4i(Icons.Slot.RING,tier,f,0),x,y,88)
		_label("Ocho familias en las cinco calidades, todas a +0. El anillo de oro ocupa otra ranura.",50,694,16,MUTED)
	else:
		for f in range(1,9):
			var x := 241+(f-1)*129
			_label(Icons.NAMES[f],x-63,141,16,CREAM if mode==5 else Color(Icons.COLORS[f]),126)
			for s in 6:
				var y := 196+s*82
				if f==1:
					_label(Icons.SLOTS[s],51,y+6,17,CREAM)
				page.draw_rect(Rect2(x-62,y-39,124,78),Color("1c1e31") if s%2==0 else Color("17182b"))
				if mode==5:
					var id := Vector2i(s,f)
					page.draw_texture_rect(grays[id],Rect2(x-59,y-38,76,76),false)
					page.draw_texture_rect(profiles[id],Rect2(x+25,y-14,28,28),false)
		var note := "Mítico +0. A la derecha de cada pieza se ve su silueta a 28 píxeles, sin detalles interiores."
		if mode==6:
			note = "Mítico +10. La misma calidad y el mismo nivel de mejora en las ocho familias."
		_label(note,50,694,16,MUTED)

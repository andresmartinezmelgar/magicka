extends SceneTree
## Galería del compositor de poses. Si GEAR_ATLASES contiene las ocho
## hojas de 24 vistas, también guarda una vuelta de 12 s a 12 fps.
const Wardrobe = preload("res://Menus/Equipment/WornGear.gd")
const Art = preload("res://Menus/Equipment/Relics.gd")
const Display = preload("res://Menus/Art/CormorantGaramond_700Bold.ttf")
const WEAPONS := ["Báculo de brotes","Maza solar","Sable de brasas","Tridente de marea",
	"Espada de cristal","Varita de chispa","Báculo lunar","Martillo de roca"]
const INK := Color("0d0e23")
const CREAM := Color("ffeccc")
const GOLD := Color("f5c778")
const MUTED := Color("b4bcdc")
var path := OS.get_environment("CAPTURE_DIR")
var sheets := OS.get_environment("GEAR_ATLASES")
var w := Wardrobe.new()
var page: Control
var styles: Array[Texture2D] = []
var atlases: Array[Texture2D] = []
var spec: Dictionary
var mode := 0
var tick := 0
var angle := 0
var pose := 0

func _initialize() -> void:
	_run.call_deferred()

func _run() -> void:
	if path.is_empty() or not w.setup():
		push_error("Falta CAPTURE_DIR o el atlas del juego")
		quit(1)
		return
	DirAccess.make_dir_recursive_absolute(path)
	root.size = Vector2i(1280,720)
	root.content_scale_size = root.size
	spec = JSON.parse_string(FileAccess.get_file_as_string("res://Assets/Wizards/atlases.json"))[0]
	page = Control.new()
	root.add_child(page)
	page.size = root.size
	page.draw.connect(_draw)
	for n in [0,1,2,4,5]:
		mode = n
		styles.clear()
		for j in (5 if mode>=2 else 8):
			var f := j+1
			var tiers := Vector4i.ONE*5
			var families := Vector4i.ONE*f
			if mode == 1:
				tiers = Vector4i(0,0,0,5)
				families = Vector4i(0,0,0,f)
			elif mode == 2:
				tiers = Vector4i.ZERO
				families = Vector4i.ZERO
				for k in j:
					var slot: int = [3,1,2,0][k]
					tiers[slot] = 5
					families[slot] = [8,2,7,3][slot]
			var stages := Vector4i.ZERO
			if mode == 4:
				tiers = Vector4i.ONE*(j+1)
				families = Vector4i.ZERO if j<3 else Vector4i.ONE*3
			if mode == 5:
				families = Vector4i.ONE*3
				stages = Vector4i.ONE*j
			var source := w.compose(0,tiers,families,stages)
			var frame := source.get_region(Rect2i(0,0,313,313))
			frame.generate_mipmaps()
			styles.append(ImageTexture.create_from_image(frame))
		await _capture(["Conjuntos","Armas","PorPiezas","","CalidadEnMago","NivelEnMago"][mode]+".png")
	if not sheets.is_empty():
		for f in range(1,9):
			var img := Image.load_from_file(sheets.path_join("gear-%d.png" % f))
			if not img or img.get_size()!=Vector2i(1280,1920):
				push_error("Atlas direccional incompleto")
				quit(1)
				return
			atlases.append(ImageTexture.create_from_image(img))
		mode = 3
		DirAccess.make_dir_recursive_absolute(path.path_join("frames"))
		for i in 144:
			tick = i
			angle = clampi(int((tick-12)/3.0),0,24)%24
			pose = 0
			if tick>=12 and tick<84:
				pose = 1+int(tick/3.0)%2
			elif tick>=90 and tick<138:
				angle = [6,12,18,0][int((tick-90)/12.0)]
				pose = 3 if tick%12>=1 and tick%12<8 else 0
			await _capture("frames/%03d.png" % tick)
	print("WARDROBE_GALLERY_OK sheets=5 frames=",144 if mode==3 else 0)
	quit()

func _capture(name: String) -> void:
	page.queue_redraw()
	await RenderingServer.frame_post_draw
	var png := root.get_texture().get_image()
	if png.save_png(path.path_join(name))!=OK:
		push_error(name)
		quit(1)

func _label(value: String, x: float, y: float, px: int, color: Color, width := -1, serif := false) -> void:
	var font: Font = Display if serif else ThemeDB.fallback_font
	var alignment := HORIZONTAL_ALIGNMENT_CENTER if width>0 else HORIZONTAL_ALIGNMENT_LEFT
	page.draw_string(font,Vector2(x,y),value,alignment,width,px,color)

func _icon(slot: int, f: int, center: Vector2, width: float) -> void:
	var texture := Art.icon(Vector4i(slot,4,f,0))
	page.draw_texture_rect(texture,Rect2(center-Vector2.ONE*width/2,Vector2.ONE*width),false)

func _pedestal(at: Vector2, r: float, color: Color) -> void:
	page.draw_set_transform(at,0,Vector2(1,0.19))
	page.draw_circle(Vector2.ZERO,r,Color(color,0.1))
	page.draw_arc(Vector2.ZERO,r,0,TAU,80,Color(color,0.4),1.6,true)
	page.draw_circle(Vector2.ZERO,r*0.73,Color(INK,0.65))
	page.draw_set_transform(Vector2.ZERO)

func _draw() -> void:
	page.draw_rect(Rect2(0,0,1280,720),INK)
	_label("A R C A N A   A R E N A     /     E Q U I P A M I E N T O",34,30,13,GOLD)
	_label(["Las ocho familias","Un mago, ocho armas","Una pieza en cada paso","El equipo en movimiento","De Plata a Mítico","Mejoras sobre el personaje"][mode],32,80,49,CREAM,-1,true)
	var sub: String = ["Equipo mítico completo","Solo cambia el arma","Cuatro ranuras visibles","24 direcciones","Cinco calidades","Fuego   /   Mítico"][mode]
	if mode == 3:
		sub = ("Reposo" if tick<12 or tick>=138 else "Marcha" if tick<90 else "Lanzamiento")+"    /    %03d°" % (angle*15)
	page.draw_string(ThemeDB.fallback_font,Vector2(760,73),sub,HORIZONTAL_ALIGNMENT_RIGHT,483,18,MUTED)
	page.draw_line(Vector2(34,99),Vector2(1246,99),Color(GOLD,0.4),1.0)
	if mode in [2,4,5]:
		_steps()
	else:
		for j in 8:
			_family(j)
	_label("Godot 4.5.2    /    Prueba de sprites",34,696,15,MUTED)
	var note: String = ["Arma, gorro, pecho y botas","La túnica y el gorro son los del mago base","Los anillos no añaden piezas al personaje","Ocho conjuntos míticos","Mixto hasta Platino y Fuego en las dos últimas calidades","Cambios en los adornos del equipo"][mode]
	page.draw_string(ThemeDB.fallback_font,Vector2(440,696),note,HORIZONTAL_ALIGNMENT_RIGHT,806,15,MUTED)
	if mode == 3:
		page.draw_rect(Rect2(34,710,1212*(tick+1)/144.0,2),GOLD)

func _family(j: int) -> void:
	var at := Vector2(34+306*(j%4),117+278*int(j/4))
	var f := j+1
	var c := Color(Art.COLORS[f])
	page.draw_rect(Rect2(at,Vector2(294,265)),INK.lerp(c,0.062))
	page.draw_rect(Rect2(at,Vector2(294,2)),Color(c,0.48))
	for k in range(6,0,-1):
		page.draw_circle(at+Vector2(119,134),17*k,Color(c,0.015))
	_label(Art.NAMES[f],at.x+14,at.y+32,27,c,-1,true)
	_pedestal(at+Vector2(118,219),71,c)
	if mode == 3:
		var frame := angle*4+pose
		var row: int = [0,3,2,1][int((angle+3)/6)%4]
		var feet: Dictionary = spec.Frames[row*4+pose]
		var offset := (Vector2(feet.AnchorX,feet.AnchorY)+Vector2(24,24))*(236.0/361.5)
		var dest := Rect2(at+Vector2(118,219)-offset,Vector2(236,236))
		page.draw_texture_rect_region(atlases[j],dest,Rect2(Vector2(frame%8,int(frame/8))*160,Vector2(160,160)))
	else:
		page.draw_texture_rect(styles[j],Rect2(at+Vector2(4,23),Vector2(216,216)),false)
	if mode == 1:
		_icon(3,f,at+Vector2(243,134),88)
	else:
		for k in 4:
			var center := at+Vector2(256,47+k*52)
			page.draw_circle(center,23,Color(INK,0.72))
			_icon([1,2,0,3][k],f,center,41)
	_label(WEAPONS[j],at.x,at.y+253,16,CREAM,294)

func _steps() -> void:
	var names := ["Sin equipo","+ Sable de Fuego","+ Yelmo de Escudo","+ Peto de Arcano","+ Botas de Tierra"]
	for j in 5:
		var at := Vector2(34+j*244,154)
		page.draw_rect(Rect2(at,Vector2(234,443)),Color("181a31"))
		_label("%02d" % (j+1),at.x,at.y+48,20,GOLD,234)
		_pedestal(at+Vector2(117,288),80,GOLD)
		page.draw_texture_rect(styles[j],Rect2(at+Vector2(-13,62),Vector2(249,249)),false)
		if mode == 4:
			_label(Art.RANKS[j],at.x,at.y+347,27,Color(Art.METAL[j]),234,true)
			page.draw_texture_rect(Art.icon(Vector4i(3,j,0 if j<3 else 3,0)),Rect2(at+Vector2(82,357),Vector2(70,70)),false)
			continue
		if mode == 5:
			var n: int = [0,3,6,9,10][j]
			_label("Nivel +%d" % n,at.x,at.y+347,27,CREAM,234,true)
			for k in 4:
				var rect := Rect2(at+Vector2(15+51*k,373),Vector2(51,51))
				page.draw_texture_rect(Art.icon(Vector4i(k,4,3,n)),rect,false)
				var trim := Art.ornament(k,n,3,4)
				if trim:
					page.draw_texture_rect(trim,rect,false)
			continue
		_label(names[j],at.x,at.y+345,18,CREAM,234)
		for k in j:
			_icon([3,1,2,0][k],[3,2,7,8][k],at+Vector2(117-(j-1)*25+k*50,397),48)

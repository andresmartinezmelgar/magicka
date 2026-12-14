extends TextureRect
## La clave llega de EquipmentIcons. No se deduce la familia de los rótulos ni
## de los colores. Un cambio de nivel reutiliza la misma ilustración.
const Art = preload("res://Menus/Equipment/Relics.gd")
const Decor = preload("res://Menus/Skin.gd")
const INK := Color("0d0e23")
const CREAM := Color("fff3dc")
const GOLD := Color("ffce76")
var style := Vector4i(-1,-1,-1,-1)
var kind := ""
var _art: Texture2D
var _trim: Texture2D
var _sign: Texture2D
var _tier: Color
var _element: Color
static var _light: GradientTexture2D

func present(key: Vector4i, form: String) -> void:
	if style == key and kind == form:
		return
	style = key
	kind = form
	queue_redraw()
	if key.y < 0:
		_art = null
		_trim = null
		_sign = null
		texture = null
		accessibility_name = ""
		visible = form == "hud"
		return
	visible = true
	_art = Art.icon(key)
	_trim = Art.ornament(key.x,key.w,key.z,key.y)
	_tier = Color(Art.METAL[key.y])
	_element = Color(Art.COLORS[key.z])
	accessibility_name = "%s · %s · %s · Nivel %d de 10" % [Art.SLOTS[key.x],Art.RANKS[key.y],Art.NAMES[key.z],key.w]
	modulate = Color.WHITE
	if form == "hud":
		texture = _art
		return
	texture = null
	_sign = Art.emblem(key.z)
	if not _light:
		var g := Gradient.new()
		g.offsets = PackedFloat32Array([0.0,0.50,1.0])
		g.colors = PackedColorArray([Color.WHITE,Color(1,1,1,0.40),Color.TRANSPARENT])
		_light = GradientTexture2D.new()
		_light.gradient = g
		_light.width = 64
		_light.height = 64
		_light.fill = GradientTexture2D.FILL_RADIAL
		_light.fill_from = Vector2(0.5,0.5)
		_light.fill_to = Vector2(1.0,0.5)
	if form == "heading":
		size_flags_horizontal = SIZE_EXPAND_FILL
		custom_minimum_size = Vector2(0,84)

func _text(value: String, x: float, y: float, width: float, px: int, color: Color, right := false) -> void:
	if width < 1:
		return
	var face := get_theme_font("font")
	while px > 10 and face.get_string_size(value,HORIZONTAL_ALIGNMENT_LEFT,-1,px).x > width:
		px -= 1
	draw_string(face,Vector2(roundf(x),roundf(y)),value,HORIZONTAL_ALIGNMENT_RIGHT if right else HORIZONTAL_ALIGNMENT_LEFT,width,px,color)

func _draw() -> void:
	if not _art or size.x < 1 or size.y < 1:
		return
	if kind == "hud":
		var half := minf(size.x,size.y)*0.5
		_finish(size*0.5,half)
		_jewels(size*0.5,half)
		return
	if kind == "slot":
		_slot()
		return
	var w := size.x
	var h := size.y
	var side := minf(h,w*0.34)
	var pad := side+7
	var available := w-pad-9
	Decor.fade(self,Rect2(Vector2.ZERO,size),INK.lerp(_element,0.13),INK.lerp(_tier,0.045))
	Decor.fade(self,Rect2(0,h-2,w*0.68,2),_tier,Color(_tier,0))
	_medallion(Vector2(side*0.5,h*0.5),side*0.48)
	var mark := 44.0 if style.w == 10 else 30.0
	_text(Art.SLOTS[style.x],pad,23,available-mark-4,19,CREAM)
	_text("+%d" % style.w,pad+available-mark,23,mark,18,GOLD if style.w==10 else CREAM,true)
	_text(Art.RANKS[style.y].to_upper(),pad,43,available-3,13,_tier)
	draw_texture_rect(_sign,Rect2(pad-2,47,19,19),false)
	_text(Art.NAMES[style.z],pad+21,63,available-22,15,_element)
	_progress(pad,71,available,4)

func _progress(x: float, y: float, span: float, height: float) -> void:
	var step := span*0.1
	for i in 10:
		var rect := Rect2(x+i*step,y,maxf(1,step-2),height)
		var lit := i < style.w
		var tint := GOLD if style.w==10 else _element
		draw_rect(rect,tint if lit else Color("44435a"))
		if lit and height > 2:
			draw_rect(Rect2(rect.position,Vector2(rect.size.x,1)),tint.lightened(0.6))

func _medallion(center: Vector2, r: float) -> void:
	var ring := r*0.85
	draw_circle(center,ring,Color("090a19"))
	draw_texture_rect(_light,Rect2(center-Vector2.ONE*r,Vector2.ONE*2*r),false,Color(_element,0.38+style.w*0.05))
	draw_arc(center,ring,0,TAU,48,Color(_tier,0.52),1.6,true)
	var count := style.y+1
	# Cada mejora enciende una muesca superior. Los engastes inferiores marcan la calidad.
	var accent := GOLD if style.w == 10 else _element
	for i in 10:
		var a := -PI*0.89+i*PI*0.078
		var color := accent if i < style.w else Color(_tier,0.20)
		draw_arc(center,r*0.95,a,a+0.19,6,color,3.2,true)
		if i < style.w:
			draw_arc(center,r*0.98,a,a+0.19,6,accent.lightened(0.6),1.1,true)
	var radius := r*0.89
	draw_texture_rect(_art,Rect2(center-Vector2.ONE*radius,Vector2.ONE*radius*2.0),false)
	_finish(center,radius)
	for i in count:
		var p := center + Vector2.from_angle(PI*0.5+(i-(count-1)*0.5)*0.25)*(r*0.92)
		draw_circle(p,3.8,INK)
		Decor.star(self,p,4,_tier)
	_jewels(center,r)

func _finish(center: Vector2, r: float) -> void:
	if _trim:
		draw_texture_rect(_trim,Rect2(center-Vector2.ONE*r,Vector2.ONE*r*2.0),false)

func _jewels(center: Vector2, r: float) -> void:
	if style.w < 3:
		return
	var color := GOLD if style.w == 10 else _element
	var gem := maxf(2.0,r*0.107)
	for side in [-1,1]:
		var n := floori(style.w/3.0)
		for i in n:
			var p := center + Vector2(side*r*0.88,(i-(n-1)*0.5)*r*0.29)
			var d := Vector2(gem*0.75,0)
			var v := Vector2(0,gem)
			draw_circle(p,gem+0.5,INK)
			draw_colored_polygon(PackedVector2Array([p-d,p-v,p+d,p+v]),color)
			draw_colored_polygon(PackedVector2Array([p-d,p-v,p]),CREAM)
	if style.w == 10:
		var at := center+Vector2(0.60,-0.56)*r
		Decor.star(self,at,r*0.26,GOLD)
		Decor.star(self,at,r*0.14,Color.WHITE)

func _slot() -> void:
	var wide := size.x >= 104
	var side := minf(size.y-4, size.x*0.42 if wide else size.x*0.54)
	var pos := Vector2(3,(size.y-side)*0.5)
	draw_texture_rect(_light,Rect2(pos,Vector2.ONE*side),false,Color(_element,0.4))
	draw_texture_rect(_art,Rect2(pos,Vector2.ONE*side),false)
	_finish(pos+Vector2.ONE*side*0.5,side*0.5)
	_jewels(pos+Vector2.ONE*side*0.5,side*0.5)
	var x := side+4
	var room := size.x-x-4
	if wide:
		_text(Art.SLOTS[style.x],x,size.y*0.41,room,14,CREAM)
		_text("%s +%d" % [Art.RANKS[style.y],style.w],x,size.y*0.76,room,13,_tier)
	else:
		var r := minf(18,room)
		draw_texture_rect(_sign,Rect2(x+(room-r)/2,4,r,r),false)
		_text("+%d" % style.w,x,size.y-9,room,13,_tier)
	_progress(5,size.y-5,size.x-10,2)

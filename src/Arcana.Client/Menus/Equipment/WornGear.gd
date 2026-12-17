extends RefCounted
## Composición CPU de las 16 poses fuente. La usa el cliente al cambiar de
## equipo y la prueba de sprites con Godot sin .NET. No se llama por fotograma.
const Art = preload("res://Menus/Equipment/Relics.gd")
const Clothes = preload("res://Menus/Equipment/WornClothing.gd")
const Hands = preload("res://Menus/Equipment/WornHands.gd")
const Weapons = preload("res://Menus/Equipment/RelicWeapons.gd")
const INDEX := "res://Assets/Wizards/balanced-parts.json"
const CLASS_FAMILY := [0,3,5,6,8]
const BEARD := [Color.WHITE,Color("ff742a"),Color("92e1ff"),Color("d4a9ff"),Color("ca8248")]
const CACHE_LIMIT := 128
# Coordenadas de la mano y lado del arma. A cada posición se suma el
# desplazamiento de cada manga. El ángulo depende del tamaño del modelo.
const HAND := [
	Vector3i(98,189,-1),Vector3i(98,184,-1),Vector3i(99,197,-1),Vector3i(93,178,-1),
	Vector3i(88,166,-1),Vector3i(89,166,-1),Vector3i(102,196,-1),Vector3i(92,144,-1),
	Vector3i(236,164,1),Vector3i(233,161,1),Vector3i(221,190,1),Vector3i(238,157,1),
	Vector3i(222,161,1),Vector3i(221,162,1),Vector3i(208,195,1),Vector3i(222,142,1)
]
# Punto del mango en los cinco recortes de clase, medido desde la izquierda.
# Los dibujos de perfil derecho y de espalda están reflejados en la textura.
const BASE_GRIP := [Vector2i(24,121),Vector2i(27,133),Vector2i(43,120),
	Vector2i(37,122),Vector2i(47,119)]
const CAST_PALMS := [Vector2i(235,159),Vector2i(235,160),Vector2i(56,95),Vector2i(84,161)]
# Extremos de los dedos que están impresos en las túnicas del atlas.
const CAST_MASKS := [
	[Rect2i(232,130,43,24),Rect2i(240,154,35,28)],
	[Rect2i(232,130,43,24),Rect2i(240,154,35,28)],
	[Rect2i(27,56,50,45),Rect2i(36,101,22,26)],
	[Rect2i(60,139,30,30),Rect2i(60,169,25,13)]
]
const BACK_OF_HAND := [6,8,9,10,11,13,14,15]
# Un par de anclajes por pose, desde el pie más lejano al más cercano.
# El dobladillo de la túnica oculta la parte alta de cada caña.
const FEET := [
	Vector4i(130,273,197,273),Vector4i(195,260,154,284),Vector4i(185,260,144,283),Vector4i(119,281,200,272),
	Vector4i(123,258,166,275),Vector4i(200,254,132,271),Vector4i(192,265,101,266),Vector4i(208,258,121,271),
	Vector4i(125,265,193,265),Vector4i(157,279,0,0),Vector4i(161,278,0,0),Vector4i(104,266,191,265),
	Vector4i(189,255,146,271),Vector4i(108,252,197,269),Vector4i(116,270,211,261),Vector4i(99,257,201,268)
]
const SHOULDERS := [
	Vector4i(119,159,208,159),Vector4i(120,158,207,158),Vector4i(119,160,197,158),Vector4i(119,158,205,158),
	Vector4i(173,153,0,0),Vector4i(174,151,0,0),Vector4i(153,154,0,0),Vector4i(186,159,0,0),
	Vector4i(116,163,203,161),Vector4i(117,162,210,161),Vector4i(119,161,207,159),Vector4i(114,159,208,161),
	Vector4i(146,153,0,0),Vector4i(156,152,0,0),Vector4i(149,155,0,0),Vector4i(144,152,0,0)
]
const CLASPS := [Vector2i(164,198),Vector2i(167,196),Vector2i(160,196),Vector2i(164,200),
	Vector2i(157,181),Vector2i(156,180),Vector2i(164,180),Vector2i(149,184)]
var _spec: Dictionary
var _pieces := {}
var _sources := {}
var _models := {}
var _gloves := {}
var _cast_hands := {}
var _cast_sleeves := {}
var _heads := []
var _faces := {}

func setup() -> bool:
	_spec = JSON.parse_string(FileAccess.get_file_as_string(INDEX))
	var atlas: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://Assets/Wizards/atlases.json"))[0]
	if not _valid(_spec.Body) or atlas.Width != _spec.Width or atlas.Height != _spec.Height:
		return false
	for p in _spec.Pieces:
		if not _valid(p.Frames) or p.get("GripOffsets",HAND).size()!=16:
			return false
		if p.Slot == 3 and (p.get("CastOrigins",[]).size()!=4 or p.Frames.has(null)):
			return false
		_pieces[Vector2i(int(p.Slot),int(p.Family) if p.get("Family") else 0)] = p
	for s in 4:
		for f in 9:
			if not _pieces.has(Vector2i(s,f)):
				return false
	for i in 16:
		var eyes: Array = atlas.EyeAnchors[i]
		var point := Vector2(157,124)
		if eyes.size() == 2:
			point = Vector2((eyes[0].AnchorX+eyes[1].AnchorX)*0.5,eyes[0].AnchorY-8)
		elif eyes.size() == 1:
			point = Vector2(eyes[0].AnchorX+(26 if i<8 else -26),eyes[0].AnchorY-8)
		_heads.append(Vector2i(point.round()))
	return true

func _valid(frames: Array) -> bool:
	if frames.size()!=16:
		return false
	for r in frames:
		if r and (r.Width<=0 or r.Height<=0 or r.X<0 or r.Y<0 or r.AtX<0 or r.AtY<0 or
				r.AtX+r.Width>_spec.Width or r.AtY+r.Height>_spec.Height):
			return false
	return true

func _pixels(path: String) -> Image:
	if _sources.has(path):
		var hit: Image = _sources[path]
		_sources.erase(path)
		_sources[path] = hit
		return hit
	var image := Image.new()
	if image.load_webp_from_buffer(FileAccess.get_file_as_bytes(path)) != OK:
		push_error("No se pudo leer "+path)
		return null
	image.convert(Image.FORMAT_RGBA8)
	var groups := []
	if path == _spec.Texture:
		groups.append(_spec.Body)
	for p in _spec.Pieces:
		if p.get("Texture",_spec.Texture) == path:
			groups.append(p.Frames)
	for frames in groups:
		for r in frames:
			if r and (r.X+r.Width>image.get_width() or r.Y+r.Height>image.get_height()):
				push_error("Recorte fuera de "+path)
				return null
	if _sources.size()>=5:
		for k in _sources.keys():
			if k != _spec.Texture:
				_sources.erase(k)
				break
	_sources[path] = image
	return image

func _part(slot: int, kind: int, tiers: Vector4i, families: Vector4i) -> Dictionary:
	var f: int = families[slot] if tiers[slot] else CLASS_FAMILY[kind]
	# Los petos mixtos tampoco reutilizan la túnica azul de la ranura vacía.
	if slot == 2 and tiers.z and f == Art.Family.MIXED:
		f = [Art.Family.COLD,Art.Family.SHIELD,Art.Family.WATER,Art.Family.WATER,Art.Family.ARCANE][tiers.z-1]
	return _pieces[Vector2i(slot,f)]

func _offset(chest: Dictionary, i: int) -> Vector2i:
	if not chest.has("GripOffsets"):
		return Vector2i.ZERO
	var d = chest.GripOffsets[i]
	return Vector2i(d.X,d.Y)

func _cell(i: int) -> Vector2i:
	return Vector2i(Vector2(i%4,int(i/4))*Vector2(_spec.Width,_spec.Height)/4.0+Vector2(0.5,0.5))

func _hand(chest: Dictionary, i: int) -> Vector2i:
	return Vector2i(HAND[i].x,HAND[i].y)+_offset(chest,i)

func _base_grip(kind: int, i: int, width: int) -> Vector2i:
	var grip: Vector2i = BASE_GRIP[kind]
	if HAND[i].z>0:
		grip.x = width-grip.x
	return grip

func _angle(i: int, id: int) -> int:
	# El giro de lanzamiento no debe cortar los remates en la celda contigua.
	var cast := i%4 == 3
	var side: int = HAND[i].z
	var degrees := 30 if cast else 25
	if id == Weapons.Form.SPARK:
		degrees = 34 if cast else 28
	elif id in [Weapons.Form.MACE,Weapons.Form.MAUL,Weapons.Form.TIDE]:
		degrees = 19 if cast else 16
	elif id == Weapons.Form.SABRE:
		degrees = 22 if cast else 19
	elif id in [Weapons.Form.TREE,Weapons.Form.ORBIT]:
		degrees = 23 if cast else 20
	# De espaldas, la mano derecha está más cerca del borde del atlas.
	if side>0 and i in [8,9,11,15]:
		degrees -= 10 if i == 11 else 7
	return side*degrees

func tips(kind: int, tiers: Vector4i, families: Vector4i) -> PackedVector2Array:
	var chest := _part(2,kind,tiers,families)
	var weapon := _part(3,kind,tiers,families)
	var result := PackedVector2Array()
	for i in 16:
		var hand := _hand(chest,i)
		if tiers.w:
			var id := Weapons.form(tiers.w-1,families.w)
			var data: Array = Weapons.MODELS[id]
			var a := _angle(i,id)
			var local := Vector2(data[0]*signi(a),data[1])*float(data[2])
			result.append(Vector2(hand)+local.rotated(deg_to_rad(a)))
		else:
			var r = weapon.Frames[i]
			var top := hand-_base_grip(kind,i,r.Width)
			if i%4 == 3:
				var cast = weapon.CastOrigins[int(i/4)]
				var shift := _cell(i)+top-Vector2i(r.AtX,r.AtY)
				result.append(Vector2(cast.AnchorX,cast.AnchorY)+Vector2(shift))
			else:
				result.append(Vector2(top)+Vector2(r.Width*0.5,minf(20,r.Height*0.1)))
	return result

func _paint(target: Image, part: Dictionary) -> void:
	var source := _pixels(part.get("Texture",_spec.Texture))
	for i in 16:
		var r = part.Frames[i]
		if not r:
			continue
		var crop := Rect2i(r.X,r.Y,r.Width,r.Height)
		var pos := Vector2i(r.AtX,r.AtY)
		# La capucha original contiene parte del índice y del pulgar.
		# Sus recortes terminan ahora en el borde del ala.
		if part.Slot == Art.Slot.HAT:
			if i == 7:
				crop.size.y = clampi(_cell(i).y+135-pos.y,0,crop.size.y)
			elif i == 11:
				var skip := clampi(_cell(i).x+78-pos.x,0,crop.size.x)
				crop.position.x += skip
				crop.size.x -= skip
				pos.x += skip
		if crop.has_area():
			target.blend_rect(source,crop,pos)

func _sleeves(target: Image, chest: Dictionary) -> void:
	# La parte alta de estas mangas también faltaba bajo el ala. Completar
	# la tela por detrás de la túnica y conservar su bordado por delante.
	var family := int(chest.Family) if chest.get("Family") else 0
	for i: int in [7,11]:
		var key := Vector2i(i,family)
		if not _cast_sleeves.has(key):
			_cast_sleeves[key] = Hands.sleeve(i,family)
		_stamp(target,i,Vector2i(204,151) if i==7 else Vector2i(91,127),_cast_sleeves[key])

func _cast(target: Image) -> void:
	for row in 4:
		var i := 4*row+3
		if not _cast_hands.has(i):
			_cast_hands[i] = Hands.casting(i)
		_stamp(target,i,CAST_PALMS[row],_cast_hands[i])

func _face(target: Image, kind: int) -> void:
	var source := _pixels(_spec.Texture)
	for i in 16:
		var r = _spec.Body[i]
		if not r:
			continue
		var key := Vector2i(kind,i)
		if not _faces.has(key):
			var face := source.get_region(Rect2i(r.X,r.Y,r.Width,r.Height))
			if kind:
				for y in range(19,face.get_height()):
					for x in face.get_width():
						var c := face.get_pixel(x,y)
						if c.a>0 and c.s<0.6:
							face.set_pixel(x,y,c*BEARD[kind])
			_faces[key] = face
		target.blend_rect(_faces[key],Rect2i(0,0,r.Width,r.Height),Vector2i(r.AtX,r.AtY))

func _model(slot: int, tier: int, f: int, stage: int, view: int) -> Dictionary:
	var key := Vector4i(slot,tier,f,stage*1000+view)
	if _models.has(key):
		return _models[key]
	var art := ""
	var origin := Vector2i(42,40)
	var size := Vector2i(84,80)
	var flip := view<0
	match slot:
		0: art = Clothes.boot(f,tier,stage,absi(view))
		1:
			art = Clothes.hat(f,tier,stage,absi(view))
			origin = Vector2i(98,104)
			size = Vector2i(196,156)
		2: art = Clothes.clasp(f,tier,stage) if view == 0 else Clothes.shoulder(f,tier,stage)
		3:
			var id := Weapons.form(tier,f)
			art = Art._at(Weapons.model(tier,f,stage),0,0,Weapons.MODELS[id][2],absi(view))
			origin = Vector2i(118,156)
			size = Vector2i(236,250)
	var scale: float = [1.0,0.87,0.79,1.0][slot]
	var graphic := Art._at(art,origin.x,origin.y,scale)
	var img := Image.new()
	var svg := Art._document(tier,f,graphic,size)
	if tier == Art.Tier.MYTHIC:
		# En la figura el metal recoge los tonos oscuros de la tela.
		for index in 4:
			svg = svg.replace("#"+Art.STEEL[tier][index],"#"+Art.TINT[f][index])
	svg = svg.replace("#100f26","#130e18")
	if img.load_svg_from_string(svg) != OK:
		push_error("Dibujo de equipamiento inválido")
		return {}
	if flip:
		img.flip_x()
	var rect := img.get_used_rect()
	var model := {"image":img.get_region(rect),"offset":rect.position-origin}
	if _models.size()>=CACHE_LIMIT:
		_models.erase(_models.keys()[0])
	_models[key] = model
	return model

func _stamp(target: Image, i: int, point: Vector2i, model: Dictionary) -> void:
	var part: Image = model.image
	var start := _cell(i)
	var pos: Vector2i = point+model.offset
	var bounds := Rect2i(Vector2i.ZERO,Vector2i(313,313))
	var clip := Rect2i(pos,part.get_size()).intersection(bounds)
	if clip.has_area():
		target.blend_rect(part,Rect2i(clip.position-pos,clip.size),start+clip.position)

func _boots(target: Image, tiers: Vector4i, families: Vector4i, stages: Vector4i) -> void:
	for i in 16:
		var pair: Vector4i = FEET[i]
		var view: int = [-1,-2,-3,2][int(i/4)]
		_stamp(target,i,Vector2i(pair.x,pair.y),_model(0,tiers.x-1,families.x,stages.x,view))
		if pair.z:
			var other := -view if absi(view)!=2 else view
			_stamp(target,i,Vector2i(pair.z,pair.w),_model(0,tiers.x-1,families.x,stages.x,other))

func _torso(target: Image, chest: Dictionary, tiers: Vector4i, families: Vector4i, stages: Vector4i) -> void:
	# La túnica (incluidas las mangas) pertenece a la familia elegida.
	# Solo se monta una. Los herrajes de esa misma pieza dependen de la calidad.
	_sleeves(target,chest)
	_paint(target,chest)
	for row in 4:
		for rect: Rect2i in CAST_MASKS[row]:
			target.fill_rect(Rect2i(_cell(4*row+3)+rect.position,rect.size),Color(0,0,0,0))
	if not tiers.z:
		return
	var left := _model(2,tiers.z-1,families.z,stages.z,-1)
	var right := _model(2,tiers.z-1,families.z,stages.z,1)
	for i in 16:
		var pair: Vector4i = SHOULDERS[i]
		var first_left := i<4 or i>=8
		_stamp(target,i,Vector2i(pair.x,pair.y),left if first_left else right)
		if pair.z:
			_stamp(target,i,Vector2i(pair.z,pair.w),right)
	var clasp := _model(2,tiers.z-1,families.z,stages.z,0)
	for j in 8:
		_stamp(target,j if j<4 else j+4,CLASPS[j],clasp)

func _glove(i: int, angle: int, chest: Dictionary) -> Dictionary:
	var view := Hands.View.PALM
	if i in BACK_OF_HAND:
		# En reposo, las mangas de Vida y Fuego caen hacia abajo de espaldas.
		var low_sleeve: bool = i == 8 and chest.get("Family") in [Art.Family.LIFE,Art.Family.FIRE]
		if i%4 == 2 or low_sleeve:
			view = Hands.View.LOWERED
		else:
			view = Hands.View.BACK if i<12 else Hands.View.PROFILE
	var key := Vector3i(HAND[i].z,angle,view)
	if not _gloves.has(key):
		_gloves[key] = Hands.glove(angle,HAND[i].z,view)
	return _gloves[key]

# La túnica incluye la palma y la manga. El mango se apoya sobre la palma
# y los dedos vuelven a cruzar por delante, incluso con la ranura vacía.
func _hold(target: Image, kind: int, tiers: Vector4i, families: Vector4i, stage: int, poses: Array) -> void:
	var chest := _part(2,kind,tiers,families)
	var weapon := _part(3,kind,tiers,families)
	var source := _pixels(weapon.get("Texture",_spec.Texture)) if not tiers.w else null
	for i: int in poses:
		var pos := _hand(chest,i)
		var angle := 0
		if tiers.w:
			angle = _angle(i,Weapons.form(tiers.w-1,families.w))
			_stamp(target,i,pos,_model(3,tiers.w-1,families.w,stage,angle))
		else:
			var r = weapon.Frames[i]
			var start := _cell(i)+pos-_base_grip(kind,i,r.Width)
			target.blend_rect(source,Rect2i(r.X,r.Y,r.Width,r.Height),start)
		_stamp(target,i,pos,_glove(i,angle,chest))

# x botas, y cabeza, z torso, w arma. Calidad 0 significa ranura vacía.
func compose(kind: int, tiers: Vector4i, families: Vector4i, stages: Vector4i) -> Image:
	var target := Image.create_empty(int(_spec.Width),int(_spec.Height),false,Image.FORMAT_RGBA8)
	if tiers.x:
		_boots(target,tiers,families,stages)
	else:
		_paint(target,_part(0,kind,tiers,families))
	_torso(target,_part(2,kind,tiers,families),tiers,families,stages)
	_hold(target,kind,tiers,families,stages.w,range(4,16))
	_face(target,kind)
	if tiers.y:
		for i in 16:
			var view: int = [0,1,2,-1][int(i/4)]
			_stamp(target,i,_heads[i],_model(1,tiers.y-1,families.y,stages.y,view))
	else:
		_paint(target,_part(1,kind,tiers,families))
	# Los dedos extendidos y el puño frontal se adelantan al ala.
	_cast(target)
	_hold(target,kind,tiers,families,stages.w,range(4))
	return target

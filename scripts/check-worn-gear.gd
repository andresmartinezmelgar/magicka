extends SceneTree
## Verifica el mismo compositor usado por WizardOutfitParts. No requiere .NET.
const Ground = preload("res://Menus/Equipment/GroundItem.gd")
const Wardrobe = preload("res://Menus/Equipment/WornGear.gd")
const Weapons = preload("res://Menus/Equipment/RelicWeapons.gd")
const Art = preload("res://Menus/Equipment/Relics.gd")
var w := Wardrobe.new()
var checks := 0
var failed := 0

func check(ok: bool, label: String) -> void:
	checks += 1
	if not ok:
		failed += 1
		if failed <= 6:
			push_error(label)

func covered(model: Dictionary, pos: Vector2i) -> bool:
	var image: Image = model.image
	var local: Vector2i = pos-model.offset
	return Rect2i(Vector2i.ZERO,image.get_size()).has_point(local) and image.get_pixelv(local).a>0.1

func _mounts(tier: int, f: int, stage: int) -> void:
	var id := Weapons.form(tier,f)
	for c in 9:
		var chest: Dictionary = w._pieces[Vector2i(2,c)]
		var tips := w.tips(0,Vector4i(0,0,5,tier+1),Vector4i(0,0,c,f))
		for i in 16:
			var grip: Vector3i = w.HAND[i]
			var pos := Vector2i(grip.x,grip.y)+w._offset(chest,i)
			var model := w._model(3,tier,f,stage,w._angle(i,id))
			var rect := Rect2i(pos+model.offset,model.image.get_size())
			var label := "arma %d, calidad %d, etapa %d, peto %d, pose %d" % [f,tier,stage,c,i]
			check(Rect2i(1,1,311,311).encloses(rect),"Borde de celda · "+label)
			check(covered(model,Vector2i.ZERO),"Empuñadura · "+label)
			check(covered(model,Vector2i(tips[i].round())-pos),"Origen de hechizo · "+label)

# Comprobar el resultado después de superponer la ropa, la mano y el gorro.
# Que el modelo aislado tenga píxeles en el origen no garantiza el agarre.
func _grip(kind: int, c: int, tier: int, f: int, stage: int) -> void:
	var tiers := Vector4i(1 if kind else 0,0,5 if c else 0,tier)
	var families := Vector4i(0,0,c,f)
	var chest := w._part(2,kind,tiers,families)
	var weapon := w._part(3,kind,tiers,families)
	var outfit := w.compose(kind,tiers,families,Vector4i.ONE*stage)
	var tips := w.tips(kind,tiers,families)
	for i in 16:
		var label := "clase %d, peto %d, arma %d/%d, pose %d" % [kind,c,tier,f,i]
		var hand := w._hand(chest,i)
		var center := w._cell(i)+hand
		var source: Image
		var origin: Vector2i
		var angle := 0
		if tier:
			angle = w._angle(i,Weapons.form(tier-1,f))
			var model := w._model(3,tier-1,f,stage,angle)
			source = model.image
			origin = -model.offset
		else:
			var r = weapon.Frames[i]
			source = w._pixels(weapon.get("Texture",w._spec.Texture))
			var grip := w._base_grip(kind,i,r.Width)
			origin = Vector2i(r.X,r.Y)+grip
			var rect := Rect2i(hand-grip,Vector2i(r.Width,r.Height))
			check(Rect2i(1,1,311,311).encloses(rect),"Borde sin arma · "+label)
			if i%4==3:
				var tip := Vector2i(tips[i].round())-hand
				check(source.get_pixelv(origin+tip).a>0.95,"Foco sin arma · "+label)
		# Muestrear el mango por encima y por debajo del puño y en la
		# abertura de los dedos. Admitir el redondeo de la mezcla de alfa.
		var opening := Vector2(-1.5,14.5) if i in w.BACK_OF_HAND else Vector2(2.5,6.5)
		var side: int = w.HAND[i].z
		for p in [Vector2(0,-17),opening,Vector2(0,17)]:
			var d := Vector2i(Vector2(-side*p.x,p.y).rotated(deg_to_rad(angle)).floor())
			var raw := source.get_pixelv(origin+d)
			var color := outfit.get_pixelv(center+d)
			var delta := Vector3(raw.r-color.r,raw.g-color.g,raw.b-color.b)
			check(raw.a>0.95 and color.a>0.95 and delta.length()<0.03,"Mango tapado · "+label)
		if tier and i not in w.BACK_OF_HAND:
			var straight := w._glove(i,0,chest)
			var joint := Vector2i(10 if side<0 else -11,-4)
			var thumb: Color = straight.image.get_pixelv(joint-straight.offset)
			check(thumb.a>0.95 and outfit.get_pixelv(center+joint)==thumb,"Gira la base del pulgar · "+label)
		var glove := w._glove(i,angle,chest)
		for p in [Vector2(0,-8),Vector2(-2,3)]:
			var d := Vector2i(Vector2(-side*p.x,p.y).rotated(deg_to_rad(angle)).floor())
			var finger: Color = glove.image.get_pixelv(d-glove.offset)
			check(finger.a>0.95 and outfit.get_pixelv(center+d)==finger,"Dedos tapados · "+label)

# Cinco yemas y muñeca en las cuatro poses de lanzamiento. Estas coordenadas
# del sprite final son independientes del recorte de cada modelo.
const FREE_HAND := [
	[Vector2i(222,148),Vector2i(249,141),Vector2i(258,152),Vector2i(256,165),Vector2i(248,175),Vector2i(222,166)],
	[Vector2i(222,150),Vector2i(248,141),Vector2i(258,151),Vector2i(257,164),Vector2i(248,175),Vector2i(222,166)],
	[Vector2i(73,88),Vector2i(61,72),Vector2i(49,70),Vector2i(40,79),Vector2i(39,92),Vector2i(62,107)],
	[Vector2i(94,154),Vector2i(76,146),Vector2i(67,153),Vector2i(68,163),Vector2i(73,171),Vector2i(93,165)]
]

func _casting(reference: Image) -> void:
	for chest in 9:
		for hat in range(-1,9):
			var tiers := Vector4i(0,0 if hat<0 else (1 if hat==0 else 5),5 if chest else 0,0)
			var outfit := w.compose(0,tiers,Vector4i(0,maxi(hat,0),chest,0),Vector4i.ONE*4)
			for row in 4:
				var origin := w._cell(row*4+3)
				for p: Vector2i in FREE_HAND[row]:
					var color := outfit.get_pixelv(origin+p)
					check(color.a>0.95 and color==reference.get_pixelv(origin+p),
						"Mano cortada · gorro %d, peto %d, vista %d, punto %s" % [hat,chest,row,p])
			for p in [Vector2i(214,148),Vector2i(70,111),Vector2i(80,121)]:
				var i := 7 if p.x>200 else 11
				check(outfit.get_pixelv(w._cell(i)+p).a>0.95,"Hueco en la manga · %d/%d %s" % [hat,chest,p])

func _initialize() -> void:
	if not w.setup():
		push_error("Piezas incompletas")
		quit(1)
		return
	var reference := w.compose(0,Vector4i.ZERO,Vector4i.ZERO,Vector4i.ZERO)
	_casting(reference)
	# Si se pinta una pieza predeterminada debajo, alterar su atlas cambia
	# la imagen equipada. Comparar la hoja completa, incluidas las 16 poses.
	var dressed := w.compose(0,Vector4i.ONE*4,Vector4i.ONE*3,Vector4i.ZERO)
	for key in [Vector2i(0,0),Vector2i(0,3),Vector2i(1,0),Vector2i(2,0),Vector2i(3,0)]:
		var original: Dictionary = w._pieces[key]
		var empty := original.duplicate(true)
		empty.Frames.fill(null)
		w._pieces[key] = empty
		var changed := w.compose(0,Vector4i.ONE*4,Vector4i.ONE*3,Vector4i.ZERO)
		check(dressed.get_data()==changed.get_data(),"Pieza de fondo visible "+str(key))
		w._pieces[key] = original
	var plain := reference.get_region(Rect2i(0,0,313,313)).get_data()
	var forms := {}
	for t in 5:
		for f in (range(1,9) if t>=3 else [0]):
			forms[Weapons.form(t,f)] = true
			for stage in 5:
				_mounts(t,f,stage)
			for c in 9:
				_grip(0,c,t+1,f,4 if c%2 else 0)
			var drop := Ground.new()
			drop.present(3,t,f)
			check(drop.texture==Art.icon(Vector4i(3,t,f,0)),"Modelo del suelo distinto %d/%d" % [t,f])
			drop.free()
			var icon := Art.icon(Vector4i(3,t,f,0)).get_image()
			var bounds := icon.get_used_rect()
			check(Rect2i(1,1,158,158).encloses(bounds),"Icono recortado %d/%d" % [t,f])
	for slot in 4:
		var tiers := Vector4i.ZERO
		tiers[slot] = 1
		var worn := w.compose(0,tiers,Vector4i.ZERO,Vector4i.ZERO)
		check(worn.get_region(Rect2i(0,0,313,313)).get_data()!=plain,"Plata invisible "+str(slot))
		var levels := {}
		for stage in 5:
			var family := Vector4i.ZERO
			family[slot] = 3
			var item := w.compose(0,tiers*5,family,Vector4i.ONE*stage)
			var frame := item.get_region(Rect2i(0,0,313,313))
			levels[frame.get_data().hex_encode().sha256_text()] = true
		check(levels.size()==5,"Una etapa de mejora sin cambios en la ranura "+str(slot))
		for tier in [4,5]:
			tiers[slot] = tier
			var profiles := {}
			for f in range(1,9):
				var family := Vector4i.ZERO
				family[slot] = f
				var img := w.compose(0,tiers,family,Vector4i.ZERO).get_region(Rect2i(0,0,313,313))
				img.resize(96,96,Image.INTERPOLATE_LANCZOS)
				var mask := PackedByteArray()
				for y in 96:
					for x in 96:
						mask.append(1 if img.get_pixel(x,y).a>=0.5 else 0)
				var footprint := mask.hex_encode().sha256_text()
				check(not profiles.has(footprint),"Misma silueta %d/%d, familia %d y %s" % [slot,tier,f,profiles.get(footprint)])
				profiles[footprint] = f
	var faces := {}
	for kind in 5:
		for c in 9:
			_grip(kind,c,0,0,0)
		var mixed := w.compose(kind,Vector4i(1,4,5,5),Vector4i(0,8,2,7),Vector4i(0,1,3,4))
		for i in 16:
			var region := mixed.get_region(Rect2i(w._cell(i),Vector2i(313,313)))
			check(region.get_used_rect().size.y>180,"Pose vacía %d/%d" % [kind,i])
		faces[mixed.get_region(Rect2i(142,140,41,26)).get_data().hex_encode().sha256_text()] = true
	check(faces.size()==5,"La plantilla pierde la barba de clase")
	check(forms.size()==11,"Faltan modelos de arma")
	check(w.compose(0,Vector4i.ZERO,Vector4i.ZERO,Vector4i.ZERO).get_data()==reference.get_data(),"Desequipar deja piezas")
	check(w._models.size()<=w.CACHE_LIMIT and w._sources.size()<=5,"La caché crece sin límite")
	print("WORN_GEAR checks=",checks," errors=",failed," forms=",forms.size()," classes=",faces.size())
	quit(1 if failed>0 else 0)

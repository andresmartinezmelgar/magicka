extends SceneTree
## Verifica el mismo compositor usado por WizardOutfitParts. No requiere .NET.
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

func _initialize() -> void:
	if not w.setup():
		push_error("Piezas incompletas")
		quit(1)
		return
	var reference := w.compose(0,Vector4i.ZERO,Vector4i.ZERO,Vector4i.ZERO)
	var plain := reference.get_region(Rect2i(0,0,313,313)).get_data()
	var forms := {}
	for t in 5:
		for f in (range(1,9) if t>=3 else [0]):
			forms[Weapons.form(t,f)] = true
			for stage in 5:
				_mounts(t,f,stage)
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

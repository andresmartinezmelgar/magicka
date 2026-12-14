extends "res://Menus/Equipment/RelicDrawing.gd"
## Ilustraciones vectoriales de equipo. Una textura por diseño, compartida
## por las fichas, las posiciones y la barra. El nivel se dibuja aparte.
const Inlays = preload("res://Menus/Equipment/RelicInlays.gd")
const Clothing = preload("res://Menus/Equipment/RelicClothing.gd")
const Weapons = preload("res://Menus/Equipment/RelicWeapons.gd")
const Rings = preload("res://Menus/Equipment/RelicRings.gd")
const SLOTS := ["Botas","Gorro","Pecho","Arma","Anillo de oro","Anillo mágico"]
const NAMES := ["Mixto","Vida","Escudo","Fuego","Agua","Frío","Rayo","Arcano","Tierra"]
const RANKS := ["Plata","Oro","Platino","Diamante","Mítico"]
const METAL := ["c4cbd7","efc061","68e6c6","70bfff","d49bff"]
const COLORS := ["d5d7f3","5eea86","ffe26a","ff7141","38a7ff","9af6ff","e984ff","a98aff","e8a65d"]
# Luz, faceta, base y sombra profunda de cada material.
const STEEL := [
	["f6fbff","b4c6dc","687f9e","334058"], ["fffbd3","ffce53","ba671e","643018"],
	["ecfff8","77f9d7","289c99","184e66"], ["f1ffff","7aceff","406ae0","26347c"],
	["fff2ff","e2a2ff","914ce0","411780"]
]
const TINT := [
	["fff7db","b1b8da","53567e","212141"], ["f3ffac","71ed77","158164","0b393a"],
	["fffadb","ffdb50","cc8022","79352b"], ["fff295","ff7c28","df253a","650f37"],
	["c7fffc","3cc8ff","1461e1","142467"], ["faffff","a2f9ff","45abd3","234e94"],
	["fff6a0","f6acff","c03cee","5919a9"], ["f6dcff","c091ff","774bf2","382175"],
	["ffe4a0","dd995a","a35029","4d2730"], ["f5f8ff","b5c5de","506786","202343"]
]
static var _images: Dictionary = {}
static var _emblems: Dictionary = {}

static func icon(style: Vector4i) -> Texture2D:
	var key := Vector3i(style.x,style.y,style.z)
	if not _images.has(key):
		var svg := _document(style.y,style.z,_piece(style.x,style.y,style.z))
		_images[key] = _raster(svg,1.25)
	return _images[key]

static func emblem(family: int) -> Texture2D:
	if not _emblems.has(family):
		_emblems[family] = _raster(_document(0,family,_seal(family,64,64,59)),0.5)
	return _emblems[family]

static func _raster(svg: String, scale: float) -> ImageTexture:
	var image := Image.new()
	if image.load_svg_from_string(svg,scale) != OK:
		push_error("Error en el dibujo de equipo")
		return null
	image.generate_mipmaps()
	return ImageTexture.create_from_image(image)

static func _ramp(key: String, colors: Array) -> String:
	return '<linearGradient id="%s" x1="20%%" y1="0%%" x2="78%%" y2="100%%">' % key + \
		'<stop stop-color="#%s"/><stop offset=".34" stop-color="#%s"/>' % [colors[0],colors[1]] + \
		'<stop offset=".68" stop-color="#%s"/><stop offset="1" stop-color="#%s"/></linearGradient>' % [colors[2],colors[3]]

static func _document(tier: int, family: int, art: String, size := Vector2i(128,128)) -> String:
	var trim: Array = STEEL[1] if tier == Tier.MYTHIC else STEEL[tier]
	var svg := '<svg xmlns="http://www.w3.org/2000/svg" width="%s" height="%s" viewBox="0 0 %s %s"><defs>' % [size.x,size.y,size.x,size.y]
	svg += _ramp("metal",STEEL[tier]) + _ramp("trim",trim) + _ramp("enamel",TINT[family]) + _ramp("gold",STEEL[1])
	svg += '</defs><g stroke-linejoin="round" stroke-linecap="round">' + art + '</g></svg>'
	for i in 4:
		svg = svg.replace("@e"+str(i),"#"+TINT[family][i]).replace("@m"+str(i),"#"+STEEL[tier][i]).replace("@t"+str(i),"#"+trim[i])
	return svg

static func _piece(slot: int, tier: int, family: int) -> String:
	match slot:
		Slot.BOOTS: return Clothing.boots(tier,family)
		Slot.HAT: return Clothing.hat(tier,family)
		Slot.CHEST: return Clothing.chest(tier,family)
		Slot.STAFF: return Weapons.icon(tier,family)
		_: return Rings.ring(tier,family,slot==Slot.SIGNET)

# Las mejoras comparten capas entre calidades. En los modelos elementales
# ItemPlate añade el destello de +10 sin otra textura por familia.
static var _ornaments: Dictionary = {}

static func ornament(slot: int, level: int, family: int = Family.MIXED, tier: int = Tier.MYTHIC) -> Texture2D:
	if level < 3 or family == Family.SEALED:
		return null
	if slot == Slot.STAFF:
		var step := 4 if level == 10 else floori(level/3.0)
		var pattern := Weapons.form(tier,family)
		var weapon_key := Vector3i(slot,step,pattern)
		if not _ornaments.has(weapon_key):
			_ornaments[weapon_key] = _raster(_document(1,2,Weapons.icon(tier,family,step)),1.0)
		return _ornaments[weapon_key]
	var classic := family == Family.MIXED
	var stage := 4 if classic and level == 10 else mini(3,floori(level/3.0))
	var model := Slot.RING if slot == Slot.SIGNET else slot
	var key := Vector3i(model,stage,family)
	if not _ornaments.has(key):
		var finish := Tier.SILVER if stage == 1 else Tier.GOLD
		var art := _filigree(model,stage) if classic else Inlays.draw(model,family,stage)
		_ornaments[key] = _raster(_document(finish,Family.SHIELD,art),1.25 if classic else 0.75)
	return _ornaments[key]

static func _filigree(slot: int, stage: int) -> String:
	var art := ""
	match slot:
		Slot.BOOTS:
			art = _p("M40 77 48 69 57 74 52 83 44 86Z",MET)
			art += _line("M17 96 37 100 44 95 73 104 108 99","@m0",3)
			if stage >= 2:
				art += _p("M42 70Q17 73 4 43L20 50 9 29Q31 34 42 70Z",MET)
				art += _line("M17 38 35 62 19 54","@m0",2.5)
			if stage >= 3:
				art += _p("M76 83 99 63 96 76 114 74 106 88 85 94Z",MET)
				art += _flare(99,79,10)
		Slot.HAT:
			art = _p("M92 29 99 16 114 22 119 46 107 34Z",MET)
			art += _line("M99 24 110 27 114 35","@m0")
			if stage >= 2:
				art += _p("M36 72Q7 60 8 22L20 34 18 10Q41 29 32 48L42 42Z",MET)
				art += _line("M22 28 29 58 16 42","@m0",2.5)
			if stage >= 3:
				art += _p("M20 88Q61 112 108 87L98 100Q60 119 28 102Z",MET)
				art += _flare(66,104,10)
		Slot.CHEST:
			art = _p("M44 97 64 105 84 97 64 118Z",MET)
			if stage >= 2:
				art += _mirror(_p("M32 57 11 43 4 16 22 29 26 15 38 39Z",MET))
				art += _mirror(_line("M11 27 28 47 28 32","@m0",2.6))
			if stage >= 3:
				art += _mirror(_p("M64 99 39 85 24 63 42 69 53 83 64 88Z",MET))
				art += _flare(64,95,11)
		Slot.SIGNET, Slot.RING:
			art = _p("M43 99 64 104 85 99 80 114 64 123 48 114Z",MET)
			art += _line("M50 104 64 113 78 104","@m0",3)
			if stage >= 2:
				art += _mirror(_p("M36 94Q8 88 5 44L17 58 13 34 31 62 26 69 36 66Z",MET))
				art += _mirror(_line("M14 61 28 81 26 74","@m0",2.6))
			if stage >= 3:
				art += _mirror(_p("M64 106 44 107 30 88 44 92 38 79 56 90Z",MET))
				art += _p("M64 85 77 99 64 113 51 99Z",GOLD)
				art += _flare(64,99,10)
	if stage == 4:
		art += _mirror(_p("M12 14 20 24 12 35 4 24Z",GOLD))
		art += _mirror(_flare(12,24,8))
	return art

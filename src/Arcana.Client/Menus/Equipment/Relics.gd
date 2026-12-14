extends RefCounted
## Ilustraciones vectoriales de equipo. Una textura por diseño, compartida
## por las fichas, las posiciones y la barra. El nivel se dibuja aparte.
enum Slot { BOOTS, HAT, CHEST, STAFF, SIGNET, RING }
enum Family { MIXED, LIFE, SHIELD, FIRE, WATER, COLD, LIGHTNING, ARCANE, EARTH, SEALED }
enum Tier { SILVER, GOLD, PLATINUM, DIAMOND, MYTHIC }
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

static func _document(tier: int, family: int, art: String) -> String:
	var trim: Array = STEEL[1] if tier == Tier.MYTHIC else STEEL[tier]
	var svg := '<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128"><defs>'
	svg += _ramp("metal",STEEL[tier]) + _ramp("trim",trim) + _ramp("enamel",TINT[family]) + _ramp("gold",STEEL[1])
	svg += '</defs><g stroke-linejoin="round" stroke-linecap="round">' + art + '</g></svg>'
	for i in 4:
		svg = svg.replace("@e"+str(i),"#"+TINT[family][i]).replace("@m"+str(i),"#"+STEEL[tier][i]).replace("@t"+str(i),"#"+trim[i])
	return svg

static func _p(path: String, fill: String, stroke := "#100f26", width := 2.8) -> String:
	return '<path d="%s" fill="%s" stroke="%s" stroke-width="%s"/>' % [path,fill,stroke,width]

static func _line(path: String, ink: String, weight := 2.1) -> String:
	return _p(path,"none",ink,weight)

static func _spot(x: float, y: float, r: float, fill: String, stroke := "none", weight := 1.8) -> String:
	return '<circle cx="%s" cy="%s" r="%s" fill="%s" stroke="%s" stroke-width="%s"/>' % [x,y,r,fill,stroke,weight]

static func _mirror(half: String, axis := 64) -> String:
	return half+('<g transform="translate(%s 0) scale(-1 1)">' % (2*axis))+half+'</g>'

static func _at(art: String, x: float, y: float, scale: float, rotation := 0.0) -> String:
	return '<g transform="translate(%s %s) rotate(%s) scale(%s)">' % [x,y,rotation,scale]+art+'</g>'

const MET := "url(#metal)"
const EDGE := "url(#trim)"
const CLOTH := "url(#enamel)"
const GOLD := "url(#gold)"
const VOID := "#100f26"

# El perfil de la piedra es también el glifo de la familia. En particular,
# una gota, una estrella de seis puntas y un rayo siguen siendo distintos sin color.
static func _seal(family: int, x: float, y: float, radius: float) -> String:
	var shape := ""
	var cut := ""
	match family:
		Family.MIXED:
			shape = "M0-15 5-6 14-2 7 6 6 13-6 13-7 6-14-2-5-6Z"
			cut = _p("M0-10 4 0 0 9-4 0Z","@e0","@e3",1.3)
		Family.LIFE:
			shape = "M0 14Q-19 8-11-8L-5-3Q-7-10 0-15Q7-10 5-3L11-8Q19 8 0 14Z"
			cut = _line("M0-6V8M-7 0 0 6 7 0","@e0",2.4)
		Family.SHIELD:
			shape = "M0-14 14-9 12 4 7 11 0 15-7 11-12 4-14-9Z"
			cut = _p("M0-9 9-6 7 4 0 10Z","@e3","@e0",1.6)+_line("M0-9-9-6-7 4 0 10","@e0",1.6)
		Family.FIRE:
			shape = "M-2 15C-16 13-16 0-10-6L-8 1Q1-5-3-16Q7-13 8-3L11-7C19 7 9 15-2 15Z"
			cut = _p("M-1 12Q-8 10-5 3L-2 6 3-5Q3 0 7 5Q8 11-1 12Z","@e0","none")
		Family.WATER:
			shape = "M0-16C-3-10-13-3-13 4A13 12 0 0 0 13 4C13-3 3-10 0-16Z"
			cut = _line("M-8 2Q-10 9-2 11M-4-3-2-6","@e0",2.9)
		Family.COLD:
			shape = "M0-16 4-7 13-9 9 0 14 9 4 7 0 16-4 7-14 9-9 0-13-9-4-7Z"
			cut = _line("M0-11V11M-9-6 9 6M9-6-9 6","@e0",2)
		Family.LIGHTNING:
			shape = "M2-15 13-15 5-3 13-3-6 16-2 4-13 4Z"
			cut = _p("M4-12 9-12-1 0 7 0-4 11 1 1-7 1Z","@e0","none")
		Family.ARCANE:
			shape = "M0-16 5-7 15 0 5 7 0 16-5 7-15 0-5-7Z"
			cut = _p("M-9 0Q0-10 9 0Q0 10-9 0Z","@e0","none")+_p("M0-5 3 0 0 5-3 0Z","@e3","none")
		Family.EARTH:
			shape = "M-14 6-9-9 2-14 11-8 15 6 8 13-8 13Z"
			cut = _p("M-10 6-6-6 2-10-1 0Z","@e0","none")+_p("M1 1 8-5 11 6 6 10-6 10Z","@e3","none")
		Family.SEALED:
			# El botín público solo anuncia ranura y calidad.
			return _spot(x,y,radius*0.68,MET,VOID,1.9)+_flare(x-1,y-2,radius*0.52)
	var art := _p(shape,CLOTH,VOID,4.6) + _line(shape,"@e1",1.5) + cut
	return _at(art,x,y,radius/16.0)

static func _flare(x: float,y: float,r: float) -> String:
	return _at(_p("M0-10 2-2 8 0 2 2 0 10-2 2-8 0-2-2Z","#fffdeb","none"),x,y,r*0.1)

# Aletas, ramas o plumas junto a la piedra central. Cada borde se reconoce
# por el recorte exterior, incluso en los dos anillos de la misma calidad.
static func _crest(family: int, x: float, y: float, scale: float) -> String:
	var wing: String = [
		"M-7 9-24 0-29-12-14-7-9-16Z",
		"M-6 10Q-29 10-30-14L-15-6Q-24-11-19-24Q-7-18-6 10Z",
		"M-5 12-24 0-28-16-13-10-8-19Z",
		"M-6 14Q-30 6-24-14L-17-4Q-20-17-14-24Q-12-12-5-10Z",
		"M-4 13Q-30 10-30-4Q-30-16-19-13Q-25-3-17-4Q-11-4-18-18Q-4-13-4 13Z",
		"M-7 11-30-1-18-2-27-22-12-13-10-24Z",
		"M-8 10-32-3-21-5-30-20-7-11-13-4-3 0Z",
		"M-6 12Q-36 3-22-23Q-23-8-12-8L-9-17Z",
		"M-7 10-27 4-30-9-24-17-13-11-11-20-5-17Z",
		"M-7 9-27 0-19-9-12-5-8-12Z"
	][family]
	var a := _p(wing,CLOTH,VOID,2.4)+_line("M-23-9-10 5","@e0",1.7)
	return _at(a+'<g transform="scale(-1 1)">'+a+'</g>',x,y,scale)

static func _piece(slot: int, tier: int, family: int) -> String:
	match slot:
		Slot.BOOTS: return _boots(tier,family)
		Slot.HAT: return _hat(tier,family)
		Slot.CHEST: return _chest(tier,family)
		Slot.STAFF: return _staff(tier,family)
		_: return _ring(tier,family,slot==Slot.SIGNET)

static func _boots(tier: int,family: int) -> String:
	var art := _p("M28 22 81 30 68 64Q78 81 100 80L116 93 111 106 75 110 46 100 39 110 13 106 16 75 26 60Z",CLOTH,VOID,5)
	art += _p("M25 29 60 41 45 76 16 79 25 60Z","@e3","none")
	art += _p("M28 38 49 48 43 61 24 55Z",MET)
	art += _p("M15 81 41 86 76 96 114 92 112 106 70 111 44 102 39 111 13 107Z",MET)
	art += _line("M17 98 37 102 45 96 72 105 109 100","@m0")
	art += _p("M67 93 79 72Q83 83 105 78L117 93Q92 101 67 93Z",MET)
	art += _line("M77 88Q95 94 109 85","@t0")
	art += _p("M17 78 21 59 43 65 64 54 68 67 44 84Z",EDGE)
	art += _p("M19 11 88 23 80 46 51 49 19 33Z",MET)
	art += _line("M21 19 54 30 84 29M24 28 51 39 79 38","@t0",3)
	if tier>=1:
		art += _p("M47 64 55 44 78 39 72 55Z",EDGE)
	if tier>=2:
		art += _p("M65 70 78 46 98 42 79 61 91 60 75 74Z",MET)
	if tier>=3:
		art += _crest(family,53,35,1.20)
	if tier==4:
		art += _p("M16 70 8 55 22 60 13 38 37 54 38 75Z",EDGE)
		art += _flare(99,81,8)
	art += _spot(52,36,19,EDGE,VOID,2.6)+_seal(family,52,36,16)
	return art

static func _hat(tier: int,family: int) -> String:
	var art := _p("M6 91Q15 79 32 78L51 25 87 10 114 23 118 46 101 31 82 32 96 76Q119 76 123 93Q105 117 61 115Q16 113 6 91Z","@e3",VOID,5)
	art += _p("M6 91Q18 76 50 72L101 77Q116 76 123 93Q97 104 70 106Q27 109 6 91Z",MET)
	art += _p("M12 91Q43 73 107 84L114 91Q61 112 12 91Z",CLOTH)
	art += _p("M27 81 51 25 87 10 114 23 118 46 101 31 82 32 95 76Q67 96 27 81Z",CLOTH)
	art += _p("M51 25 87 10 66 29 58 45 41 52Z","@e1","none")
	art += _p("M57 53 81 32 87 58 72 52 51 68Z","@e3","none")
	art += _p("M32 63Q60 76 91 58L97 75Q69 98 25 81Z",EDGE)
	art += _line("M34 68Q60 79 92 63","@t0",2)
	if tier>=1:
		art += _p("M46 35 65 32 57 42 41 46Z",MET)
		art += _line("M88 14 109 24 115 38","@t0",2)
	if tier>=2:
		art += _p("M29 70Q10 51 22 25L34 45 37 29 45 51Z",MET)
		art += _line("M23 34 31 60","@m0",2)
	if tier>=3:
		art += _crest(family,63,70,1.34)
	if tier==4:
		art += _line("M116 46 111 57","@t1")
		art += _seal(family,111,59,8)+_flare(85,15,7)
	art += _spot(62,73,18,EDGE,VOID,2.5)+_seal(family,62,73,15)
	return art

static func _chest(tier: int,family: int) -> String:
	var art := _p("M29 24 45 16 64 25 83 16 99 24 113 62 91 68 89 89 101 106 64 120 27 106 39 89 37 68 15 62Z",CLOTH,VOID,5)
	art += _mirror(_p("M33 59 46 73 64 81 64 108 39 94Z","@e3"))
	art += _mirror(_p("M44 21 64 37 64 55 41 37Z",MET))
	art += _mirror(_p("M10 58 16 33 37 22 51 43 34 64Z",MET))
	art += _mirror(_p("M13 46 20 34 36 27 39 34 26 39Z","@m0","none"))
	art += _mirror(_p("M10 56 33 49 43 52 35 63Z",EDGE))
	art += _p("M43 40 64 52 85 40 93 64 82 79 64 93 46 79 35 64Z",MET)
	art += _mirror(_p("M41 56 64 70 64 86 46 74Z","@m3","none"))
	art += _mirror(_line("M42 67 64 81","@m0",2.4))
	art += _p("M36 87 64 96 92 87 96 99 64 110 32 99Z",EDGE)
	if tier>=1:
		art += _p("M52 99 64 91 76 99 64 112Z",MET)
		art += _p("M59 100 64 96 69 100 64 106Z","@e1")
	if tier>=2:
		art += _mirror(_p("M6 18 34 33 35 46 16 41Z",EDGE))
		art += _mirror(_line("M12 24 30 37","@t0",2))
	if tier>=3:
		art += _crest(family,64,58,1.2)
	if tier==4:
		art += _mirror(_p("M28 8 53 22 43 33 31 27Z",MET))
		art += _mirror(_flare(26,35,7))
	art += _spot(64,57,20,EDGE,VOID,2.4)+_seal(family,64,57,17)
	return art

static func _staff(tier: int,family: int) -> String:
	var art := _p("M-6 28 -4 105 0 118 5 105 7 28Z",MET,VOID,3.8)
	art += _p("M-3 60 5 51 4 92-4 98Z",CLOTH,VOID,1.6)
	art += _line("M-4 67 5 61M-4 80 5 74M-4 93 5 87","@t1",2.9)
	art += _p("M-7 101 0 96 7 101 0 117Z",EDGE)
	art += _p("M-10 30 10 30 13 44 0 58-13 44Z",EDGE)
	if tier>=1:
		art += _mirror(_p("M0 37-18 25-35 22-25 39 0 48Z",MET),0)
	if tier>=2:
		art += _mirror(_p("M-2 28-29 21-40 0-21 7-16-2Z",EDGE),0)
		art += _p("M0 34 8 44 0 55-8 44Z",CLOTH)
	if tier>=3:
		art += _spot(0,5,30,"none","@m1",3.3)
		art += _crest(family,0,9,1.45)
	if tier==4:
		art += _mirror(_p("M-17 30-42 38-32 19-44 9-28 2Z",MET),0)
		art += _mirror(_flare(32,34,8),0)
	art += _spot(0,6,24,EDGE,VOID,3.0)+_spot(0,6,20,"@e3")
	art += _at(_seal(family,0,0,23),0,5,1.0,-45.0)
	return _at(art,87,41,0.93,45)

static func _ring(tier: int,family: int,signet: bool) -> String:
	var metal := GOLD if signet else MET
	var r := 35 if signet else 36
	var w := 17 if signet else 11
	var art := _spot(64,73,r,"none",VOID,w+6)
	art += _spot(64,73,r,"none",metal,w)
	art += _line("M27 80Q36 119 74 111M80 108Q99 100 101 79","@t0",2.5)
	art += _mirror(_p("M16 52 34 31 53 57 38 80 28 76Z",metal))
	art += _mirror(_line("M23 54 34 66 43 56","@t0",2.6))
	if tier>=1:
		art += _mirror(_p("M28 58 36 52 43 61 35 70Z",CLOTH))
	if tier>=2:
		art += _mirror(_p("M13 37 33 46 25 28 52 40 43 56 25 55Z",EDGE))
	if tier>=3:
		art += _crest(family,64,45,1.56)
	if signet:
		art += _p("M37 18 87 13 97 25 93 59 41 65 31 55Z",GOLD,VOID,4)
		art += _p("M40 23 85 19 91 27 87 54 44 59 37 51Z",MET)
		art += _spot(64,39,20,GOLD,VOID)
		art += _p("M64 24 76 39 64 54 52 39Z","#a8561b","#fff2b0",2.5)
		art += _line("M64 32V46M59 36H68M60 42H69","#ffdf72",2.6)
		art += _seal(family,94,58,14)
	else:
		art += _p("M64 5 96 36 64 73 32 36Z",EDGE,VOID,4.2)
		art += _spot(64,39,23,"@e3",VOID)
		art += _seal(family,64,38,24)
	if tier==4:
		art += _p("M48 105 64 95 80 105 64 120Z",EDGE)
		art += _p("M57 106 64 101 71 106 64 113Z","@e1")
		art += _flare(37,23,10)
	return art

# Ornamentos independientes de la familia y la calidad. Cuatro variantes
# compartidas por ranura en vez de rasterizar de nuevo toda la colección.
static var _ornaments: Dictionary = {}

static func ornament(slot: int, level: int) -> Texture2D:
	if level < 3:
		return null
	var stage := 4 if level == 10 else mini(3,floori(level/3.0))
	var key := Vector2i(slot,stage)
	if not _ornaments.has(key):
		var finish := Tier.SILVER if stage == 1 else Tier.GOLD
		var art := _filigree(slot,stage)
		_ornaments[key] = _raster(_document(finish,Family.SHIELD,art),1.25)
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
		Slot.STAFF:
			art = _p("M11 102 23 98 28 106 26 115 7 121Z",MET)
			art += _line("M11 117 21 104","@m0",3.0)
			if stage >= 2:
				art += _p("M46 70Q33 40 56 13L55 33 65 21Q52 49 69 61Q80 76 111 62L97 76 116 73Q83 98 58 80Z",MET)
				art += _line("M50 43Q57 81 94 77","@m0",2.8)
			if stage >= 3:
				art += _p("M45 87 27 86 43 74 52 54 61 67 77 78 54 85 41 102Z",MET)
				art += _flare(53,76,11)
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

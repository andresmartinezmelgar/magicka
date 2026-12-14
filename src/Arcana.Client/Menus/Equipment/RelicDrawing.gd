extends RefCounted
## Materiales y trazos compartidos. Cada pieza se dibuja en un lienzo de 128 × 128.
enum Slot { BOOTS, HAT, CHEST, STAFF, SIGNET, RING }
enum Family { MIXED, LIFE, SHIELD, FIRE, WATER, COLD, LIGHTNING, ARCANE, EARTH, SEALED }
enum Tier { SILVER, GOLD, PLATINUM, DIAMOND, MYTHIC }

const MET := "url(#metal)"
const EDGE := "url(#trim)"
const CLOTH := "url(#enamel)"
const GOLD := "url(#gold)"
const VOID := "#100f26"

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

# El botín sin descubrir y las piezas mixtas conservan los perfiles clásicos.
static func _crest(family: int, x: float, y: float, scale: float) -> String:
	var wing := "M-7 9-27 0-19-9-12-5-8-12Z" if family == Family.SEALED else "M-7 9-24 0-29-12-14-7-9-16Z"
	var a := _p(wing,CLOTH,VOID,2.4)+_line("M-23-9-10 5","@e0",1.7)
	return _at(a+'<g transform="scale(-1 1)">'+a+'</g>',x,y,scale)

static func _jewel(family: int, x: int, y: int, r: int) -> String:
	return _spot(x,y,r+3,EDGE,VOID,3)+_spot(x,y,r,"@e3")+_seal(family,x,y,r)

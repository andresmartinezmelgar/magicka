extends "res://Menus/Equipment/RelicDrawing.gd"
## Guantes sobre la manga del mago. El origen coincide con la palma.
enum View { PALM, BACK, PROFILE, LOWERED }
const LEATHER := "url(#leather)"
const DARK := "#1b100c"
const FOLD := "#382114"

static func _palm(tilt: float) -> String:
	# Los dedos se cierran hacia la palma. El meñique queda bajo el anular.
	var art := _p("M-12 5Q-13 14-7 15Q0 17 1 12L0 8Z",LEATHER,DARK,1.8)
	art += _p("M-14-2Q-17 6-10 10Q-3 13 0 8Q2 4-2 2Z",LEATHER,FOLD,1.15)
	art += _p("M-14-8Q-19-2-13 2C-9 5 1 6 2 1Q4-4-1-6Z",LEATHER,FOLD,1.3)
	art += _p("M-15-7Q-16-13-10-14C-6-15-2-12 4-13L4-6Q2-2-5-3Q-13-3-15-7Z",LEATHER,FOLD,1.3)
	art += _line("M-10-11Q-8-12-5-10M-12-2L-9-1M-10 5L-7 6","#bd8a58",1.3)
	art += _line("M-7-14Q-15-16-15-6Q-18-1-15 3Q-15 8-12 10Q-11 16-5 16",DARK,1.8)
	art = _at(art,0,0,1.0,tilt)
	# El pulgar se apoya en el índice, el resto de la palma queda tras el mango.
	art += _p("M15 5Q17-8 12-11Q6-17 1-10L-2-5Q-4 3 6 1Q9 7 15 5Z","url(#palm)",DARK,1.3)
	art += _p("M13-7Q11-15 5-14Q-1-12-3-3C-4 3 2 6 6 0Q7-5 10-6",LEATHER,DARK,1.4)
	art += _line("M0-5Q1-9 4-10","#d3a677",1.3)
	return art

static func _knuckles(view: int) -> String:
	# La línea de los nudillos desciende hacia el meñique.
	var wrist := "Q10 10 14 7Q11-1 14-8L10-11Z"
	if view == View.BACK:
		wrist = "Q8 11 11 9Q7 0 12-10Q11-13 6-13Z"
	elif view == View.LOWERED:
		wrist = "Q13 9 15 1L12-12Z"
	var art := _p("M6-13Q2-17-3-13Q-10-15-13-10Q-15-8-13-5Q-17-2-14 2Q-15 7-11 9Q-8 14-3 12.5L5 11"+wrist,"url(#palm)",DARK,1.85)
	art += _p("M-12-5Q-10-8-2-7Q-9-5-12-2Z M-13 2Q-8 0-5 1L-12 4Z M-10 8L-5 6-9 10Z","#492a19","none")
	art += _line("M-13-5L-10-6M-14 3L-11 2M-11 9L-8 7",FOLD,1.35)
	art += _p("M-12-9Q-11-12-5-10L-7-8Z M-12-1Q-10-4-6-3L-7-2Z M-11 5L-7 4-9 6Z","#b78a5d","none")
	art += _p("M-7-7Q1-15 6-11Q3-12-6-6Z M-5-2Q0-7 6-6L3-5Z","#a77954","none")
	if view == View.PROFILE:
		art += _p("M10-10Q17-12 16-6Q13 1 16 8Q15 11 10 10Q6 1 10-10Z",LEATHER,DARK,1.3)
		art += _line("M12-8Q9-2 11 5","#ad8057",1.1)
	elif view == View.LOWERED:
		art += _p("M3-12Q4-17 8-16Q16-13 18-5L14 0Q11-8 3-12Z",LEATHER,DARK,1.35)
	return art

static func glove(angle: int, side: int, view: int) -> Dictionary:
	# Los dedos se inclinan con el mango. La base del pulgar se mantiene
	# junto a la manga y los nudillos del dorso apenas giran.
	var tilt := -absi(angle)
	var art := _palm(tilt*0.63) if view == View.PALM else _at(_knuckles(view),0,0,1.0,tilt*0.22)
	return _raster(art,24,side>0)

static func _raster(art: String, radius: int, flip := false) -> Dictionary:
	var svg := '<svg width="%d" height="%d" xmlns="http://www.w3.org/2000/svg" stroke-linecap="round" stroke-linejoin="round">' % [2*radius,2*radius]
	svg += '<defs><radialGradient id="leather" cx="39%" cy="31%" r="74%"><stop stop-color="#a77950"/><stop offset=".37" stop-color="#805537"/><stop offset=".78" stop-color="#53311e"/><stop offset="1" stop-color="#2c1a13"/></radialGradient>'
	svg += '<radialGradient id="palm" cx="44%" cy="30%" r="73%"><stop stop-color="#a47651"/><stop offset=".52" stop-color="#75492e"/><stop offset="1" stop-color="#3b241b"/></radialGradient></defs>'
	svg += _at(art,radius,radius,1.0)+"</svg>"
	var img := Image.new()
	if img.load_svg_from_string(svg,2.0)!=OK:
		push_error("No se pudo dibujar la mano del mago")
		return {}
	img.shrink_x2()
	if flip:
		img.flip_x()
	return {"image":img,"offset":Vector2i(-radius,-radius)}

# La mano libre se abre al lanzar. Los dedos se separan en abanico y
# el pulgar se dobla sobre la palma en la vista frontal.
static func _spread() -> String:
	var art := _p("M-13 12Q-21 7-14-4Q-9-11-3-11Q9-22 14-22C20-23 21-16 16-14L7-8Q17-13 24-11C31-10 30-2 24-3Q16-5 9 0Q20-1 25 4C29 8 25 13 20 10Q15 6 7 8Q15 12 16 15C19 20 14 23 10 18Q7 15 0 14Q-7 12-13 12Z","url(#palm)",DARK,2)
	art += _p("M-6-4Q3-16 11-20Q16-23 18-19Q19-17 15-15L3-6Z",LEATHER,"none")
	art += _p("M4-5Q15-12 25-10Q30-9 28-5L23-4Q13-6 7 1Z M5 4Q13-2 24 4Q28 7 24 9Q14 5 7 8Z M2 11Q12 11 16 17Q17 20 13 19L8 15Z",LEATHER,"none")
	art += _line("M8-9L3-5M10 0L6 2M8 8L4 8M-5 5Q-4 0 0-3M0-3Q3-2 2 3",FOLD,1.3)
	art += _p("M-14 3Q-13-4-16-8C-19-14-14-18-10-15Q-6-13-5-8L-2-2Q-1 6-10 9",LEATHER,DARK,1.7)
	art += _line("M-14-12L-11-10M11-19L14-20M18-9L22-9M19 4L21 5","#d8aa75",1.3)
	art += _p("M-13 11Q-6 10-2 3Q-2 9 5 11Q-3 11-5 13Z M14-11Q11-9 12-6L10-6Z M14 1L12 4 12 1Z","#412419","none")
	return art

static func _raised() -> String:
	var art := _p("M2 22Q-3 14-12 8L-19 0C-24-4-19-10-15-6L-8-2L-19-14C-24-20-17-24-13-19L-2-9Q-14-26-10-28C-7-31-5-29-2-25L5-12L1-23C0-30 7-30 9-24L13-5Q14-14 19-13C24-12 20-7 20-2Q21 5 17 9L19 11Q8 12 2 22Z","url(#palm)",DARK,2)
	art += _p("M-11 5L-19-2Q-21-8-16-6L-8 0Z M-5-3L-19-15Q-21-20-17-20L-14-18L-2-8Z M-1-5L-10-24Q-10-30-6-28L4-11Z M6-7L2-23Q3-29 7-24L12-9Z M14-2Q16-15 20-11L18-2Z",LEATHER,"none")
	art += _line("M-9-3L-6 0M-3-10L0-5M4-14L6-8M13-8Q13-4 16 0",FOLD,1.45)
	art += _line("M-18-4L-15-2M-17-18L-14-16M-8-26L-6-23M4-24L5-21M-4 0L0 3M5-3L7 0M17-9L18-10","#cc9c6a",1.35)
	art += _p("M-7 4L-2 5 7 13Z M-3-6Q5 0 8 9L4 2Z M11-4Q12 2 14 6Q11 4 11-4Z","#623a22","none")
	return art

static func casting(i: int) -> Dictionary:
	if i == 11:
		return _raster(_raised(),36)
	if i == 15:
		return _raster(_at(_spread(),0,0,0.74,-8),36,true)
	return _raster(_at(_spread(),0,0,1.0,-4 if i==7 else 0),36)

# Tela, ribete y luz de las nueve túnicas en el orden de Family.
const SLEEVES := [
	["132f71","df9d42","fff6a2"], ["183619","a7ae4f","f1ffb1"], ["d6b486","e89d54","fff3c1"],
	["651211","c34528","ffdf75"], ["094746","5caf95","c5fffa"], ["4c5268","c0c6d6","ffffff"],
	["422451","edaa35","fff5a8"], ["342345","9974ab","ffdda8"], ["482313","da9049","ffef9f"]
]

static func sleeve(i: int, family: int) -> Dictionary:
	var colors: Array = SLEEVES[family]
	var art: String
	if i == 7:
		art = _p("M-24 6L-19-14Q-7-15 17-8L22 4Z","#"+colors[0],DARK,1.8)
		art += _p("M6 4Q13-10 23-5L22 1Q18-3 15 4Z","#"+colors[1],DARK,1.4)
		art += _line("M12 0Q15-6 21-4","#"+colors[2],2)
	else:
		art = _p("M-31-1Q-26-21-15-22Q14-3 37 2L50 39L-26 15Z","#"+colors[0],DARK,1.8)
		art += '<g opacity=".12">'+_p("M-22-12Q-9-11 17 6Q-1 0-22-12Z M-22-4Q-5-1 8 13Z","#"+colors[2],"none")+'</g>'
		art += _p("M-34-1C-35-20-19-31-7-20Q-21-17-25 5Z","#"+colors[1],DARK,1.7)
		art += _line("M-31-5Q-29-21-16-21","#"+colors[2],3.7)
	return _raster(art,36 if i==7 else 52)

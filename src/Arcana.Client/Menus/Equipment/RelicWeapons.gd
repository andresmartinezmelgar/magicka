extends "res://Menus/Equipment/RelicDrawing.gd"
## Un solo dibujo para la ficha y las 16 poses. El origen local es la mano.

static func _unknown_staff(tier: int,family: int) -> String:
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

enum Form { SWORD, CLUB, ROD, TREE, MACE, SABRE, TIDE, SHARD, SPARK, ORBIT, MAUL }

static func form(tier: int, family: int) -> int:
	if family == Family.MIXED:
		return [Form.SWORD,Form.CLUB,Form.ROD,Form.SWORD,Form.ROD][tier]
	return family + 2

# Primer par: foco del hechizo. Último par: tamaño en mano y altura del pomo.
const MODELS := [
	[0,-110,1.22,29], [0,-82,1.15,32], [0,-74,1.22,65],
	[0,-76,1.17,67], [0,-83,1.16,31], [18,-110,1.20,28],
	[0,-106,1.22,60], [0,-113,1.21,29], [9,-83,1.04,23],
	[-4,-78,1.19,64], [0,-77,1.18,36]
]

static func _shaft(end: int, long: bool) -> String:
	var art := _p("M-6 -73H6L5 %sH-5Z" % end,EDGE,VOID,3.8)
	art += _line("M-2 -68V%s" % (end-4),"@t0")
	art += _p("M-7 -16H7V14H-7Z","@e3",VOID,2)
	art += _line("M-6 -9 6 -14M-6 0 6 -5M-6 9 6 4","@e1",2.5)
	var base := _p("M-8 -14 0 -18 8 -14 6 -7 0 0 -6 -7Z",MET)
	if long:
		base += _line("M-6 -22H6M-6 -28H6","@t1",3.5)
	return art+_at(base,0,end,1.0)

static func _blade(id: int, high: bool) -> String:
	var art := ""
	match id:
		Form.SABRE:
			art = _p("M-13 -21Q-29 -48 -13 -73L-10 -59Q-5 -90 21 -115Q12 -86 22 -83L24 -92Q30 -65 15 -47L23 -52Q21 -34 9 -21Z",CLOTH,VOID,4)
			art += _p("M-6 -23Q-18 -49 -2 -67L-3 -57 15 -96Q8 -62 14 -56L12 -46 17 -49 5 -19Z","@e0","none")
			art += _p("M-5 -22Q-6 -45 7 -67L5 -47 11 -52 6 -19Z",MET)
			if high:
				art += _p("M-20 -39Q-36 -51 -24 -81L-20 -64 -15 -73Z",CLOTH)
		Form.SHARD:
			art = _p("M-10 -22 -23 -65 -12 -56 0 -118 16 -62 26 -77 11 -23Z",CLOTH,VOID,4)
			art += _p("M0 -111 1 -37 -11 -53Z","@e0","none")
			art += _p("M0 -109 13 -57 0 -33Z","@e2","none")
			art += _line("M-18 -55 0 -33 21 -65M0 -109V-32","@e0",2.5)
			if high:
				art += _mirror(_p("M-15 -28 -33 -52 -20 -47Z",MET),0)
		_:
			art = _p("M0 -114 15 -88 12 -33 5 -19 -5 -19 -12 -33 -15 -88Z",MET,VOID,4)
			art += _p("M0 -107 0 -26 -10 -40 -11 -86Z","@m0","none")
			art += _line("M0 -88V-31","@m3",2.4)
	var guard := "M-2 -13 -29 -19 -35 -33 -17 -28 -8 -34 0 -27Z" if high else "M0 -14 -29 -20 -31 -29 -9 -25 0 -32Z"
	return art+_mirror(_p(guard,EDGE),0)

static func _blunt(id: int, high: bool) -> String:
	var art := ""
	if id == Form.MAUL:
		art = _p("M-42 -93 -31 -100 30 -100 43 -89 43 -61 33 -52 15 -56 0 -47 -15 -56 -33 -52 -43 -61Z",CLOTH,VOID,4)
		art += _mirror(_p("M-45 -91 -34 -100 -23 -99 -23 -56 -36 -52 -46 -63Z",MET),0)
		art += _mirror(_line("M-40 -65V-88L-33 -94","@m0",3),0)
		art += _p("M-23 -91 0 -104 23 -91 21 -66 0 -50 -21 -65Z",EDGE)
		if high:
			art += _mirror(_p("M-22 -62 -12 -53 -19 -40 -28 -52Z",CLOTH),0)
		return art
	if id == Form.MACE:
		art = _p("M0 -118 12 -101 31 -109 28 -90 42 -82 25 -70 30 -52 10 -56 0 -41 -10 -56 -30 -52 -25 -70 -42 -82 -28 -90 -31 -109 -12 -101Z",EDGE,VOID,4)
		art += _p("M-29 -89 0 -105 29 -89 21 -63 0 -50 -21 -63Z",MET)
		if high:
			art += _mirror(_p("M-8 -38 -24 -46 -14 -50 -8 -46Z",EDGE),0)
	else:
		art = _p("M-24 -104 -8 -101 0 -112 8 -101 24 -104 33 -84 19 -54 0 -44 -19 -54 -33 -84Z",MET,VOID,4)
		art += _mirror(_p("M-21 -97 -10 -80 -12 -54 -29 -78Z",CLOTH),0)
		art += _line("M-14 -46H14M-9 -39H9","@t1",4)
	return art

static func _focus(id: int, high: bool) -> String:
	var art := ""
	match id:
		Form.TREE:
			art = _p("M-4 60C-24 34 8 20 -7 -20Q-21 -38 -34 -55L-21 -52Q-42 -78 -26 -105L-16 -84 0 -56Q26 -68 25 -93L33 -80Q48 -58 8 -35Q2 -21 7 12Q8 36 -4 60Z",CLOTH,VOID,4)
			art += _line("M-6 43Q-6 24 1 11T-8 -41L-24 -65M-7 -38Q28 -58 29 -72","@t1",3.5)
			art += _p("M-9 -80Q-20 -101 11 -114Q14 -94 -9 -80Z",CLOTH)
			art += _p("M3 -80Q12 -105 35 -103Q32 -80 3 -80Z",CLOTH)
			if high:
				art += _mirror(_p("M-8 -30Q-33 -26 -34 -44Q-16 -49 -8 -30Z",CLOTH),0)
		Form.TIDE:
			art = _mirror(_p("M0 -40Q-35 -49 -35 -81L-41 -78 -31 -101 -20 -77 -26 -80Q-23 -60 0 -59Z",CLOTH,VOID,3.7),0)
			art += _p("M0 -114 12 -88 6 -90 8 -53 0 -30 -8 -53 -6 -90 -12 -88Z",MET)
			art += _line("M0 -104V-61","@m0",3)
			if high:
				art += _mirror(_line("M-31 -81Q-27 -57 -10 -56","@e0",3),0)
		Form.SPARK:
			art = _p("M-6 -8 -9 -27 1 -43 -15 -40 3 -71 18 -75 3 -53 19 -56 5 -34 8 -22Z",CLOTH,VOID,4)
			art += _line("M-2 -20 10 -47 -6 -45 6 -64","@e0",3)
			art += _p("M0 -72 -17 -89 -2 -86 4 -104 13 -90 28 -98 20 -80 31 -71 13 -72 8 -59Z",EDGE)
			if high:
				art += _flare(-19,-64,9)+_flare(29,-55,6)
		Form.ORBIT:
			art = _p("M8 -24C-11 -28 -44 -49 -38 -81Q-30 -117 13 -114C-24 -97 -18 -54 11 -57Q27 -60 31 -89C47 -62 22 -42 3 -44Z",CLOTH,VOID,4)
			art += _line("M-30 -77Q-30 -46 7 -51","@e0",3)
			art += _p("M-15 -38 -3 -48 14 -46 22 -57 18 -36 2 -25Z",EDGE)
			if high:
				art += _spot(20,-99,8,GOLD,VOID,2)+_flare(20,-99,7)
		_:
			art = _p("M-9 -35 -29 -69 -20 -91 0 -106 20 -91 29 -69 9 -35 0 -27Z",MET,VOID,4)
			art += _p("M0 -100 16 -84 12 -57 0 -42 -12 -57 -16 -84Z",CLOTH)
			art += _line("M-23 -69 -14 -42 0 -37 14 -42 23 -69","@t0",3)
	return art

static func model(tier: int, family: int, stage := 0) -> String:
	var id := form(tier,family)
	var high := tier == Tier.MYTHIC
	var art := _shaft(MODELS[id][3],MODELS[id][3]>40)
	var focus := Vector3i(0,-23,12)
	match id:
		Form.SWORD,Form.SABRE,Form.SHARD: art += _blade(id,high)
		Form.CLUB,Form.MACE,Form.MAUL:
			art += _blunt(id,high)
			focus = Vector3i(0,MODELS[id][1],18)
		_:
			art += _focus(id,high)
			focus = Vector3i(MODELS[id][0],MODELS[id][1],16)
			if id == Form.TIDE:
				focus = Vector3i(0,-52,14)
			if id == Form.SPARK:
				focus = Vector3i(8,-82,11)
	art += _jewel(family,focus.x,focus.y,focus.z)
	if high:
		art += _flare(focus.x-8,focus.y-9,7)
	return art + finish(stage)

static func finish(stage: int) -> String:
	if stage == 0:
		return ""
	var art := _p("M-10 9 0 5 10 9 0 20Z",GOLD)+_flare(0,12,6)
	if stage >= 2:
		art += _mirror(_p("M-5 -6 -20 -22 -18 -8 -11 -10 -12 -2Z",GOLD),0)
	if stage >= 3:
		art += _mirror(_p("M-8 9 -23 3 -20 14 -13 14 -9 23Z",GOLD),0)
		art += _flare(-18,10,7)
	if stage >= 4:
		art += _flare(18,9,10)+_flare(-15,-14,9)
	return art

static func icon(tier: int, family: int, stage := 0) -> String:
	if family == Family.SEALED:
		return _unknown_staff(tier,family)
	var id := form(tier,family)
	var art := model(tier,family) if stage == 0 else finish(stage)
	# Centrar la silueta completa, incluidas las puntas laterales del tridente.
	match id:
		Form.ROD: return _at(art,53,75,0.82,45)
		Form.TREE: return _at(art,46,80,0.76,45)
		Form.TIDE: return _at(art,45,82,0.78,45)
		Form.ORBIT: return _at(art,48,80,0.78,45)
		Form.SPARK: return _at(art,29,92,1.02,45)
		Form.SABRE: return _at(art,30,89,0.94,45)
		Form.MACE,Form.MAUL,Form.CLUB: return _at(art,39,89,0.77,45)
		_: return _at(art,34,94,0.99,45)

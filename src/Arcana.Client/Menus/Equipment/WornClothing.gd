extends "res://Menus/Equipment/RelicDrawing.gd"
## Vistas del tocado, el peto y las botas sobre el cuerpo articulado.
## El origen del tocado coincide con la frente. El ojo queda 8 px más abajo.

# Guante de cuero sobre el mango. La abertura entre el pulgar y los dedos
# deja ver el material de la pieza que lleva el mago.
static func glove(angle: int, side: int, back: bool) -> Dictionary:
	var ink := "#170d0a"
	var hide := "url(#leather)"
	var art := ""
	if back:
		# Dorso orientado a la cámara, nudillos en el borde exterior.
		art = _p("M-13-5Q-17-12-10-14L-3-11 5-15Q13-16 16-9L15 10Q7 16 1 14L-3 10Q-12 14-13 6Q-18 2-13-5Z",hide,ink,2)
		art += _p("M-13-5Q-7-7 0-5Q-7-4-10-2L-12 2Q-8 1-3 3Q-12 4-11 8L-14 5Q-17 1-13-5Z","#442514","none")
		art += _line("M-13-5L-9-6M-14 4L-10 3M5-5Q3 1 7 6","#351e13",1.35)
		art += _line("M-10-10L-7-9M-11-1L-9-1M1-9Q6-13 10-10","#d49b60",1.75)
	else:
		# Dedos curvados desde el exterior, pulgar en oposición desde la manga.
		art = _p("M-14 4Q-5 5 0 7Q5 16-6 15Q-14 15-14 4Z",hide,ink,1.9)
		art += _p("M-15-5Q-9-3 0-2Q4 6-2 8Q-17 10-15-5Z",hide,ink,1.8)
		art += _p("M-15-4Q-17-12-11-14L-2-12Q4-11 2-5Q1 1-7 0Q-13 0-15-4Z",hide,ink,1.9)
		art += _p("M15 5Q17-6 12-11Q6-19-2-13L-5-10Q-6-6-2-4Q1-2 5-6Q5 1 9 5Q13 9 15 5Z",hide,ink,2)
		art += _line("M-12-10Q-10-12-6-10M-12 1L-9 2M0-10Q3-14 7-12","#d09c64",1.55)
	var svg := '<svg width="48" height="48" xmlns="http://www.w3.org/2000/svg" stroke-linecap="round" stroke-linejoin="round">'
	svg += '<defs><radialGradient id="leather" cx="38%" cy="28%" r="76%"><stop stop-color="#ab7546"/><stop offset=".55" stop-color="#744527"/><stop offset="1" stop-color="#392012"/></radialGradient></defs>'
	svg += _at(art,24,24,1.0,-absi(angle))+"</svg>"
	var img := Image.new()
	if img.load_svg_from_string(svg,2.0)!=OK:
		push_error("No se pudo dibujar la mano del mago")
		return {}
	img.shrink_x2()
	if side>0:
		img.flip_x()
	return {"image":img,"offset":Vector2i(-24,-24)}

static func _pair(art: String) -> String:
	return _mirror(art,0)

static func _crown(family: int, tier: int) -> String:
	var art := ""
	match family:
		Family.LIFE:
			art = _pair(_p("M-12 -21Q-68 -11 -84 -61L-58 -50 -67 -72Q-33 -67 -12 -21Z",CLOTH))
			art += _pair(_line("M-69 -52Q-58 -40 -22 -33","@e0",2.5))
			art += _pair(_p("M0 -23Q-50 -47 -46 -84Q-8 -73 0 -23Z",CLOTH))
			art += _pair(_line("M-36 -72 -17 -41 -18 -54","@e0",2.4))
			art += _p("M0 -38Q-23 -62 0 -92Q23 -62 0 -38Z",CLOTH)
			art += _line("M0 -80V-49","@e0")
		Family.SHIELD:
			art = _p("M-22 -49Q-28 -96 32 -93L64 -75 70 -45 53 -58 51 -43Q32 -80 11 -52Z",CLOTH,VOID,4)
			art += _line("M-14 -64Q0 -92 39 -80L55 -67","@e0",3)
			art += _p("M-56 -8Q-52 -65 0 -69Q52 -65 56 -8L0 -29Z",MET,VOID,4)
			art += _pair(_p("M-10 -64 -4 -28 -36 -21Q-38 -53 -10 -64Z","@m3","@m1",2))
			art += _p("M0 -80 12 -66 5 -34 -5 -34 -12 -66Z",EDGE)
		Family.FIRE:
			art = _pair(_p("M-35 -17Q-81 -31 -75 -77L-56 -52 -57 -67Q-31 -53 -35 -17Z",CLOTH,VOID,4))
			art += _pair(_line("M-66 -56 -46 -33","@e0",3))
			art += _p("M-38 -22Q-42 -52 -25 -69L-21 -48Q1 -67 -10 -94Q19 -82 23 -56L32 -67Q49 -33 25 -15Z",CLOTH,VOID,4)
			art += _p("M-16 -23 -25 -43 -14 -37 6 -73 6 -48 24 -53 13 -25Z","@e0","none")
		Family.WATER:
			art = _p("M-59 -4Q-48 -83 10 -90C59 -97 76 -46 43 -40Q21 -39 31 -61Q9 -60 8 -34Q10 -17 50 -11L40 3Z",CLOTH,VOID,4)
			art += _p("M-53 -19Q-20 -98 35 -77Q-24 -78 -18 -21Z",MET)
			art += _line("M-40 -46Q-14 -85 21 -83Q57 -80 52 -57Q50 -47 39 -50","@e0",3)
			art += _pair(_p("M-44 4Q-76 9 -78 -26L-61 -14 -64 -37 -34 -13Z",CLOTH))
		Family.COLD:
			art = _pair(_p("M-58 -4 -87 -66 -50 -45 -53 -80 -12 -36 -23 -13Z",CLOTH,VOID,4))
			art += _pair(_p("M-57 -20 -75 -53 -46 -33 -44 -62 -22 -36Z","@e0","none"))
			art += _p("M0 -99 24 -44 0 -10 -24 -44Z",CLOTH,VOID,4)
			art += _p("M0 -90 0 -26 -16 -46Z","@e0","none")
		Family.LIGHTNING:
			art = _pair(_p("M-28 -11 -74 -33 -56 -34 -89 -79 -51 -60 -51 -69 -14 -41Z",MET,VOID,4))
			art += _pair(_p("M-24 -23 -53 -38 -39 -37 -74 -67 -33 -49 -41 -50 -15 -33Z",CLOTH))
			art += _p("M-30 -30 -5 -79 21 -88 6 -59 31 -65 1 -21Z",CLOTH)
			art += _line("M6 -77 -13 -47 12 -55 -8 -33","@e0",4)
		Family.ARCANE:
			art = _p("M-53 1 -35 -37 -42 -53 -21 -52 -31 -77 -12 -73 -7 -97 50 -82 13 -73 34 -49 21 -44 44 -34 51 3Z",CLOTH,VOID,4)
			art += _p("M-32 -66 24 -54 -27 -36 32 -37 30 -28 -29 -19 -20 -33 -42 -47 7 -53Z",MET)
			art += _spot(55,-60,15,EDGE,VOID,3)+_spot(61,-67,12,"@e3",VOID,1)+_flare(63,-68,11)
		Family.EARTH:
			art = _pair(_p("M-36 0 -64 -7Q-104 -36 -67 -79L-68 -52 -54 -65 -56 -36 -28 -29Z",EDGE,VOID,4))
			art += _pair(_line("M-75 -48 -59 -42M-78 -33 -58 -28M-71 -20 -51 -17","@t3",3))
			art += _p("M-52 -23 -39 -60 -16 -77 19 -77 43 -53 51 -16 0 -12Z",CLOTH,VOID,4)
			art += _p("M-40 -46 -9 -71 15 -70 -3 -46Z","@e1","none")
			art += _p("M-36 -23 -25 -42 10 -45 27 -67 42 -36 6 -26Z",MET)
		_:
			if tier == Tier.SILVER:
				art = _p("M-57 0Q-62 -54 0 -77Q62 -54 57 0L0 -25Z",MET,VOID,4)
				art += _line("M-45 -25Q-34 -58 0 -67","@m0",3)
			elif tier == Tier.GOLD:
				art = _p("M-51 -6 -66 -72 -25 -42 0 -89 25 -42 66 -72 51 -6Z",MET,VOID,4)
				art += _pair(_line("M-55 -54 -23 -28 0 -65","@m0",3))
			else:
				art = _p("M-61 -1 -26 -67 8 -96 53 -79 71 -47 42 -64 19 -61 54 -4Z",MET,VOID,4)
				art += _p("M-33 -30 -24 -57 7 -86 37 -76 3 -67Z","@m0","none")
				art += _p("M-7 -35 19 -56 37 -15Z","@m3","none")
	return art

static func hat(family: int, tier: int, stage: int, view: int) -> String:
	var art := _p("M-62 7Q-60 -55 -1 -58Q60 -55 62 7L0 -16Z",CLOTH,VOID,4)
	# Los adornos crecen hacia fuera sin invadir los ojos o la mano.
	if stage>=1:
		art += _pair(_p("M-43 -17 -72 -17 -84 -32 -56 -28Z",EDGE))
	if stage>=2:
		art += _pair(_p("M-32 -17 -81 -37 -92 -59 -44 -38Z",MET))
		art += _pair(_line("M-83 -51 -60 -36","@m0",3))
	if stage>=3:
		art += _pair(_p("M-34 -25 -75 -50 -84 -88 -62 -65 -61 -74 -33 -43Z",GOLD))
		art += _pair(_line("M-74 -71 -68 -53 -46 -37","@t0",3))
	art += _crown(family,tier)
	if stage==4:
		art += _pair(_p("M-66 -56 -81 -76 -69 -98 -55 -78Z",EDGE))
		art += _pair(_flare(-69,-77,14))
	if view == 2:
		art += _p("M-63 -16Q0 3 63 -16L65 14Q0 48 -65 14Z",CLOTH,VOID,4)
		art += _line("M-64 4Q0 32 64 4","@t1",5)
		art += _p("M-15 17 0 1 15 17 0 33Z",EDGE)
		return art + _seal(family,0,17,10)
	if view == 1:
		art += _p("M-68 5 -50 -24 -14 -32 58 -18 66 29 32 21 3 40 -7 8 -28 -5Z",CLOTH,VOID,4)
		art += _p("M-74 5 -54 -21 -13 -31 60 -17 65 -1 -12 -15 -37 -6Z",EDGE)
		art += _p("M-6 4 25 -7 51 8 15 11 5 31Z",MET)
	else:
		art += _pair(_p("M-10 -28 -59 -33 -71 7 -56 2 -49 30 -40 16 -34 37 -29 1Z",CLOTH,VOID,4))
		art += _pair(_p("M0 -11 -24 -8 -62 5 -73 -18 -43 -15 -20 -27 0 -31Z",EDGE))
		art += _pair(_line("M-59 -9 -33 -13 -19 -21","@t0",2.6))
		if family in [Family.SHIELD,Family.EARTH]:
			art += _pair(_p("M-66 -10 -35 1 -28 33 -51 44 -50 24 -66 14Z",MET))
			art += _pair(_line("M-52 3 -43 26M-61 0 -54 14","@m0",2.5))
		if family == Family.WATER or family == Family.ARCANE or family == 0 and tier == Tier.PLATINUM:
			art += _pair(_p("M0 -18 -44 -15 -90 8 -68 14 -14 -6 0 -4Z",MET))
	var x := -42 if view == 1 else 0
	if tier == Tier.MYTHIC:
		art += _pair(_p("M-18 -14 -48 -21 -57 -36 -31 -28Z",EDGE)) if view == 0 else _p("M-19 -16 33 -36 13 -14Z",EDGE)
	art += _jewel(family,x,-18,16 if tier == Tier.MYTHIC else 12)
	for i in stage:
		var px := -12+i*14 if view == 1 else 26+i*10
		art += _spot(px,-15,3.8,GOLD,VOID,1.3)
		if view == 0:
			art += _spot(-px,-15,3.8,GOLD,VOID,1.3)
	return art

static func shoulder(family: int, tier: int, stage: int) -> String:
	var art := ""
	match family:
		Family.LIFE: art = _p("M-20 1Q-10 -28 29 -28L15 -13 35 -12Q28 10 5 10Z",CLOTH)
		Family.SHIELD: art = _p("M-19 -10 3 -19 25 -11 31 7 11 17 -8 12Z",EDGE)
		Family.FIRE: art = _p("M-20 3 -19 -26 -6 -13 4 -33 12 -14 30 -23 23 0 9 10Z",CLOTH)
		Family.WATER: art = _p("M-20 2Q-8 -22 15 -19Q34 -19 28 -3Q20 9 14 -2L28 12 3 13Z",CLOTH)
		Family.COLD: art = _p("M-17 2 -11 -24 0 -12 12 -33 14 -12 35 -24 24 6 13 14Z",CLOTH)
		Family.LIGHTNING: art = _p("M-23 1 3 -24 4 -13 32 -30 20 -8 31 -8 7 14Z",CLOTH)
		Family.ARCANE: art = _p("M-19 0 14 -26 13 -14 30 -7 17 8 19 24 0 13Z",CLOTH)
		Family.EARTH: art = _p("M-16 -4 -10 -17 13 -20 29 -5 26 15 6 19 -8 10Z",CLOTH)
		_: art = _p(["M-15 2Q-3 -28 24 0L7 9Z","M-19 -4 -4 -16 19 -14 27 7 5 13Z","M-19 1 0 -20 14 -7 33 -15 21 10 3 14Z","M-15 -4 5 -22 32 0 7 13Z","M-16 0 -3 -24 11 -12 29 -21 19 11Z"][tier],MET)
	if stage>=1:
		art += _p("M12 1 36 -9 31 6 22 17 9 10Z",EDGE)
	if stage>=2:
		art += _p("M-4 0 34 -30 29 -12 39 -16 21 5Z",MET)
	if stage>=3:
		art += _p("M4 -7 18 -38 21 -20 38 -34 26 -6Z",GOLD)
	if stage==4:
		art += _flare(22,-18,12)
	art += _p("M-19 4Q-7 -10 11 -9L27 6 5 3 -8 12Z",EDGE)
	art += _line("M-12 3Q0 -8 16 -2","@t0",2)
	if tier == Tier.MYTHIC:
		art += _p("M-5 8 5 3 20 9 4 16Z",MET)
	for i in stage:
		art += _spot(1+5*i,0,2.4,GOLD,VOID,1)
	return art

static func boot(family: int, tier: int, stage: int) -> String:
	var art := ""
	match family:
		Family.LIFE: art = _p("M3 -1Q8 -22 24 -23L18 -13 26 -15Q21 -1 3 -1Z",CLOTH)
		Family.SHIELD: art = _p("M-14 -13H14L21 2 15 9H-10Z",EDGE)
		Family.FIRE: art = _p("M3 -6 9 -21 14 -12 27 -20 20 -6 25 -9 18 2Z",CLOTH)
		Family.WATER: art = _p("M-4 -1Q13 -15 28 -8Q21 5 -1 5Z",CLOTH)
		Family.COLD: art = _p("M-15 2 17 0 25 -8 21 6 -15 8Z",MET)
		Family.LIGHTNING: art = _p("M2 -1 12 -20 11 -12 28 -19 17 -6 25 -8 12 3Z",CLOTH)
		Family.ARCANE: art = _p("M-8 0Q10 1 14 -9Q15 -23 26 -14Q32 0 11 6L1 7Z",CLOTH)
		Family.EARTH: art = _p("M-14 3 -12 -13 1 -17 17 -12 22 3 15 9H-12Z",CLOTH)
		_:
			if tier > 0:
				art = _p("M4 -2 14 -14 24 -10 14 2Z",EDGE)
	art += _p("M-14 4 -10 -6 2 -11 14 -6 17 4Q1 11 -14 4Z",CLOTH)
	art += _line("M-12 3Q1 7 15 2","@t1",3)
	if tier >= Tier.PLATINUM or stage > 0:
		art += _p("M-7 -3 0 -11 8 -5 1 1Z",MET,VOID,1.6)
	if stage >= 1:
		art += _spot(1,-6,3.8,GOLD,VOID,1.4)
	if stage >= 2:
		art += _p("M5 0 25 -17 34 -16 21 1Z",GOLD)
		art += _line("M-12 -3 -5 -9 3 -12 12 -6","@t0",2.5)
	if stage >= 3:
		art += _p("M-6 -6 -15 -19 -4 -16 2 -10Z",EDGE,VOID,2)
	if stage == 4:
		art += _flare(2,-6,8)
	return art

# Remate central del peto. En el perfil queda debajo del brazo.
static func clasp(family: int, tier: int, stage: int) -> String:
	var art := ""
	match family:
		Family.LIFE: art = _pair(_p("M-4 0Q-14 -12 -30 -9Q-25 6 -6 5Z",CLOTH))
		Family.SHIELD: art = _p("M-22 -8 0 -12 22 -8 16 11 0 23 -16 11Z",EDGE)
		Family.FIRE: art = _pair(_p("M-5 3 -22 -12 -19 0 -27 -3 -20 10 -6 12 0 22Z",CLOTH))
		Family.WATER: art = _pair(_p("M0 11 -23 2 -25 9 0 24Z",MET))
		Family.COLD: art = _pair(_p("M0 11 -14 23 -21 -7 -12 0 0 -10Z",MET))
		Family.LIGHTNING: art = _p("M-17 1 11 -10 3 6 16 6 -9 29 -2 14 -17 14Z",MET)
		Family.ARCANE: art = _pair(_p("M-12 -9 -28 6 -13 7 0 24 0 4Z",CLOTH))
		Family.EARTH: art = _p("M-24 -6H24V11L13 16H-13L-24 9Z",MET)
		_:
			if tier >= Tier.GOLD:
				art = _pair(_p("M-22 -7 -4 -2 0 18 -13 14Z",MET))
			if tier >= Tier.PLATINUM:
				art += _p("M0 5 10 16 0 28 -10 16Z",EDGE)
	art += _jewel(family,0,1,11)
	if stage >= 2:
		art += _pair(_p("M-24 0 -7 8 -12 31 -21 19 -29 25Z",EDGE))
	if stage >= 3:
		art += _pair(_spot(-15,3,3.8,GOLD,VOID,1.4))
		art += _p("M0 9 10 21 0 37 -10 21Z",CLOTH,"@t1",2.5)
	if stage == 4:
		art += _flare(0,2,7)
	return art

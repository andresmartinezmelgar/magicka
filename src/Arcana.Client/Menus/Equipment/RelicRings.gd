extends "res://Menus/Equipment/RelicDrawing.gd"
## Los sellos de oro y los anillos mágicos conservan distinta montura.

static func _basic_ring(tier: int,family: int,signet: bool) -> String:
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

static func ring(tier: int, family: int, signet: bool) -> String:
	if family == Family.MIXED or family == Family.SEALED:
		return _basic_ring(tier,family,signet)
	# El hueco del aro forma parte del dibujo. Incluso sin la piedra o el
	# color se ven los dos tallos, los eslabones, el óvalo o el octógono.
	var band := ""
	var rim := ""
	var gleam := ""
	var setting := ""
	var mount := MET if signet else EDGE
	var metal := GOLD if signet else MET
	match family:
		Family.LIFE:
			band = "M56 39C5 42 13 107 66 111Q103 107 102 73Q101 48 73 38"
			gleam = "M25 67Q19 94 52 106"
			rim = _mirror(_p("M48 54Q13 59 6 19Q41 22 48 54Z",CLOTH))
			rim += _mirror(_line("M17 29 40 49","@e0",3))
			rim += _p("M30 90Q51 76 72 109Q56 93 35 108Z",mount)
			setting = "M64 5Q87 12 94 37Q83 58 64 68Q30 54 34 31Q40 13 64 5Z"
		Family.SHIELD:
			band = "M41 38 22 54 22 91 42 110H86L106 91V54L87 38"
			gleam = "M22 62V88L43 107H78"
			rim = _mirror(_p("M38 31 8 41 8 76 32 67 49 48Z",mount,VOID,4))
			rim += _mirror(_p("M30 43 16 48V63L30 58Z",CLOTH))
			rim += _mirror(_spot(24,92,6,EDGE,VOID))
			setting = "M29 15 64 5 99 15 94 48 64 73 34 48Z"
		Family.FIRE:
			band = "M42 43Q16 57 29 91L64 114 99 91Q112 62 86 43"
			gleam = "M27 72 34 90 61 108"
			rim = _mirror(_p("M51 53C21 72 6 44 14 13Q18 32 28 31L31 8 48 38Z",CLOTH,VOID,4))
			rim += _mirror(_p("M33 87 12 69 14 92 44 104Z",mount))
			setting = "M36 21 51 24 65 4 78 21 96 14 90 45 64 68 36 52Z"
		Family.WATER:
			band = "M54 38Q21 39 15 69C9 111 74 126 100 94Q121 69 87 38"
			gleam = "M18 77Q25 111 68 108"
			rim = _p("M33 65Q2 60 15 35Q21 21 44 20L40 35Q21 30 33 65Z",mount)
			rim += _p("M72 100Q112 91 92 63Q116 66 119 45Q127 107 72 100Z",CLOTH,VOID,4)
			rim += _line("M98 92 111 77","@e0",3)
			rim += _spot(105,33,8,"@e1",VOID,3)
			setting = "M64 4C50 14 24 28 37 51Q47 67 64 65Q102 61 92 34Z"
		Family.COLD:
			band = "M64 32 21 71 35 98 64 115 93 98 107 71Z"
			gleam = "M22 71 39 96 61 109"
			rim = _mirror(_p("M48 54 16 86 22 54 6 22 36 37 33 6Z",mount,VOID,4))
			rim += _mirror(_p("M16 33 37 45 26 58Z","@e0"))
			rim += _mirror(_p("M23 90 39 92 47 112 32 107Z",CLOTH))
			setting = "M64 4 96 35 64 73 32 35Z"
		Family.LIGHTNING:
			band = "M44 40 19 77 41 82 32 108 85 102 113 68 92 63 103 43 79 38"
			gleam = "M40 104 83 99 104 73"
			rim = _p("M43 36 12 19 23 43 7 46 34 66 56 48Z",mount,VOID,4)
			rim += _p("M80 48 120 12 111 40 122 42 98 61Z",CLOTH,VOID,4)
			rim += _line("M15 46 31 48 23 34M99 48 111 32","@t0",3)
			setting = "M27 44 47 10 101 10 89 47 69 64 35 59Z"
		Family.ARCANE:
			band = "M39 44C-6 69 39 125 82 108Q131 85 86 41"
			gleam = "M29 67Q24 96 66 108"
			rim = _line("M42 44C123 26 135 76 81 102Q44 123 14 88",VOID,10)
			rim += _line("M42 44C123 26 135 76 81 102Q44 123 14 88",mount,5)
			rim += _spot(17,89,9,CLOTH,VOID,3)+_spot(105,26,8,EDGE,VOID,3)
			rim += _flare(16,87,6)
			setting = "M29 37 45 22 45 12 64 5 83 12 83 22 99 37 85 51 64 70 42 51Z"
		Family.EARTH:
			band = "M49 32 20 48 20 95 30 108 96 108 108 95 108 48 86 33Z"
			gleam = "M25 94 32 103 74 105"
			rim = _mirror(_p("M9 35 28 22 43 32 34 68 11 63Z",mount,VOID,4))
			rim += _mirror(_p("M9 67 36 71 41 94 19 103 8 87Z",CLOTH))
			rim += _mirror(_line("M14 37 28 29 37 35M17 78 29 81 33 88","@e0",3))
			setting = "M31 22 47 8 85 8 100 25 95 56 38 66 28 51Z"
	# El anillo mágico puede ser elemental desde Plata. El aro pasa de
	# fino a doble y la montura se abre progresivamente a ambos lados.
	var width: int = 18 if signet else [8,12,16,12,13][tier]
	var art := _line(band,VOID,width+6)+_line(band,metal,width)
	if tier == Tier.PLATINUM:
		art += _line(band,"@m3",4)
	else:
		art += _line(gleam,"#fff8cd" if signet else "@m0",2.5)
	if tier == Tier.SILVER and not signet:
		return art + _jewel(family,64,36,19)
	if tier == Tier.GOLD:
		art += _mirror(_spot(35,47,10,EDGE,VOID,3))
	elif tier == Tier.PLATINUM:
		art += _at(rim,5,4,0.92)
	else:
		art += rim
	art += _p(setting,GOLD if signet else MET,VOID,4)
	if signet:
		# La cara del sello sigue siendo una moneda. La piedra elemental
		# se apoya en el hombro del aro, lejos del refuerzo de nivel.
		art += _spot(64,35,23,MET,VOID,2.4)+_spot(64,35,18,GOLD,VOID)
		art += _p("M64 20 76 35 64 50 52 35Z","#a8561b","#fff2b0",2.5)
		art += _line("M64 28V42M59 32H68M60 38H69","#ffdf72",2.6)
		art += _jewel(family,96,59,15)
	else:
		art += _jewel(family,64,36,20 if tier==Tier.GOLD else 23)
	if tier == Tier.MYTHIC:
		art += _clasp(family)+_flare(44,20,9)
	return art

static func _clasp(family: int) -> String:
	var outline: String = [
		"M53 102Q64 94 81 101Q75 122 54 116L64 110Z",
		"M50 99H78V114L64 123 50 114Z",
		"M46 95 59 103 64 91 69 103 82 95 75 113 64 123 53 113Z",
		"M63 93Q39 118 64 123Q89 118 63 93Z",
		"M47 99 59 104 64 91 69 104 81 99 64 124Z",
		"M61 95H84L70 106H83L50 122 59 110H46Z",
		"M42 100Q64 103 77 91Q78 119 48 119L63 112Z",
		"M49 95H78L85 109 78 120 48 118 42 108Z"
	][family-Family.LIFE]
	return _p(outline,EDGE,VOID,3)+_spot(64,108,5,CLOTH,VOID,1.5)

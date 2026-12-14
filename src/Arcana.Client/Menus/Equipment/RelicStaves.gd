extends "res://Menus/Equipment/RelicDrawing.gd"
## El pomo, la vara y su engaste forman un único bastón.

static func _basic_staff(tier: int,family: int) -> String:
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

static func staff(tier: int, family: int) -> String:
	# La gema se coloca al final y permanece vertical incluso sobre una vara curva.
	var art := ""
	var x := 84
	var y := 42
	match family:
		Family.LIFE:
			art = _p("M6 121Q11 86 43 78Q59 72 51 46Q47 27 68 17Q53 41 73 54Q86 68 99 40Q110 88 61 78Q56 92 33 94Q22 96 14 120Z",EDGE,VOID,4)
			art += _p("M55 60Q26 60 22 29Q54 28 55 60ZM81 34Q82 5 118 6Q116 40 81 34ZM39 88Q67 91 61 113Q37 114 39 88Z",CLOTH,VOID,3)
			art += _line("M32 37 53 58M89 27 109 13M44 94 56 105","@e0",3)
			art += _line("M14 109Q20 88 42 86Q60 82 60 69","@t0",3)
			art += _p("M45 77 57 62 72 73 61 86Z",MET)
			x = 80
			y = 43
		Family.SHIELD:
			art = _p("M6 110 61 55 74 68 19 123 7 121Z",MET,VOID,4)
			art += _line("M14 114 52 76","@m0",3)
			art += _p("M37 45 53 33 94 74 83 92 72 77 52 77 51 57Z",EDGE)
			art += _p("M43 32 86 7 122 28 109 68 65 76Z",MET,VOID,4)
			art += _p("M55 36 85 17 111 33 102 59 71 65Z",CLOTH)
			art += _p("M18 96 35 112 22 122 8 108Z",EDGE)
			x = 83
			y = 41
		Family.FIRE:
			art = _p("M9 122 30 88 40 88 47 67 72 55 73 75 55 81 53 98 37 97Z",MET,VOID,4)
			art += _p("M46 69Q24 47 45 22Q43 41 57 44Q51 17 91 5Q83 24 95 30L113 10Q126 50 96 65L120 55Q112 90 74 82Z",CLOTH,VOID,4)
			art += _p("M60 65Q39 60 42 43L68 58 74 26 86 53 111 37Q100 66 77 75Z","@e1","@e3")
			art += _p("M38 61 72 71 72 96 49 83Z",EDGE)
			art += _line("M25 105 36 93H46L54 81","@m0",3)
			x = 79
			y = 46
		Family.WATER:
			art = _p("M7 118Q12 82 45 74Q23 40 55 13Q47 39 66 56Q86 76 103 47Q111 29 89 21Q115 15 121 36Q128 75 87 85Q30 84 16 122Z",MET,VOID,4)
			art += _p("M15 99Q28 78 52 78Q26 65 31 39Q59 65 77 69Q103 74 115 56Q108 84 71 82Q40 82 15 99Z",CLOTH)
			art += _line("M50 29Q46 51 76 65M92 76Q115 70 116 49","@m0",3)
			art += _p("M43 71 63 77 55 88 35 90Z",EDGE)
			art += _spot(70,13,7,"@e0",VOID,3)
			art += _spot(26,60,5,"@e1",VOID)
			x = 82
			y = 39
		Family.COLD:
			art = _p("M5 123 22 86 58 54 74 73 42 106Z",MET,VOID,4)
			art += _p("M10 118 51 72 57 78Z","@e0")
			art += _p("M42 68 18 42 49 46 48 10 69 31 115 5 102 43 122 66 85 68 90 99 61 84Z",CLOTH,VOID,4)
			art += _p("M24 45 58 51 52 21 68 49 107 15 86 55 113 62 76 62 85 88 66 72Z","@e0")
			art += _p("M28 66 60 67 65 97 41 88Z",EDGE)
			x = 78
			y = 49
		Family.LIGHTNING:
			art = _p("M6 120 33 78 19 74 61 54 49 42 98 8 80 38 110 46 61 73 77 77 38 96Z",EDGE,VOID,4)
			art += _p("M30 46 70 13 61 34 85 21 121 12 111 42 101 38 120 64 77 82 89 65 54 78Z",MET,VOID,4)
			art += _p("M20 107 48 77 34 76 81 51 59 74 68 77Z",CLOTH)
			art += _line("M37 47 55 33M103 54 111 61 90 71","@m0",3)
			x = 82
			y = 43
		Family.ARCANE:
			art = _p("M7 118 17 93 47 63 65 70 33 105Z",CLOTH,VOID,4)
			art += _p("M6 121 13 98 32 103Z",MET)
			art += _spot(80,48,38,"none",MET,9)
			art += _p("M50 26Q62 45 35 46Q55 52 45 77L70 85Q40 96 28 79Q18 49 50 26Z",EDGE)
			art += _line("M39 59Q109 4 120 26Q131 51 64 74",VOID,7)
			art += _line("M39 59Q109 4 120 26Q131 51 64 74","@e1",3.5)
			art += _spot(108,20,10,EDGE,VOID,3)+_spot(106,18,4,"@t0")
			art += _flare(92,88,10)
			x = 80
			y = 47
		Family.EARTH:
			art = _p("M7 119 11 97 43 65 53 44 79 63 57 93 33 115Z",EDGE,VOID,5)
			art += _p("M14 97 25 86 42 103 27 118 11 118Z",MET)
			art += _p("M37 38 65 10 102 7 122 28 113 68 88 84 52 75Z",CLOTH,VOID,5)
			art += _p("M42 40 66 13 100 11 112 24 79 23 60 51Z",MET)
			art += _p("M110 32 119 30 110 67 88 78 72 67 95 54Z","@e3")
			art += _p("M28 62 58 55 73 86 54 98Z",MET)
			art += _line("M41 69 58 87M54 35 71 17","@m0",3)
			x = 82
			y = 45
		_:
			return _basic_staff(tier,family)
	art += _jewel(family,x,y,20)
	if tier == Tier.MYTHIC:
		art += _flare(x+16,y-14,8)
	return art

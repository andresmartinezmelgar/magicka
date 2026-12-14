extends "res://Menus/Equipment/RelicDrawing.gd"
## Botas, tocados y petos. El perfil depende de la familia y el metal de la calidad.

static func _basic_boots(tier: int,family: int) -> String:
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

static func _basic_hat(tier: int,family: int) -> String:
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

static func _basic_chest(tier: int,family: int) -> String:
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

static func hat(tier: int, family: int) -> String:
	# La altura de la insignia sigue la frente de cada modelo.
	var art := ""
	var y := 62
	match family:
		Family.LIFE:
			# Capucha del bosque con dos brotes y visera de hojas.
			art = _p("M8 100Q26 76 24 52Q26 28 62 19Q90 26 98 50L103 74 119 100 90 114 66 96 36 116Z",CLOTH,VOID,5)
			art += _p("M31 101Q33 49 64 50Q95 53 98 101Q65 88 31 101Z","@e3")
			art += _mirror(_p("M61 49Q19 45 12 9Q52 10 61 49Z",CLOTH))
			art += _mirror(_line("M24 18 54 44","@e0",3))
			art += _p("M64 6Q42 29 64 50Q89 22 64 6Z",MET)
			art += _mirror(_p("M64 51Q36 37 9 68L28 67 15 88Q46 83 64 51Z",MET))
			art += _mirror(_line("M57 53 27 68","@m0",3))
			art += _mirror(_p("M26 94 37 82 40 104 31 112Z",EDGE))
			y = 50
		Family.SHIELD:
			# Casco cerrado. La ranura oscura separa visor y mentonera.
			art = _p("M27 107 17 58Q18 19 64 16Q110 19 111 58L101 107 64 122Z",MET,VOID,5)
			art += _p("M50 46 46 15 64 5 82 15 78 46Z",CLOTH)
			art += _mirror(_p("M32 64 8 42 13 83 30 96Z",EDGE))
			art += _p("M25 51Q64 68 103 51L100 72 64 88 28 72Z",VOID)
			art += _mirror(_p("M64 44 31 34 18 49 64 68Z",EDGE))
			art += _mirror(_p("M64 81 30 69 36 102 64 118Z",CLOTH))
			art += _mirror(_line("M39 81 43 97M51 85 54 103","@e0",3))
			art += _p("M64 41 75 55 64 109 53 55Z",MET)
			y = 37
		Family.FIRE:
			# Pico partido en lenguas de fuego, con un ala ancha y asimétrica.
			art = _p("M8 89Q21 77 30 74L22 38 44 49Q65 34 54 5Q91 19 86 47L104 29 97 76Q119 80 123 94Q89 124 35 112L6 102Z",CLOTH,VOID,5)
			art += _p("M33 72Q55 50 42 28L57 43 68 22Q84 47 71 62L91 52 85 79Z","@e1","@e3",2)
			art += _p("M7 90Q60 102 120 83L122 95Q93 128 8 103Z",MET)
			art += _p("M18 85 30 60Q55 80 101 58L103 79Q61 102 18 85Z",EDGE)
			art += _line("M20 99Q83 117 115 93","@m0",3)
			y = 74
		Family.WATER:
			# Gorro de marea rematado en una ola hueca.
			art = _p("M20 87Q23 19 77 11Q112 5 120 41Q116 66 94 58Q79 48 94 36Q77 32 78 49L96 78 114 94 91 110 29 106Z",CLOTH,VOID,5)
			art += _p("M30 69Q44 10 91 17Q109 20 112 32Q93 20 84 26Q57 28 55 64Z",MET)
			art += _p("M27 64Q58 75 90 61L102 80 45 94 21 84Z",EDGE)
			art += _p("M6 80Q29 107 72 86Q101 72 121 88Q109 88 105 102Q68 124 25 110Q8 102 6 80Z",CLOTH,VOID,4)
			art += _line("M18 94Q39 112 78 94Q101 83 111 88","@e0",4)
			art += _spot(102,45,7,"@e0",VOID)
			y = 69
		Family.COLD:
			# Corona de hielo. Los carámbanos cuelgan por debajo de la banda.
			art = _p("M6 34 36 54 34 19 50 36 64 5 78 36 95 19 92 54 122 34 104 98 64 110 24 98Z",CLOTH,VOID,5)
			art += _mirror(_p("M13 46 36 66 30 110 21 94Z",MET))
			art += _mirror(_p("M30 63 50 73 43 119 33 101Z","@e1"))
			art += _mirror(_p("M34 22 57 53 46 64Z",MET))
			art += _p("M64 8 83 54 64 87 45 54Z","@e0")
			art += _p("M14 58 64 74 114 58 105 84 64 101 23 84Z",MET)
			art += _mirror(_line("M23 70 53 80","@m0",3))
			y = 66
		Family.LIGHTNING:
			# Yelmo alado con un penacho en zigzag.
			art = _p("M24 61 53 30 92 6 77 30 104 24 87 50Q108 61 104 105L64 92 24 113Z",CLOTH,VOID,5)
			art += _p("M38 52 85 14 67 37 90 32 65 64Z",EDGE)
			art += _mirror(_p("M43 69 5 29 10 68 22 65 11 80 40 100Z",MET,VOID,4))
			art += _mirror(_line("M13 47 29 69 21 72 35 86","@m0",3.5))
			art += _p("M34 73 64 49 94 73 101 111 80 99 64 85 45 101 27 114Z",MET)
			art += _mirror(_p("M38 73 60 79 42 91Z",VOID))
			y = 58
		Family.ARCANE:
			# Sombrero alto y retorcido, con la punta flotante.
			art = _p("M5 88Q11 75 27 74L46 37 33 20 83 28 105 51 84 53 101 77Q118 78 123 91Q78 123 5 103Z",CLOTH,VOID,5)
			art += _p("M26 6 67 11 75 22 36 16Z",MET)
			art += _p("M44 28 76 33 53 43 81 49 36 63 48 41Z","@e1",VOID,2)
			art += _p("M27 63 63 70 94 56 103 78 68 92 19 84Z",EDGE)
			art += _p("M6 78Q61 111 122 76L120 97 69 117 9 103Z",MET)
			art += _line("M14 90 65 106 111 89","@m0",3)
			art += _flare(105,27,11)
			y = 72
		Family.EARTH:
			# Máscara de piedra con cuernos curvos.
			art = _p("M27 42 46 19 82 19 101 42 106 83 86 107 64 118 42 107 22 83Z",CLOTH,VOID,5)
			art += _mirror(_p("M44 46Q10 51 18 9Q-14 62 36 82Z",EDGE,VOID,4))
			art += _mirror(_line("M11 38 23 35M15 54 30 47","@t3",3))
			art += _p("M36 29 64 9 92 29 104 67 64 51 24 67Z",MET)
			art += _mirror(_p("M31 65 57 59 64 90 51 110 34 98Z","@e2"))
			art += _mirror(_p("M31 64 55 68 55 83 39 80Z",VOID))
			art += _mirror(_line("M39 71 51 75","@e0",3))
			art += _p("M64 57 76 94 64 113 52 94Z",EDGE)
			y = 42
		_:
			return _basic_hat(tier,family)
	art += _jewel(family,64,y,17)
	if tier == Tier.MYTHIC:
		art += _flare(79,y-12,7)
	return art

static func boots(tier: int, family: int) -> String:
	var art := ""
	var x := 50
	var y := 38
	match family:
		Family.LIFE:
			# Botín flexible con una caña de hojas superpuestas.
			art = _p("M22 104Q18 89 34 61L29 32 70 29Q54 76 88 79Q113 78 117 98Q90 112 56 105L29 114Z",CLOTH,VOID,5)
			art += _p("M18 96Q52 96 76 99Q109 97 117 87L118 100Q87 117 53 107L24 114Z",MET)
			art += _p("M31 65Q2 54 7 11Q43 15 53 40Q44 19 63 5Q83 14 70 43L98 21Q95 58 58 72Z",CLOTH,VOID,4)
			art += _line("M15 22 39 49M62 15 60 41M89 33 67 56","@e0",3)
			art += _p("M25 67Q53 74 75 55L71 73 42 86 23 80Z",EDGE)
			art += _p("M70 94Q89 66 114 72Q111 96 70 94Z",MET)
			y = 47
		Family.SHIELD:
			# Greba recta, placas articuladas y puntera chata.
			art = _p("M19 11 80 11 74 62 91 76 111 78 120 93 118 112 17 112 14 88 24 65Z",MET,VOID,5)
			art += _p("M28 34 74 30 63 70 40 77 25 64Z",CLOTH)
			art += _p("M12 12 86 12 81 38 51 56 17 40Z",EDGE)
			art += _p("M17 79 25 62 55 74 43 99 16 96Z",MET)
			art += _p("M52 93 69 57 83 68 70 98Z",EDGE)
			art += _p("M72 96 86 70 110 75 121 97Z",MET)
			art += _p("M15 96H121L118 113H16Z","@m3")
			art += _line("M22 101H114M94 81H107","@m0",3)
			y = 32
		Family.FIRE:
			# Talón alto con espolón y puntera partida.
			art = _p("M21 113 27 81 14 44 26 49 17 14 45 30 63 6 72 26 93 13 74 62 92 83 111 77 122 95 113 111 72 109 45 90 38 114Z",CLOTH,VOID,5)
			art += _p("M17 54 6 38 14 75 38 90 60 69 63 55 42 70Z",MET)
			art += _p("M22 85 43 90 36 117 20 117Z",EDGE)
			art += _p("M43 80Q75 101 85 92L119 87 121 104 110 114 74 113Z",MET)
			art += _p("M66 91 78 58 90 80 111 63 104 92 85 100Z",EDGE)
			art += _line("M27 29 38 54M82 100 109 99","@t0",3)
			x = 54
			y = 43
		Family.WATER:
			# Aletas en el talón y suela curva de espuma.
			art = _p("M26 30Q46 12 79 24Q52 79 99 73Q114 72 121 84Q113 109 66 108L22 95Z",CLOTH,VOID,5)
			art += _p("M46 66Q8 74 6 46L26 48Q7 38 10 16Q40 20 46 66Z",MET)
			art += _p("M23 27Q52 35 81 9Q85 38 67 53L40 58Z",EDGE)
			art += _p("M10 86Q23 54 62 75Q98 95 108 62Q132 89 101 105Q81 116 51 102Q22 90 10 105L17 91Z",MET)
			art += _line("M21 82Q40 72 63 89Q88 107 110 86","@m0",4)
			art += _p("M43 83Q70 46 91 62Q74 66 69 89Z",CLOTH)
			x = 49
			y = 45
		Family.COLD:
			# Patín con hoja hueca y puño de cristales.
			art = _p("M27 27 75 28 67 62 86 76 110 76 121 89 107 97 21 94 18 68Z",CLOTH,VOID,5)
			art += _p("M22 59 9 10 35 24 48 5 64 25 89 10 73 59 45 67Z",MET,VOID,4)
			art += _p("M14 18 35 30 30 54ZM81 21 65 34 66 53Z","@e0")
			art += _p("M27 86 35 105H45L49 87H79L84 105H93L99 89Z",EDGE)
			art += _p("M17 67 46 80 69 60 80 74 104 75 119 89 18 90Z",MET)
			art += _p("M8 105H98Q118 105 121 96Q121 118 94 118H16Z",EDGE,VOID,3)
			art += _line("M21 111H95","@t0",3)
			x = 47
			y = 42
		Family.LIGHTNING:
			# Zapatilla baja con talonera alada.
			art = _p("M19 85 36 54 70 44 89 67 105 68 123 82 110 98 67 108 15 104Z",CLOTH,VOID,5)
			art += _p("M41 79 9 63 23 55 5 32 32 43 23 10 57 30 64 58Z",MET,VOID,4)
			art += _line("M35 23 47 45 19 42 39 62","@m0",3)
			art += _p("M20 95 51 94 78 97 120 81 115 99 65 116 31 108 8 109Z",EDGE)
			art += _p("M38 85 76 61 74 75 108 69 59 98 63 83Z",MET)
			art += _line("M68 79 89 77","@m0",3)
			x = 59
			y = 54
		Family.ARCANE:
			# Babucha de punta enrollada con un hueco interior.
			art = _p("M18 37 31 24 76 33 64 75Q76 99 99 76Q87 80 86 65Q90 47 109 55Q134 70 110 98Q95 116 60 108L42 102 37 114 12 108 19 85 29 64Z",CLOTH,VOID,5)
			art += _p("M16 85 41 93Q108 126 116 69Q135 90 104 108Q85 122 40 104L34 116 11 110Z",EDGE)
			art += _p("M17 58 8 26 35 33 46 9 60 29 85 18 70 56 42 69Z",MET)
			art += _p("M28 65 47 76 64 60 73 73 47 91 20 78Z",EDGE)
			art += _spot(101,65,8,MET,VOID)
			art += _flare(100,62,7)
			x = 46
			y = 45
		Family.EARTH:
			# Bota de bloques, puntera de roca y tacos de piedra.
			art = _p("M14 40 38 17 74 22 81 38 75 62 104 67 120 86 117 108 14 108 8 83 21 68Z",CLOTH,VOID,5)
			art += _p("M8 32 28 12 52 16 67 10 90 28 81 52 66 61 23 60Z",MET,VOID,4)
			art += _p("M14 40 28 18 34 47 26 56ZM84 29 67 17 74 49Z","@m3")
			art += _p("M11 97 120 95 115 117 94 117 87 109 79 117 61 117 54 108 48 117 17 117Z",EDGE)
			art += _p("M8 94 20 67 42 68 52 96ZM53 96 61 70 80 59 107 64 119 82 116 96Z",MET)
			art += _line("M67 77 84 70 104 73 110 83M20 85 28 74 37 77","@m0",3)
			y = 39
		_:
			return _basic_boots(tier,family)
	art += _jewel(family,x,y,16)
	if tier == Tier.MYTHIC:
		art += _flare(x+13,y-12,7)
	return art

static func chest(tier: int, family: int) -> String:
	var art := ""
	var y := 55
	match family:
		Family.LIFE:
			# Túnica rematada en pétalos y esclavina de hojas.
			art = _p("M40 17 64 29 88 17 97 52 85 76 101 104 83 99 64 122 45 99 27 104 43 76 31 52Z",CLOTH,VOID,5)
			art += _mirror(_p("M64 46Q28 4 9 50L19 49 6 72Q44 74 64 46Z",CLOTH,VOID,4))
			art += _mirror(_p("M52 56Q9 45 15 10Q52 16 52 56Z",MET))
			art += _mirror(_line("M24 21 45 46M16 65 34 52","@m0",3))
			art += _mirror(_p("M64 87 30 65 47 82 35 99Z",EDGE))
			art += _p("M64 63Q39 91 64 116Q89 91 64 63Z",MET)
			art += _line("M64 82V108","@m0",3)
			y = 49
		Family.SHIELD:
			# Coraza cerrada con cubrehombros redondos y falda de láminas.
			art = _p("M27 21 43 14 64 22 85 14 101 21 103 54 88 78 87 101 64 122 41 101 40 78 25 54Z",MET,VOID,5)
			art += _mirror(_p("M43 24Q4 13 5 61L37 68 47 51Z",MET,VOID,4))
			art += _mirror(_line("M13 44 31 53M12 52 31 60","@m0",3))
			art += _p("M28 34 64 24 100 34 88 78 64 97 40 78Z",EDGE)
			art += _p("M38 40 64 33 90 40 80 74 64 85 48 74Z",CLOTH)
			art += _p("M35 72 64 90 93 72 89 94 64 114 39 94Z","@m3")
			art += _line("M42 89 64 104 86 89","@m0",3)
			art += _spot(64,97,7,EDGE,VOID)
		Family.FIRE:
			# Hombreras en llamas y cintura en punta.
			art = _p("M27 35 44 22 64 39 84 22 101 35 91 80 80 108 64 121 48 108 37 80Z",CLOTH,VOID,5)
			art += _mirror(_p("M52 50Q17 62 8 28L22 37Q14 19 24 5Q25 23 43 31L40 12Q58 22 52 50Z",CLOTH,VOID,4))
			art += _mirror(_p("M51 40 15 49 7 70 27 63 48 84 64 91Z",MET))
			art += _mirror(_line("M17 56 33 54 46 69","@m0",3))
			art += _mirror(_p("M64 85 32 71 45 98 64 117Z",EDGE))
			art += _p("M64 77 73 91 64 106 55 91Z","@e1")
		Family.WATER:
			# Escamas redondas con dos aletas y cola partida.
			art = _p("M39 16Q63 43 89 16L100 60 81 87 97 111 75 106 64 121 53 106 31 111 47 87 28 60Z",CLOTH,VOID,5)
			art += _mirror(_p("M52 43Q23 3 6 41Q21 39 13 55L9 68Q30 73 47 58Z",MET,VOID,4))
			art += _mirror(_line("M14 34Q39 24 37 58M24 40 25 60","@m0",3))
			for i in 3:
				var sy := 63-i*13
				art += _at(_p("M-28 0Q-25 23 0 34Q25 23 28 0Q0 14-28 0Z",MET if i%2==0 else CLOTH),64,sy,0.82+i*0.15)
			art += _mirror(_p("M63 93 40 82 35 106 54 100 63 115Z",EDGE))
			y = 43
		Family.COLD:
			# Gola de cristal y carámbanos largos entre las placas.
			art = _p("M31 28 48 15 64 32 80 15 97 28 95 78 79 105 64 121 49 105 33 78Z",MET,VOID,5)
			art += _mirror(_p("M48 54 26 5 20 30 5 19 15 57 7 91 32 69Z",CLOTH,VOID,4))
			art += _mirror(_p("M23 52 26 17 39 53 26 72Z","@e0"))
			art += _mirror(_p("M24 62 47 64 32 112Z",MET))
			art += _mirror(_p("M64 94 35 68 45 87 64 110Z",EDGE))
			art += _p("M64 71 76 89 64 117 52 89Z","@e0")
			art += _mirror(_line("M15 38 20 56 15 73","@e0",3))
		Family.LIGHTNING:
			# Peto corto con dos puntas en cada ala.
			art = _p("M26 26 42 21 64 36 86 21 102 26 84 82 98 96 64 114 30 96 44 82Z",MET,VOID,5)
			art += _mirror(_p("M64 57 10 7 16 40 5 35 23 67 15 68 43 86Z",CLOTH,VOID,4))
			art += _mirror(_p("M51 53 21 28 29 47 18 43 44 70 39 53Z",EDGE))
			art += _p("M45 75 84 55 72 76 90 72 51 115 56 88 38 91Z",CLOTH)
			art += _line("M61 79 73 78 56 99","@e0",3)
			y = 51
		Family.ARCANE:
			# Manto de cuello alto abierto por el centro.
			art = _p("M37 33 23 8 54 20 64 39 74 20 105 8 91 33 113 48 101 63 121 112 86 100 64 121 42 100 7 112 27 63 15 48Z",CLOTH,VOID,5)
			art += _p("M64 47 85 86 64 116 43 86Z","@e3")
			art += _mirror(_p("M64 48 33 33 11 51 33 62 11 106 42 94Z",MET))
			art += _mirror(_p("M64 46 32 13 48 51 43 94Z",EDGE))
			art += _mirror(_line("M23 91 34 82 38 69","@m0",3))
			art += _p("M64 71 74 89 64 106 54 89Z",EDGE)
			art += _flare(64,87,9)
			y = 50
		Family.EARTH:
			# Bloques de roca, hombros bajos y cinturón ancho.
			art = _p("M28 24 51 18 64 26 77 18 100 24 109 66 98 72 105 112 23 112 30 72 19 66Z",CLOTH,VOID,5)
			art += _mirror(_p("M8 29 30 11 48 17 54 45 36 67 10 62 5 47Z",MET,VOID,4))
			art += _mirror(_p("M11 33 29 16 42 23 31 42Z","@m0"))
			art += _mirror(_p("M13 37 33 45 38 61 12 55Z","@m3"))
			art += _mirror(_p("M29 70 53 58 64 83 38 90Z",MET))
			art += _p("M22 84 64 94 106 84 108 112 20 112Z",EDGE)
			art += _p("M49 89H79V111H49Z",MET)
			art += _line("M56 96H72V104H56Z","@m0",3)
		_:
			return _basic_chest(tier,family)
	art += _jewel(family,64,y,18)
	if tier == Tier.MYTHIC:
		art += _flare(79,y-12,7)
	return art

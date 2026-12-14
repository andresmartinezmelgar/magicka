extends "res://Menus/Equipment/RelicDrawing.gd"
## Adornos para las piezas elementales. El primer engaste, el ribete y el
## remate de cada modelo se apoyan en su geometría, sin cerrar los huecos.
## El orden en cada fila corresponde a Family.LIFE ... Family.EARTH.

const BOOTS := [
	[Vector2(39,77), "M15 25 36 51M85 92 103 80", Vector2(63,66)],
	[Vector2(33,81), "M23 100H112M57 89 71 67", Vector2(99,85)],
	[Vector2(34,78), "M25 42 17 26M71 99 81 107 109 106", Vector2(92,88)],
	[Vector2(58,81), "M22 83Q33 74 61 91Q88 110 110 87", Vector2(30,75)],
	[Vector2(47,76), "M20 111H95M72 75 82 84H102", Vector2(94,83)],
	[Vector2(38,75), "M17 46 36 56 26 60M64 103 109 90", Vector2(86,83)],
	[Vector2(48,80), "M20 101 34 99Q78 123 104 100", Vector2(101,65)],
	[Vector2(28,83), "M63 74 82 66 103 73 111 83M24 99H109", Vector2(86,83)]
]

const HATS := [
	[Vector2(32,98), "M21 25 43 40M88 39 106 23", Vector2(96,98)],
	[Vector2(64,91), "M21 47 44 59M84 59 107 47M37 78 46 97M91 78 82 97", Vector2(64,14)],
	[Vector2(97,77), "M21 98Q66 115 108 95M58 31 62 19 74 38", Vector2(27,80)],
	[Vector2(101,44), "M35 55Q59 7 100 25M27 99Q41 110 64 101", Vector2(94,92)],
	[Vector2(31,72), "M39 36 47 51M89 36 81 51M64 18V38", Vector2(97,72)],
	[Vector2(65,32), "M15 52 26 69 20 74 35 87M113 52 102 69 108 74 93 87", Vector2(64,82)],
	[Vector2(62,34), "M14 92 64 109 113 91M42 13 61 15", Vector2(64,107)],
	[Vector2(64,94), "M13 41 22 55 36 61M115 41 106 55 92 61", Vector2(64,16)]
]

const CHESTS := [
	[Vector2(64,96), "M25 28 39 43 25 56M103 28 89 43 103 56", Vector2(64,75)],
	[Vector2(64,96), "M14 46 31 53M114 46 97 53M43 90 64 104 85 90", Vector2(64,25)],
	[Vector2(64,96), "M13 59 29 54 43 69M115 59 99 54 85 69", Vector2(64,80)],
	[Vector2(64,95), "M13 40Q29 20 37 50M115 40Q99 20 91 50M43 69 64 83 85 69", Vector2(64,75)],
	[Vector2(64,93), "M28 34 27 60 34 79M100 34 101 60 94 79", Vector2(64,24)],
	[Vector2(64,86), "M22 31 32 51 24 48 41 65M106 31 96 51 104 48 87 65", Vector2(64,70)],
	[Vector2(64,90), "M20 49 34 45 26 91 39 85M108 49 94 45 102 91 89 85", Vector2(64,68)],
	[Vector2(64,100), "M13 34 30 20 42 27M115 34 98 20 86 27M29 52 21 55M99 52 107 55", Vector2(64,77)]
]

const STAVES := [
	[Vector2(23,94), "M16 106Q24 91 44 85Q60 82 61 69M34 41 46 52", Vector2(59,76)],
	[Vector2(21,105), "M30 98 54 74M56 29 85 13 109 25", Vector2(54,73)],
	[Vector2(44,91), "M26 104 35 93 48 94 53 81M94 61 106 51", Vector2(58,74)],
	[Vector2(29,93), "M48 30Q46 56 70 66M50 79Q98 88 113 62", Vector2(53,81)],
	[Vector2(29,100), "M19 111 47 78M41 54 61 67 72 80", Vector2(47,80)],
	[Vector2(39,88), "M27 101 47 79 41 77 63 65M98 49 109 58", Vector2(61,70)],
	[Vector2(20,105), "M31 94 47 77M51 25Q73 1 101 16", Vector2(42,72)],
	[Vector2(25,107), "M45 37 68 16 97 12M36 67 56 89", Vector2(54,77)]
]

# Se comparten los engastes entre el sello y el anillo de su misma familia.
const RINGS := [
	[Vector2(31,94), "M24 64Q23 97 51 106M79 107 95 94", Vector2(93,95)],
	[Vector2(42,109), "M22 74V90L42 109H86L106 90V79", Vector2(86,109)],
	[Vector2(64,112), "M25 70 33 91 64 113 94 91 101 81", Vector2(31,89)],
	[Vector2(24,93), "M17 71Q18 101 54 109Q76 113 91 100", Vector2(86,103)],
	[Vector2(64,114), "M24 75 36 97 64 114 91 98 101 81", Vector2(36,96)],
	[Vector2(34,106), "M35 83 31 108 83 103 102 81", Vector2(85,101)],
	[Vector2(43,101), "M26 73Q27 94 52 104Q76 116 97 93", Vector2(92,99)],
	[Vector2(24,85), "M23 84 41 107 82 110 105 85", Vector2(103,85)]
]

static func _stud(p: Vector2) -> String:
	return _at(_p("M-9 0 0-11 9 0 0 11Z",MET,VOID,2.4)+_line("M-4 0 0-6 4 0","@m0",2),p.x,p.y,1.0)

static func draw(slot: int, family: int, stage: int) -> String:
	var row: Array = [BOOTS,HATS,CHESTS,STAVES,RINGS,RINGS][slot][family-Family.LIFE]
	var art := ""
	if stage >= 2:
		art += _line(row[1],VOID,7.5)+_line(row[1],"@m1",4.4)+_line(row[1],"@m0",1.3)
	art += _stud(row[0])
	if stage >= 3:
		art += _stud(row[2])+_flare(row[2].x,row[2].y,7)
	return art

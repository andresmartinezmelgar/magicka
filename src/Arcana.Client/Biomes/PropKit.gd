extends RefCounted
## Modelos de baja poligonización. Se crean solo los cuatro del bioma actual.
## Cada pieza lleva la luz pintada en sus caras y comparte el mismo material.
enum Biome { FOREST, CITY, RUINS, SANCTUARY, DESERT, FROZEN, VOLCANIC, CRYSTAL, MARSH, FUNGAL }
const GOLD := Color("deb063")
const MOSS := Color("6b9652")
const IVORY := Color("f5dbad")
const ROCK := Color("636678")
const BARK := Color("795137")

var _points := PackedVector3Array()
var _colors := PackedColorArray()

func make(theme: int, variant: int) -> ArrayMesh:
	_points.clear()
	_colors.clear()
	var small := variant >= 2
	var alt := variant % 2 == 1
	var center := Vector3.ZERO
	match theme:
		Biome.FOREST:
			if small:
				_tuft(center, MOSS, alt)
				_tuft(Vector3(-0.4,0,0.2), Color("427845"), not alt)
			else:
				_pine(false, alt)
		Biome.CITY:
			if small:
				_lamp(alt)
			else:
				_tower(alt)
		Biome.RUINS:
			_column(small, alt)
		Biome.SANCTUARY:
			_altar(small, alt)
		Biome.DESERT:
			if small or alt:
				_rock(center, 0.68 if small else 1.14, Color("c57948"))
				_rock(Vector3(0.52,0,0.43), 0.42, Color("e6ad68"))
				_tuft(Vector3(-0.52,0,0.23), MOSS, false)
			else:
				_palm()
		Biome.FROZEN:
			if small or alt:
				_crystals(small, alt, true)
			else:
				_pine(true, false)
		Biome.VOLCANIC:
			_basalt(small, alt)
		Biome.CRYSTAL:
			_crystals(small, alt, false)
		Biome.MARSH:
			if small:
				_lily(center, 0.75, alt)
				_lily(Vector3(0.62,0.02,0.48), 0.38, not alt)
			else:
				_reeds(alt)
		Biome.FUNGAL:
			_mushroom(center, 0.48 if small else 1.0, alt)
			_mushroom(Vector3(0.6,0,0.46), 0.32 if small else 0.57, not alt)
			if not small:
				_mushroom(Vector3(-0.72,0,0.18), 0.41, alt)

	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _points
	arrays[Mesh.ARRAY_COLOR] = _colors
	var mesh := ArrayMesh.new()
	mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
	return mesh

func _tri(a: Vector3, b: Vector3, c: Vector3, color: Color) -> void:
	_points.append_array(PackedVector3Array([a,b,c]))
	_colors.append_array(PackedColorArray([color,color,color]))

func _radial(angle: float) -> Vector3:
	return Vector3(cos(angle), 0, sin(angle))

# Tronco de pirámide. Los anillos descentrados permiten inclinar tallos y cristales.
func _ring(at: Vector3, end: Vector3, r: float, top: float, sides: int, ink: Color, phase := 0.0) -> void:
	for i in sides:
		var angle := phase + TAU * i / sides
		var u := _radial(angle)
		var v := _radial(angle + TAU / sides)
		var face := ink.darkened(0.2 + 0.19 * cos(angle + TAU * 0.5 / sides - 0.4))
		_tri(at + u*r, at + v*r, end + v*top, face)
		if top > 0.0:
			_tri(at + u*r, end + v*top, end + u*top, face)
			_tri(end, end + u*top, end + v*top, ink.lightened(0.06))

func _tier(y: float, h: float, r: float, top: float, sides: int, ink: Color) -> void:
	_ring(Vector3.UP*y, Vector3.UP*(y+h), r, top, sides, ink, PI*0.25)

func _rock(at: Vector3, r: float, ink: Color) -> void:
	_ring(at, at + Vector3(-0.16,0.8,0.05)*r, r, r*0.61, 6, ink, 0.3)

func _frond(at: Vector3, angle: float, reach: float, height: float, drop: float, width: float, ink: Color) -> void:
	var direction := _radial(angle)
	var ridge := at + direction*reach*0.52 + Vector3.UP*height
	var end := at + direction*reach + Vector3.UP*(height-drop)
	for side in [-1,1]:
		var edge: Vector3 = ridge + direction.cross(Vector3.UP)*width*side - Vector3.UP*width*0.72
		var pigment := ink if side > 0 else ink.darkened(0.29)
		_tri(at, ridge, edge, pigment)
		_tri(end, ridge, edge, pigment)

func _tuft(at: Vector3, ink: Color, flower: bool) -> void:
	for i in 6:
		_frond(at, i*2.4, 0.57, 0.31+0.12*(i%3), 0.17, 0.13, ink)
	if flower:
		_ring(at+Vector3.UP*0.46,at+Vector3.UP*0.63,0.22,0.09,5,GOLD)

func _pine(snow: bool, alt: bool) -> void:
	_tier(0,0.75,0.24,0.14,6,BARK)
	var leaves := Color("397557") if alt else Color("246250")
	for i in 3:
		var h := 0.38 + i*0.64
		var width := 1.36 - i*0.27
		var tint := Color("387394") if snow else leaves.lerp(Color("9cb84d"),0.19*i)
		_ring(Vector3.UP*h,Vector3.UP*(h+1.35),width,0,8,tint,i*0.47)
		if snow:
			_ring(Vector3.UP*(h+0.27),Vector3.UP*(h+1.39),width*0.86,0,8,Color("d4eef5"),i*0.47)

func _tower(alt: bool) -> void:
	var roof := Color("a05648") if alt else Color("497199")
	_tier(0,1.52,1.21,1.14,4,Color("80756e"))
	for x in [-0.38,0.38]:
		var p := Vector3(x,0.64,0.863)
		_ring(p,p+Vector3.UP*0.48,0.17,0.17,4,Color("ffc377"),0.785)
	_tier(1.48,0.14,1.47,1.47,4,Color("533e40"))
	_tier(1.62,0.35,1.46,1.06,4,roof.darkened(0.16))
	_tier(1.97,0.36,1.14,0.66,4,roof)
	_tier(2.33,0.37,0.74,0.25,4,roof.lightened(0.07))
	var chimney := Vector3(0.58 if alt else -0.58,1.98,-0.17)
	_ring(chimney,chimney+Vector3.UP*0.64,0.21,0.21,4,Color("524251"),PI*0.25)
	_tier(2.7,0.23,0.26,0,4,GOLD)

func _lamp(alt: bool) -> void:
	_tier(0,0.5,0.47,0.34,4,ROCK)
	_tier(0.5,0.35,0.31,0.31,4,Color("ffb854") if alt else IVORY)
	_tier(0.85,0.21,0.52,0.36,4,Color("536084"))
	_tier(1.06,0.13,0.28,0.14,4,GOLD)

func _column(small: bool, alt: bool) -> void:
	var stone := Color("98936e")
	if small:
		_rock(Vector3.ZERO,0.74,stone)
		_tuft(Vector3(0.5,0,0),MOSS,false)
		return
	var h := 1.18 if alt else 1.82
	_tier(0,0.32,1.13,1.03,4,stone)
	_tier(0.32,0.21,0.8,0.71,8,stone.lightened(0.09))
	_tier(0.53,h,0.66,0.56,8,stone)
	_tier(h+0.51,0.26,0.62,0.94,4,stone.darkened(0.2))
	_tier(h+0.77,0.12,0.94,0.84,4,MOSS)
	for i in 4:
		_rock(Vector3(-0.47+i*0.16,h+0.67-i*0.29,0.47),0.29,MOSS)
	_tuft(Vector3(0.68,0,0.32),MOSS,true)

func _altar(small: bool, alt: bool) -> void:
	var stone := Color("635284")
	_tier(0,0.3,0.71 if small else 1.2,0.56 if small else 0.94,6,stone)
	_tier(0.3,0.09,0.56 if small else 0.94,0.54 if small else 0.88,6,GOLD)
	if small:
		_tier(0.39,0.53,0.44,0,6,Color("c4dfff") if alt else GOLD)
		return
	_tier(0.39,0.94,0.66,0.49,6,stone)
	_tier(1.33,0.13,0.61,0.61,6,GOLD)
	# Media luna orientada a la cámara, con un engaste central de amatista.
	var center := Vector3.UP*2.31
	for i in 12:
		var a := i*0.37 - 2.22
		var b := a+0.37
		var u := Vector3(sin(a),-cos(a),0.66*cos(a))
		var v := Vector3(sin(b),-cos(b),0.66*cos(b))
		var p := center + u*0.86
		var q := center + v*0.86
		var s := center + u*(0.6+0.26*pow(a/2.22,2))
		var t := center + v*(0.6+0.26*pow(b/2.22,2))
		_tri(p,q,t,GOLD)
		_tri(p,t,s,IVORY)
	_ring(center-Vector3.UP*0.13,center+Vector3.UP*0.29,0.24,0,5,Color("b497fd"))

func _palm() -> void:
	_rock(Vector3.ZERO,0.91,Color("c99055"))
	var top := Vector3(0.21,2.1,0.1)
	_ring(Vector3.ZERO,top,0.22,0.14,6,BARK)
	for i in 10:
		var inner := i%2 == 0
		_frond(top,i*0.628,1.03 if inner else 1.56,0.53 if inner else 0.28,
			0.33 if inner else 0.84,0.32,Color("91b446") if inner else Color("449353"))

func _crystals(small: bool, alt: bool, frost: bool) -> void:
	var cool := Color("5eafdf") if frost else Color("3ad8cc")
	var warm := Color("9cd8f7") if frost else Color("b072f0")
	var size := 0.42 if small else 1.0
	for i in 3:
		var at := _radial(i*2.1)*(0.0 if i==0 else 0.63)*size
		var h := (2.79-i*0.54)*size
		var tip := at*1.6 + Vector3.UP*h
		var tint := cool if (i==0)==alt else warm
		var radius := 0.47*size
		_ring(at,at.lerp(tip,0.7),radius,radius*0.9,5,tint)
		_ring(at.lerp(tip,0.7),tip,radius*0.9,0,5,tint.lightened(0.33))

func _basalt(small: bool, alt: bool) -> void:
	var size := 0.49 if small else 1.0
	for i in 3:
		var at := Vector3.ZERO if i==0 else _radial(0.65+2.2*i)*0.95*size
		var h := (2.36-i*0.62)*size
		var p := at+Vector3.UP*h
		var ink := Color("57414a") if alt else Color("413a4c")
		_ring(at,p,0.58*size,0.51*size,6,ink)
		_ring(p,p+Vector3.UP*0.13,0.52*size,0.48*size,6,Color("ff8034"))
		_ring(p+Vector3.UP*0.13,p+Vector3.UP*0.26,0.48*size,0.35*size,6,ink)

func _lily(at: Vector3, r: float, bloom: bool) -> void:
	for i in 9:
		_tri(at+Vector3.UP*0.03,at+_radial(i*0.628)*r+Vector3.UP*0.06,
			at+_radial((i+1)*0.628)*r+Vector3.UP*0.06,Color("4b8460"))
	if bloom:
		for i in 6:
			_frond(at+Vector3.UP*0.08,i*1.047,0.36,0.29,0.03,0.13,Color("f6aecb"))
		_ring(at,at+Vector3.UP*0.36,0.09,0.13,5,GOLD)

func _reeds(alt: bool) -> void:
	_lily(Vector3(-0.63,0,0.62),0.73,alt)
	for i in 8:
		_frond(Vector3.ZERO,i*2.4,1.16,1.12-(i%3)*0.21,0.56,0.22,MOSS)
	for i in 3:
		var tip := _radial(i*2.15)*0.59+Vector3.UP*(1.84-i*0.21)
		_ring(Vector3.ZERO,tip,0.06,0.04,4,MOSS)
		_ring(tip,tip*1.22,0.13,0.11,5,Color("be763f"))

func _mushroom(at: Vector3, size: float, alt: bool) -> void:
	var end := at + Vector3.UP*1.39*size
	var cap := Color("da5b81") if alt else Color("9465cf")
	_ring(at,end,0.29*size,0.18*size,6,Color("d5adc4"))
	_ring(end-Vector3.UP*0.19*size,end,0.69*size,0.96*size,8,IVORY)
	_ring(end,end+Vector3.UP*0.59*size,0.96*size,0.43*size,8,cap)
	for i in 4:
		var spot := end+_radial(i*1.57+0.35)*0.57*size+Vector3.UP*0.41*size
		_ring(spot,spot+Vector3.UP*0.16*size,0.16*size,0.12*size,5,IVORY)

extends Sprite3D
## La familia identifica el mismo modelo del inventario y de la mano.
const Relics = preload("res://Menus/Equipment/Relics.gd")
func present(slot: int, tier: int, family := -1) -> void:
	# Los paquetes antiguos sin familia mantienen la pieza sellada.
	texture = Relics.icon(Vector4i(slot,tier,family if family >= 0 else Relics.Family.SEALED,0))
	pixel_size = 1.48 / texture.get_width()

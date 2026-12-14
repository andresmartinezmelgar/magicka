extends Sprite3D
## La réplica de botín no incluye familia ni mejoras hasta que se recoge.
const Relics = preload("res://Menus/Equipment/Relics.gd")
func present(slot: int, tier: int) -> void:
	texture = Relics.icon(Vector4i(slot,tier,Relics.Family.SEALED,0))
	pixel_size = 1.48 / texture.get_width()

extends Button

const Style = preload("res://Menus/Skin.gd")

func _ready() -> void:
	Style.clear_button(self)
	accessibility_name = "Tutorial recomendado"
	tooltip_text = "Iniciar o continuar el tutorial interactivo"
	%Start.add_theme_font_override("font", Style.DISPLAY)
	%Start.add_theme_color_override("font_color", Color("fff3d4"))

func fit(small: bool) -> void:
	%Start.add_theme_font_size_override("font_size", 23 if small else 30)
	%TutorialRecommendation.add_theme_font_size_override("font_size", 14 if small else 17)
	%TutorialPointer.custom_minimum_size = Vector2(32, 40) if small else Vector2(40, 50)
	custom_minimum_size = Vector2(320, 48) if small else Vector2(388, 63)

func _draw() -> void:
	var edge := Style.GOLD if is_hovered() or has_focus() else Color("cda66e")
	var s := size
	var r := s.y / 2
	var path := PackedVector2Array([Vector2(1, r), Vector2(r * 0.69, 2), Vector2(s.x - r * 0.69, 2),
		Vector2(s.x - 1, r), Vector2(s.x - r * 0.69, s.y - 2), Vector2(r * 0.69, s.y - 2)])
	draw_colored_polygon(path, Color("4a3253") if is_hovered() and not button_pressed else Color("201b34"))
	path.append(path[0])
	draw_polyline(path, edge, 2.5 if has_focus() else 1.3, true)
	for x in [r * 0.72, s.x - r * 0.72]:
		Style.star(self, Vector2(x, r), 5, edge)

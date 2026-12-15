extends Control

const Style = preload("res://Menus/Skin.gd")

func _ready() -> void:
	%Heading.add_theme_font_override("font", Style.DISPLAY)
	%Heading.draw.connect(_flourish)
	# Al cambiar de tamaño los márgenes pueden calcularse después que el área desplazable.
	%Gutters.minimum_size_changed.connect(%HomeScroll.queue_sort, CONNECT_DEFERRED)
	resized.connect(_layout)
	visibility_changed.connect(_reset_scroll)
	_layout()

func set_modes(online: bool, local: bool, survival := true) -> void:
	%HomePvp.visible = online
	%HomeAi.visible = local
	%HomeSurvival.visible = survival
	_layout()

func _reset_scroll() -> void:
	if visible:
		%HomeScroll.scroll_vertical = 0

func _layout() -> void:
	if not is_node_ready():
		return
	var small := size.y <= 480 or size.x < 800
	var gap := roundi(clampf(minf(size.x * 0.016, size.y * 0.033), 8, 24))
	# Flex: el título y el tutorial conservan su alto. El resto se reparte entre las filas.
	var max_width := maxf(1390, size.x * 0.72)
	var width := minf(size.x * (0.93 if small else 0.84), max_width)
	var padding := maxi(gap, roundi((size.x - width) / 2))
	for side in ["left", "right"]:
		%Gutters.add_theme_constant_override("margin_" + side, padding)
	for side in ["top", "bottom"]:
		%Gutters.add_theme_constant_override("margin_" + side, gap)
	%Column.add_theme_constant_override("separation", gap)
	var count := 1 + int(%HomePvp.visible) + int(%HomeAi.visible) + int(%HomeSurvival.visible)
	var columns := 3 if count == 3 and size.x >= 640 else mini(count, 2)
	%OptionAHomeCards.columns = 1 if size.x < 555 else columns
	%OptionAHomeCards.add_theme_constant_override("h_separation", gap)
	%OptionAHomeCards.add_theme_constant_override("v_separation", gap)
	var font_size := roundi(clampf(minf(size.y * 0.095, size.x * 0.05), 27, 68))
	%Heading.add_theme_font_size_override("font_size", font_size)
	%Heading.queue_redraw()
	%TutorialMode.call("fit", small)
	for card: Button in %OptionAHomeCards.get_children():
		card.custom_minimum_size.y = 96

func _flourish() -> void:
	var heading: Label = %Heading
	var center := heading.size / 2
	var width := Style.DISPLAY.get_string_size(heading.text, HORIZONTAL_ALIGNMENT_LEFT, -1,
		heading.get_theme_font_size("font_size")).x
	var span := minf(100, center.x - width * 0.5 - 36)
	if span < 22:
		return
	for side: int in [-1, 1]:
		var origin := center + Vector2(side * (width * 0.5 + 24), 1)
		Style.star(heading, origin, 5, Style.GOLD)
		var gold := Color(Style.GOLD, 0.85)
		var clear := Color(Style.GOLD, 0.0)
		var start := origin.x + 12 if side > 0 else origin.x - span
		Style.fade(heading, Rect2(start, origin.y, span - 12, 1.5),
			gold if side > 0 else clear, clear if side > 0 else gold)

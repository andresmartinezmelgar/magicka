extends "res://Menus/Combat/BattleEffects.gd"
## La clasificación y los avisos conservan su propio texto, orden, foco y duración.
var _card: PanelContainer
var _title: Control
var _reward: Button
var _score: PanelContainer
var _heading := ""
var _loot := ""
var _ink := Art.GOLD
var _countdown := 0.0
var _maximum := 0.0
var _returning := false
var _touch: Control
var _summary: Control
var _previous_modulate := Color.WHITE
var _was_processing := false

func setup() -> void:
	_card = host.find_child("MatchBannerBackground", true, false)
	_title = _card.get_node("MatchBanner")
	_reward = host.get_node("MatchRewardBackground")
	_score = host.get_node("ScoreCenter/ScorePanel")
	Art.plate(_score, Art.AMETHYST, 0.98)
	_score.get_parent().draw.connect(_shade)
	_score.visibility_changed.connect(_table_visibility)
	# El cliente crea el HUD antes de crear los mandos de esta partida.
	_setup_table.call_deferred()
	for id in ["InspectEquipmentButton", "PersonalDamageButton"]:
		var button := _score.find_child(id, true, false) as Button
		Art.button(button, Art.GOLD if id == "InspectEquipmentButton" else Art.CYAN)
	var table := _score.find_child("ScoreTable", true, false)
	for item in table.get_children():
		Art.cell(item)
	table.child_entered_tree.connect(_row)
	Art.box(_card, "panel", Color("100c24f8"), Art.GOLD, 12)
	_card.draw.connect(_banner_art)
	Art.button(_reward, Art.GOLD)
	_reward.draw.connect(_reward_art)
	_reward.visibility_changed.connect(_reward.queue_redraw)

func _setup_table() -> void:
	if not is_inside_tree() or not host.get(&"MobileLayout"):
		return
	var main := get_tree().current_scene
	if not main or main.get(&"_hud") != host:
		return
	var row := _score.find_child("InspectEquipmentButton", true, false).get_parent()
	var close := Button.new()
	close.name = "CloseMatchScore"
	close.text = "Cerrar"
	close.custom_minimum_size = Vector2(108, 60)
	close.add_theme_font_size_override("font_size", 18)
	close.pressed.connect(_close.bind(main))
	row.add_child(close)
	Art.button(close, Art.GOLD)
	_table_visibility()

func _close(main: Node) -> void:
	if host.get(&"ScoreOpen"):
		main.call("NavigateBack")

func _shade() -> void:
	if _score.visible:
		var center := _score.get_parent() as Control
		center.draw_rect(Rect2(Vector2.ZERO, center.size), Color("08071b8c"))

func _table_visibility() -> void:
	_score.get_parent().queue_redraw()
	if not is_inside_tree():
		return
	# Ocultar también la entrada táctil evita que un toque destinado a una
	# fila llegue a «Sobre mí» o «En área» por debajo de la clasificación.
	var main := get_tree().current_scene
	if _score.visible and main and main.get(&"_hud") == host:
		var defense: Control = main.get(&"_defensePanel")
		var panel := defense.get_node("DefenseSummary") as Control if is_instance_valid(defense) else null
		if panel and panel.visible:
			_summary = panel
			panel.hide()
		if is_instance_valid(_touch):
			return
		_touch = main.get(&"_touch")
		if _touch:
			_previous_modulate = _touch.modulate
			_was_processing = _touch.is_processing_input()
			_touch.call("Reset")
			_touch.set_process_input(false)
			_touch.modulate = Color.TRANSPARENT
	elif not _score.visible:
		_restore()

func _exit_tree() -> void:
	_restore()

func _restore() -> void:
	if is_instance_valid(_summary) and _summary.is_inside_tree():
		_summary.show()
	_summary = null
	if is_instance_valid(_touch):
		_touch.modulate = _previous_modulate
		_touch.set_process_input(_was_processing)
	_touch = null

func _row(node: Node) -> void:
	if node is Control:
		Art.cell.call_deferred(node)

func update_effects() -> bool:
	if _reward.is_visible_in_tree():
		var content := Art.text(_reward.get_node("MatchRewardNotice"))
		if content != _loot:
			_loot = content
			burst(_reward, Art.AMETHYST if _loot.contains("Mítico") else Art.GOLD, Vector2(0.9,0.2), 34)
			_reward.queue_redraw()
	else:
		_loot = ""
	if _score.visible:
		_bursts.clear()
		return false
	if not _card.is_visible_in_tree():
		_heading = ""
		_maximum = 0
		return false
	var message := Art.text(_title)
	var title := message.get_slice("\n", 0)
	if title != _heading:
		_heading = title
		_returning = title == "HAS CAÍDO"
		_maximum = 0
		_ink = Art.RED if title.contains("PERDIDO") or title.contains("AGOTADAS") else (Art.CYAN if _returning else Art.GOLD)
		Art.box(_card, "panel", Color("100c24f8"), _ink, 12)
		for edge in [0.09, 0.91]:
			burst(_card, _ink, Vector2(edge, 0.48), 48)
	if _returning:
		var remaining := message.get_slice("Reapareces en ", 1).replace(",", ".").to_float()
		if not is_equal_approx(remaining, _countdown) or _maximum == 0:
			_countdown = remaining
			_maximum = maxf(_maximum, remaining)
			_card.queue_redraw()
	return false

func _banner_art() -> void:
	var s := _card.size
	if s.x < 100:
		return
	Art.trim(_card, _ink)
	var radius := minf(s.x * 0.062, s.y * 0.34)
	for factor in [0.095, 0.905]:
		var at := Vector2(s.x * factor, s.y * 0.5)
		Art.Decor.stamp(_card, Art.Decor.ICE if _returning else Art.Decor.SOLAR, at, radius, 0.22)
		if _returning and _maximum > 0:
			_card.draw_arc(at, radius, -PI/2, -PI/2 + TAU * _countdown/_maximum, 48, _ink, 4, true)
			Art.gem(_card, at, radius * 0.34, _ink)
		else:
			Art.sigil(_card, at, radius, Color(_ink, 0.29), 0)
	Art.rail(_card, Vector2(s.x / 2, s.y-3), s.x * 0.35, _ink)

func _reward_art() -> void:
	var color := Art.AMETHYST if _loot.contains("Mítico") else Art.GOLD
	var h := _reward.size.y
	Art.Style.fade(_reward, Rect2(4, 3, _reward.size.x-8, h-6), Color(color, 0.19), Color(color, 0))
	Art.gem(_reward, Vector2(5, h*0.5), 7, color)

extends Node
## Las pantallas modales no llevan la barra de navegación. Solo se observan
## los hijos directos de la capa de interfaz, nunca los nodos del mundo.
const Interior = preload("res://Menus/MenuInterior.gd")
const BattleHud = preload("res://Menus/Combat/BattleHud.gd")
const Sticks = preload("res://Menus/Combat/SpellControls.gd")
const Survival = preload("res://Menus/Combat/Survival.gd")
const Art = preload("res://Menus/Combat/RuneArt.gd")
const Quality = preload("res://Menus/Combat/ParticleQuality.gd")
const SECTIONS = {
	"PvPWaitingRoom": "Sala de espera", "GameLoadingScreen": "Carga",
	"PauseMenu": "Pausa", "InGameHelp": "Ayuda", "ReleaseUpdateOverlay": "Actualización",
	"PlayerEquipmentPanel": "Inventario", "PersonalDamagePanel": "Estadísticas",
	"MatchLootPanel": "Botín de la partida"
}
# Godot puede renombrar un segundo panel si el anterior espera a queue_free().
const ROLES = {
	"Hud": "Hud", "MobileControls": "MobileControls", "DefensePanel": "DefensePanel",
	"MobileSettingsPanel": "MobileSettings", "LoadingScreen": "GameLoadingScreen",
	"RoomWaitingPanel": "PvPWaitingRoom", "HelpPanel": "InGameHelp",
	"PlayerEquipmentPanel": "PlayerEquipmentPanel", "PersonalDamagePanel": "PersonalDamagePanel",
	"MatchLootPanel": "MatchLootPanel", "AccountProfilePanel": "AccountProfilePanel"
}

func _ready() -> void:
	get_parent().child_entered_tree.connect(_main_child)

func _notification(what: int) -> void:
	if what in [NOTIFICATION_APPLICATION_RESUMED, NOTIFICATION_APPLICATION_FOCUS_IN] and is_node_ready():
		_restore.call_deferred()

func _restore() -> void:
	for screen in get_tree().get_nodes_in_group(&"arcana_overlay_screens"):
		if is_instance_valid(screen) and screen is Control and get_parent().is_ancestor_of(screen):
			_decorate(screen)

func _main_child(node: Node) -> void:
	if node is CanvasLayer:
		node.child_entered_tree.connect(_layer_child)
	elif node.get_script() and node.get_script().resource_path.ends_with("/ReleaseUpdateNotice.cs"):
		node.child_entered_tree.connect(_notice_layer)

func _notice_layer(node: Node) -> void:
	if node is CanvasLayer:
		node.child_entered_tree.connect(_screen_added)

func _layer_child(node: Node) -> void:
	if node is Control:
		node.child_entered_tree.connect(_screen_added)

func _screen_added(node: Node) -> void:
	if node is AcceptDialog and node.name == &"CollectedRelics":
		Survival.relics.call_deferred(node)
	if node is Control:
		node.add_to_group(&"arcana_overlay_screens")
		# Algunos constructores asignan el nombre del panel después de AddChild.
		_decorate.call_deferred(node)

func _decorate(screen: Control) -> void:
	if not is_instance_valid(screen) or not screen.is_inside_tree() or screen.is_queued_for_deletion():
		return
	var key := String(screen.name)
	if screen.get_script():
		var role := String(screen.get_script().resource_path).get_file().get_basename()
		key = ROLES.get(role, key)
	if key == "PersonalDamagePanel":
		var table := screen.find_child("PersonalDamageTable", true, false)
		if table:
			for item in table.get_children():
				Art.cell(item)
	if key in ["PauseMenu", "AccountProfilePanel"]:
		Quality.mount(screen)
	if key in ["Hud", "MobileControls", "DefensePanel"] or screen.has_node("PlayerStatusPanel"):
		_combat(screen)
		return
	if key == "MobileSettings":
		for child in screen.get_children():
			if child is Control:
				_combat(child)
		# Desde Pausa solo hay que decorar el formulario. La vista de edición
		# de controles y el HUD de muestra son hermanos independientes.
		var form := screen.find_child("TouchSettingsScroll", true, false)
		while form and form.get_parent() != screen:
			if form.name == &"ResponsiveMenuShell":
				return
			form = form.get_parent()
		if form is Control and not form.has_node("MenuInterior"):
			form.clip_contents = true
			Interior.new().attach(form, "Controles táctiles", form)
		return
	if not SECTIONS.has(key) or screen.has_node("MenuInterior"):
		return
	if key == "InGameHelp" and not screen.is_visible_in_tree():
		if not screen.visibility_changed.is_connected(_decorate.bind(screen)):
			screen.visibility_changed.connect(_decorate.bind(screen), CONNECT_ONE_SHOT | CONNECT_DEFERRED)
		return
	var back: ColorRect
	if key in ["GameLoadingScreen", "PvPWaitingRoom", "InGameHelp"]:
		for child in screen.get_children():
			if child is ColorRect:
				back = child
				back.clip_contents = true
				break
	Interior.new().attach(screen, SECTIONS[key], back)

func _combat(c: Control) -> void:
	if c.has_node("BattleStyle") or not c.get_script():
		return
	var effect: Node2D
	match c.get_script().resource_path:
		"res://Scripts/Hud.cs": effect = BattleHud.new()
		"res://Scripts/MobileControls.cs": effect = Sticks.new()
		"res://Scripts/SurvivalEquipmentHud.cs", "res://Scripts/DefensePanel.cs": effect = Survival.new()
		_: return
	effect.name = "BattleStyle"
	c.add_child(effect)

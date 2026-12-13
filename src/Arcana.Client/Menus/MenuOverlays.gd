extends Node
## Las pantallas modales no llevan la barra de navegación. Solo se observan
## los hijos directos de la capa de interfaz, nunca los nodos del mundo.
const Interior = preload("res://Menus/MenuInterior.gd")
const SECTIONS = {
	"PvPWaitingRoom": "Sala de espera", "GameLoadingScreen": "Carga",
	"PauseMenu": "Pausa", "InGameHelp": "Ayuda", "ReleaseUpdateOverlay": "Actualización",
	"PlayerEquipmentPanel": "Inventario", "PersonalDamagePanel": "Estadísticas"
}

func _ready() -> void:
	get_parent().child_entered_tree.connect(_main_child)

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
	if node is Control:
		# Algunos constructores asignan el nombre del panel después de AddChild.
		_decorate.call_deferred(node)

func _decorate(screen: Control) -> void:
	if not is_instance_valid(screen) or not screen.is_inside_tree() or screen.is_queued_for_deletion():
		return
	var key := String(screen.name)
	if key == "MobileSettings":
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

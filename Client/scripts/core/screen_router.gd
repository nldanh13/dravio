extends Node
## Autoload `Router`: ngăn xếp màn con, tối đa hai lớp (NAV_SHALLOW_V1).
## Màn thứ ba thay màn trên cùng; mở lại màn đang có thì quay về nó. Nút Back của Android đóng hộp thoại trước, rồi từng lớp.

signal opened(screen: Control)
signal emptied
## Chồng màn vừa thêm hoặc bớt.
signal changed
## Back khi đã ở đảo.
signal exit_requested

const MAX_DEPTH: int = 2

var _factories: Dictionary[String, Callable] = {}
var _ids: PackedStringArray = []
var _screens: Array[Control] = []
var _host: Control


func _ready() -> void:
	get_tree().quit_on_go_back = false


func setup(host: Control) -> void:
	clear()
	_host = host


## [param factory] trả về một Control mới mỗi lần mở.
func register(id: String, factory: Callable) -> void:
	_factories[id] = factory


func depth() -> int:
	return _ids.size()


func is_open(id: String) -> bool:
	return _ids.has(id)


func current() -> String:
	return _ids[-1] if not _ids.is_empty() else ""


func top() -> Control:
	return _screens[-1] if not _screens.is_empty() else null


## [param args] đến tay màn qua [member GameWindow.args] trước khi màn dựng lần đầu.
func open(id: String, args: Dictionary = {}) -> void:
	if not _factories.has(id) or _host == null:
		push_error("Unknown screen: " + id)
		return
	var existing: int = _ids.find(id)
	while (existing >= 0 and _ids.size() > existing) or _ids.size() >= MAX_DEPTH:
		_pop()
	if not _screens.is_empty():
		_screens[-1].hide()
	var screen: Control = _factories[id].call()
	if screen is GameWindow:
		(screen as GameWindow).args = args
	elif screen is SmallWindow:
		(screen as SmallWindow).args = args
	_ids.append(id)
	_screens.append(screen)
	_host.add_child(screen)
	AudioManager.play(AudioManager.Cue.PANEL_OPEN)
	opened.emit(screen)
	changed.emit()


func back() -> void:
	if _ids.is_empty():
		exit_requested.emit()
		return
	# Màn có thể tự dùng nút lùi, ví dụ trận đang phát thì lùi là Bỏ qua, có hộp thoại thì đóng hộp thoại.
	if _screens[-1].has_method(&"on_back") and _screens[-1].call(&"on_back") == true:
		return
	_pop()
	AudioManager.play(AudioManager.Cue.PANEL_CLOSE)
	if _screens.is_empty():
		emptied.emit()
	else:
		_screens[-1].show()
	changed.emit()


func clear() -> void:
	if _ids.is_empty():
		return
	while not _ids.is_empty():
		_pop()
	emptied.emit()
	changed.emit()


func _pop() -> void:
	_ids.remove_at(_ids.size() - 1)
	var screen: Control = _screens.pop_back()
	screen.queue_free()


func _notification(what: int) -> void:
	if what == NOTIFICATION_WM_GO_BACK_REQUEST:
		back()


func _unhandled_key_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		back()
		get_viewport().set_input_as_handled()

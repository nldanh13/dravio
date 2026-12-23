class_name GameWindow
extends Control
## Cửa sổ nổi cho màn con: nền tối, khung gỗ, tiêu đề và một nút đóng.
## Lớp con ghi đè [method _render]; hàm này chỉ chạy lại khi đảo đổi, khi đổi ngôn ngữ hoặc khi hiện lại.

var title_key: String = ""
var body: VBoxContainer
var _title: Label
var _close: Button
var _revision: int = -1


func _init(p_title_key: String) -> void:
	title_key = p_title_key


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	scrim.gui_input.connect(_on_scrim_input)
	add_child(scrim)
	var content: VBoxContainer = UiKit.column(14)
	var window: PanelContainer = UiKit.panel("WindowPanel", content)
	window.anchor_left = 0.06
	window.anchor_right = 0.94
	window.anchor_top = 0.05
	window.anchor_bottom = 0.95
	add_child(window)
	var header: HBoxContainer = UiKit.row()
	_title = UiKit.label("", "TitleLabel")
	_title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(_title)
	_close = UiKit.symbol_button("×", "ui.btn.close", Router.back)
	header.add_child(_close)
	content.add_child(header)
	body = UiKit.column()
	body.size_flags_vertical = Control.SIZE_EXPAND_FILL
	content.add_child(body)
	Session.state_changed.connect(_on_state)
	I18n.language_changed.connect(_on_language)
	render()


func render() -> void:
	if Session.state == null:
		return
	_revision = Session.state.revision
	_title.text = _title_text()
	_close.text = "×" if Router.depth() <= 1 else "‹"
	_close.accessibility_name = I18n.t("ui.btn.close" if Router.depth() <= 1 else "ui.btn.back")
	_render(Session.state)


func _title_text() -> String:
	return I18n.t(title_key)


func _render(_state: IslandState) -> void:
	pass


func _on_state(state: IslandState) -> void:
	if state.revision != _revision:
		render()


func _on_language(_locale: String) -> void:
	render()


func _on_scrim_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.is_released():
		Router.back()

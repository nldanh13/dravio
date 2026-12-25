class_name SmallWindow
extends Control
## Hộp nhỏ giữa màn cho vài dòng thông tin, đảo vẫn thấy quanh nó. Chạm nền hoặc × để đóng.
## Lớp con ghi đè [method _draw_body]; hàm này chạy lại khi đảo, ngôn ngữ hoặc cỡ chữ đổi.

const WIDTH: float = 640.0

## Tham số từ [method Router.open], có sẵn trước lần dựng đầu.
var args: Dictionary = {}
var _title_key: String
var _column: VBoxContainer
var _fit: FitScroll


func _init(title_key: String) -> void:
	_title_key = title_key


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	scrim.gui_input.connect(func(event: InputEvent) -> void:
		if event is InputEventMouseButton and event.is_released():
			Router.back())
	add_child(scrim)
	_column = UiKit.column(14)
	_column.custom_minimum_size.x = WIDTH
	_fit = FitScroll.new(_column, FitScroll.DIALOG)
	var panel: PanelContainer = UiKit.panel("WindowPanel", _fit)
	panel.set_anchors_preset(Control.PRESET_CENTER)
	panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(panel)
	# Chữ xuống dòng chỉ biết chiều cao thật sau một lượt xếp, nên hộp co lại theo mỗi lần đổi.
	_column.minimum_size_changed.connect(panel.reset_size, CONNECT_DEFERRED)
	Session.state_changed.connect(func(_state: IslandState) -> void: UiKit.when_released(self, render))
	I18n.language_changed.connect(func(_locale: String) -> void: render())
	Settings.text_scaled.connect(render)
	render()
	Juice.pop_in(panel)


func render() -> void:
	if Session.state == null:
		return
	UiKit.clear(_column)
	var head: HBoxContainer = UiKit.row()
	var title: Label = UiKit.trimmed(UiKit.label(I18n.t(_title_key), "TitleLabel"), 200)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(title)
	head.add_child(UiKit.glyph_button("close", "ui.btn.close", Router.back))
	_column.add_child(head)
	_draw_body(_column, Session.state)
	_fit.refresh()


func _draw_body(_body: VBoxContainer, _state: IslandState) -> void:
	pass

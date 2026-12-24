class_name WelcomeBack
extends Control
## Hộp "Khi bạn vắng mặt" (S13): tối đa ba dòng và một nút thu hoạch tất cả.

var _report: AbsenceReport


func _init(report: AbsenceReport) -> void:
	_report = report


func _ready() -> void:
	UiKit.fill(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	scrim.gui_input.connect(func(event: InputEvent) -> void:
		if event is InputEventMouseButton and event.is_released():
			Router.back())
	add_child(scrim)
	var column: VBoxContainer = UiKit.column(14)
	column.custom_minimum_size.x = 620
	column.add_child(UiKit.label(I18n.t("ui.wb.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if _report.full > 0:
		column.add_child(_line(UiKit.image(Art.resource_icon(_report.waiting.keys()[0] as String), 52), I18n.t("ui.wb.full", {"n": str(_report.full)}), UiKit.amounts(_report.waiting)))
	var done: int = _report.finished.size()
	if done > 0:
		var text: String = I18n.t("ui.wb.job_done", {"job": _report.finished[0]}) if done == 1 else I18n.t("ui.wb.jobs_done", {"n": str(done)})
		column.add_child(_line(UiKit.image(Art.hud("build"), 52), text, _names(_report.finished) if done > 1 else null))
	if not _report.hungry.is_empty():
		column.add_child(_line(UiKit.image(Art.hud("dragons"), 52), I18n.t("ui.wb.hungry", {"n": str(_report.hungry.size())}), _names(_report.hungry)))
	var actions: HBoxContainer = UiKit.row(20)
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	if _report.full > 0:
		actions.add_child(UiKit.button(I18n.t("ui.wb.home"), Router.back))
		actions.add_child(UiKit.button(I18n.t("ui.todo.harvest_all"), _harvest, "PrimaryButton"))
	else:
		actions.add_child(UiKit.button(I18n.t("ui.wb.home"), Router.back, "PrimaryButton"))
	column.add_child(actions)
	var panel: PanelContainer = UiKit.panel("WindowPanel", column)
	panel.set_anchors_preset(Control.PRESET_CENTER)
	panel.grow_horizontal = Control.GROW_DIRECTION_BOTH
	panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(panel)
	Juice.pop_in(panel)


func _harvest() -> void:
	if Session.send(TodoRules.HARVEST_ALL):
		Router.back()


static func _line(icon: Control, text: String, detail: Control) -> PanelContainer:
	var line: HBoxContainer = UiKit.row(16)
	line.add_child(icon)
	var info: VBoxContainer = UiKit.column(2)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(text, "HeadingLabel")))
	if detail != null:
		info.add_child(detail)
	line.add_child(info)
	return UiKit.panel("CardPanel", line)


## Ba tên đầu; tổng số đã nằm ở dòng trên.
static func _names(list: PackedStringArray) -> Label:
	return UiKit.paragraph(", ".join(list.slice(0, 3)) + ("…" if list.size() > 3 else ""), "SoftLabel", 200)

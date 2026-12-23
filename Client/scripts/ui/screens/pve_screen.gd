class_name PveScreen
extends GameWindow
## Danh sách màn PvE để xem. Bản Godot chưa có chuẩn bị đội và phát lại trận.


func _init() -> void:
	super("ui.pve.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	body.add_child(UiKit.label(I18n.t("ui.godot.pve_later"), "SoftLabel"))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	for stage: Catalog.Stage in Catalog.p1().stages:
		var content: HBoxContainer = UiKit.row()
		var name: Label = UiKit.label(I18n.name_of(stage.name), "HeadingLabel")
		name.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		content.add_child(name)
		content.add_child(UiKit.label(_status(stage, state), "SoftLabel"))
		var card: PanelContainer = UiKit.panel("CardPanel", content)
		card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		grid.add_child(card)
	body.add_child(UiKit.scroll(grid))


static func _status(stage: Catalog.Stage, state: IslandState) -> String:
	if state.pve.first_wins.has(stage.id):
		return I18n.t("ui.godot.stage_won")
	if state.account.hq_level < stage.unlock_hq:
		return I18n.t("ui.pve.locked_hq", {"n": str(stage.unlock_hq)})
	if not stage.previous.is_empty() and not state.pve.first_wins.has(stage.previous):
		return I18n.t("ui.godot.stage_locked")
	return I18n.t("ui.godot.stage_open")

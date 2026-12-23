class_name BattleResult
extends Control
## Kết quả trận (S43): phần thưởng và bảng đóng góp ở giữa, việc tiếp theo ghim ở đáy.

signal replay_requested

var _battle: BattleState
## Trận mở từ lịch sử chỉ để xem, không có bước tiếp theo.
var _archived: bool


func _init(battle: BattleState, archived: bool) -> void:
	_battle = battle
	_archived = archived


func _ready() -> void:
	UiKit.fill(self)
	rebuild()


func rebuild() -> void:
	UiKit.clear(self)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	add_child(scrim)
	var content: VBoxContainer = UiKit.column(12)
	var window: PanelContainer = UiKit.panel("WindowPanel", content)
	window.set_anchors_preset(Control.PRESET_CENTER)
	window.grow_horizontal = Control.GROW_DIRECTION_BOTH
	window.grow_vertical = Control.GROW_DIRECTION_BOTH
	window.custom_minimum_size = Vector2(860, 0)
	add_child(window)
	var header: HBoxContainer = UiKit.row(20)
	var title: Label = UiKit.label(I18n.t("ui.result.win" if _battle.win else "ui.result.lose"), "TitleLabel")
	title.add_theme_font_size_override("font_size", 44)
	title.add_theme_color_override("font_color", Palette.SUCCESS_TEXT if _battle.win else Palette.DANGER_TEXT)
	header.add_child(title)
	header.add_child(UiKit.label(I18n.t("ui.result.time", {"t": BattleScreen.clock(_battle.seconds)}), "SoftLabel"))
	header.add_child(UiKit.spacer())
	header.add_child(UiKit.button(I18n.t("ui.replay.again"), replay_requested.emit))
	content.add_child(header)
	_summary(content)
	content.add_child(UiKit.panel("CardPanel", _table()))
	content.add_child(_actions())


func _summary(content: VBoxContainer) -> void:
	if not _battle.win:
		content.add_child(UiKit.label(I18n.t("ui.pve.no_loss"), "SoftLabel"))
		if not _archived:
			content.add_child(UiKit.paragraph(PveRules.loss_tip(_battle, Session.state), "NumberLabel", 780))
		return
	if not _battle.rewards.is_empty():
		content.add_child(UiKit.reward_flow(_battle.rewards))
	if _archived or _battle.first_win:
		return
	var left: int = Session.state.pve.repeat_left(Session.server_now())
	content.add_child(UiKit.label(I18n.t("ui.result.no_repeat") if _battle.rewards.is_empty() else I18n.t("ui.result.left", {"n": str(left)}), "SoftLabel"))


func _table() -> Control:
	var grid: GridContainer = GridContainer.new()
	grid.columns = 5
	grid.add_theme_constant_override("v_separation", 6)
	grid.add_theme_constant_override("h_separation", 26)
	var head: Label = UiKit.label(I18n.t("ui.result.report.title"), "SoftLabel")
	head.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	grid.add_child(head)
	for key: String in ["dealt", "taken", "heal"]:
		grid.add_child(_cell(I18n.t("ui.result.report." + key), "SoftLabel"))
	grid.add_child(_cell("XP" if _battle.xp > 0 else "", "SoftLabel"))
	var rows: Dictionary[String, BattleReplay.Contribution] = BattleReplay.contributions(_battle)
	for id: String in _battle.team:
		var portrait: BattleState.Portrait = _battle.portraits.get(id)
		var who: HBoxContainer = UiKit.row(8)
		if portrait != null:
			who.add_child(UiKit.image(Art.species(portrait.species_id), 48))
			who.add_child(UiKit.label(I18n.name_of(portrait.name), "NumberLabel"))
		grid.add_child(who)
		for value: int in [rows[id].dealt, rows[id].taken, rows[id].healed]:
			grid.add_child(_cell(I18n.number(value), "NumberLabel"))
		grid.add_child(_cell(_growth(id), "NumberLabel"))
	return grid


func _growth(id: String) -> String:
	var progress: BattleState.DragonProgress = _battle.progress.get(id)
	if _battle.xp <= 0 or progress == null:
		return ""
	var text: String = "+" + I18n.number(progress.xp)
	if progress.level_after > progress.level_before:
		text += "  " + I18n.t("ui.result.level_up", {"before": str(progress.level_before), "after": str(progress.level_after)})
	return text


static func _cell(text: String, variation: String) -> Label:
	var cell: Label = UiKit.label(text, variation, HORIZONTAL_ALIGNMENT_RIGHT)
	cell.custom_minimum_size.x = 80
	return cell


func _actions() -> Control:
	var line: HBoxContainer = UiKit.row(14)
	line.alignment = BoxContainer.ALIGNMENT_END
	if _archived:
		line.add_child(UiKit.button(I18n.t("ui.btn.close"), Router.back, "PrimaryButton"))
		return line
	var next: PveCatalog.Stage = PveCatalog.p1().stage_after(_battle.stage_id)
	var go_next: bool = _battle.win and _battle.first_win and next != null and PveRules.is_unlocked(next, Session.state)
	# Hết thưởng lặp thì việc chính là về đảo, không mời đánh tiếp.
	var go_home: bool = _battle.win and not go_next and _battle.rewards.is_empty()
	line.add_child(UiKit.button(I18n.t("ui.result.home"), Router.clear, "PrimaryButton" if go_home else ""))
	line.add_child(UiKit.button(I18n.t("ui.result.retry"), PvePrepScreen.open_for.bind(_battle.stage_id), "" if go_home or go_next else "PrimaryButton"))
	if go_next:
		line.add_child(UiKit.button(I18n.t("ui.result.next"), PvePrepScreen.open_for.bind(next.id), "PrimaryButton"))
	if go_home:
		line.move_child(line.get_child(0), 1)
	return line

class_name BattleResult
extends Control
## Kết quả trận (S43): phần thưởng và bảng đóng góp ở giữa, việc tiếp theo ghim ở đáy.

signal replay_requested

const EDGE: float = 12.0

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
	content.add_child(Ribbon.new(I18n.t("ui.result.win" if _battle.win else "ui.result.lose"), Palette.MOSS if _battle.win else Palette.DANGER))
	var time: String = I18n.t("ui.result.time", {"t": BattleScreen.clock(_battle.seconds)})
	content.add_child(UiKit.label(time if _battle.win else time + "  ·  " + PveRules.loss_left(_battle), "SoftLabel" if _battle.win else "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var detail: VBoxContainer = UiKit.column(12)
	_summary(detail)
	detail.add_child(UiKit.panel("CardPanel", _table()))
	var scroll: ScrollContainer = UiKit.scroll(detail)
	content.add_child(scroll)
	content.add_child(_actions())
	detail.minimum_size_changed.connect(_fit.bind(window, scroll, detail))
	_fit(window, scroll, detail)
	Juice.pop_in(window, 0.8)


## Cao bằng nội dung; chỉ cuộn khi chữ to làm bảng cao hơn khung, để các nút luôn ở trong màn.
func _fit(window: Control, scroll: ScrollContainer, detail: Control) -> void:
	var rest: float = window.get_combined_minimum_size().y - scroll.custom_minimum_size.y
	var room: float = get_parent_area_size().y - 2 * EDGE - rest
	scroll.custom_minimum_size.y = maxf(160.0, minf(detail.get_combined_minimum_size().y, room))


func _summary(content: VBoxContainer) -> void:
	if not _battle.win:
		content.add_child(UiKit.label(I18n.t("ui.pve.no_loss"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		if not _archived:
			var tips: VBoxContainer = UiKit.column(0)
			for tip: String in PveRules.loss_tips(_battle, Session.state, Session.server_now()):
				var line: Label = UiKit.paragraph(tip, "", 780)
				line.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
				tips.add_child(line)
			content.add_child(tips)
		return
	if not _battle.rewards.is_empty():
		var flow: HFlowContainer = UiKit.reward_flow(_battle.rewards)
		flow.alignment = FlowContainer.ALIGNMENT_CENTER
		content.add_child(flow)
	if _archived or _battle.first_win:
		return
	var left: int = Session.state.pve.repeat_left(Session.server_now())
	content.add_child(UiKit.label(I18n.t("ui.result.no_repeat") if _battle.rewards.is_empty() else I18n.t("ui.result.left", {"n": str(left)}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))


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
	line.add_child(UiKit.button(I18n.t("ui.replay.again"), replay_requested.emit))
	line.add_child(UiKit.spacer())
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
		line.move_child(line.get_child(-1), -2)
	return line

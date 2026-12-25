class_name BattleResult
extends Control
## Kết quả trận (S43): phần thưởng và bảng đóng góp ở giữa, việc tiếp theo ghim ở đáy.

signal replay_requested

const EDGE: float = 12.0
## Bề rộng thanh đóng góp dài nhất.
const METER: float = 96.0
## Nhịp hiện từng món thưởng và thời gian chạy thanh XP (S43 §3).
const REWARD_STEP: float = 0.08
const XP_TIME: float = 0.6

var _battle: BattleState
## Trận mở từ lịch sử chỉ để xem, không có bước tiếp theo.
var _archived: bool
## Các chuyển động đang chạy.
var _running: Array[Tween] = []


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
	_reacted(detail)
	_summary(detail)
	if not _archived and MasteryRules.is_open(Session.state):
		_learned(detail)
	if not _archived:
		_opened(detail)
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
		for i: int in flow.get_child_count():
			_appear(flow.get_child(i) as Control, i)
		_egg_lines(content)
	if _archived or _battle.first_win:
		return
	var now: int = Session.server_now()
	var left: int = Session.state.pve.repeat_left(now)
	var turns: String = I18n.t("ui.result.no_repeat") if _battle.rewards.is_empty() else I18n.t("ui.result.left", {"n": str(left)})
	if left == 0:
		turns += " · " + I18n.t("ui.result.renews", {"t": I18n.duration(PveProgress.renews_in(now))})
	content.add_child(UiKit.label(turns, "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))


## Những con đã ra đòn vừa quen tay hơn với nguyên tố của mình; con đã tới trần thì không nhận thêm.
func _learned(content: VBoxContainer) -> void:
	for id: String in _battle.team:
		var dragon: DragonState = Session.state.dragon(id)
		if dragon != null and Session.state.mastery.has(id) and MasteryRules.level(dragon, Session.state) < MasteryRules.cap(dragon):
			content.add_child(UiKit.label(I18n.t("ui.mastery.learned", {"n": str(MasteryRules.gain(_battle.win))}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
			return


## Lên cấp mà mở thêm ô kỹ năng thì nói ngay, vì ô trống không tự lộ ra ngoài hồ sơ rồng.
func _opened(content: VBoxContainer) -> void:
	for id: String in _battle.team:
		var progress: BattleState.DragonProgress = _battle.progress.get(id)
		var dragon: DragonState = Session.state.dragon(id)
		if progress == null or dragon == null:
			continue
		var slots: int = SkillRules.slots_at(progress.level_after)
		if slots > SkillRules.slots_at(progress.level_before):
			content.add_child(UiKit.centred(I18n.t("ui.result.slot_open", {"name": dragon.display_name(I18n.locale), "n": str(slots)}), "NumberLabel"))


## Các phản ứng nguyên tố đội mình đã tạo, ngay dưới Thắng/Thua để thấy cách xếp đội đã có tác dụng; không có thì không hiện gì.
func _reacted(content: VBoxContainer) -> void:
	var played: Dictionary[String, int] = StatusRules.played(_battle)
	if played.is_empty():
		return
	var flow: HFlowContainer = HFlowContainer.new()
	flow.alignment = FlowContainer.ALIGNMENT_CENTER
	flow.add_theme_constant_override("h_separation", 28)
	for id: String in played:
		var row: Dictionary = StatusRules.reaction(id)
		var group: HBoxContainer = UiKit.row(6)
		for element: String in [StatusRules.source(str(row["status"])), str(row["element"])] as Array[String]:
			group.add_child(UiKit.image(Art.element(element), 36))
		group.add_child(UiKit.label("%s ×%d" % [StatusRules.title(id), played[id]], "NumberLabel"))
		for dragon: String in StatusRules.triggers(_battle, id):
			if _battle.portraits.has(dragon):
				group.add_child(UiKit.image(Art.species(_battle.portraits[dragon].species_id), 40))
		flow.add_child(group)
	var card: PanelContainer = UiKit.panel("CardPanel", flow)
	card.accessibility_name = I18n.t("ui.status.played", {"list": " · ".join(played.keys().map(StatusRules.title))})
	content.add_child(card)
	if _archived:
		return
	AudioManager.play(AudioManager.Cue.REACTION)
	Juice.flash(card)


## Trứng là món lớn nên nói rõ nó nằm ở đâu: kho trứng, hay hộp thư khi kho đã đầy.
func _egg_lines(content: VBoxContainer) -> void:
	for reward: Reward in _battle.rewards:
		if reward.kind != Reward.Kind.EGG:
			continue
		var key: String = "ui.result.egg_mail" if not _archived and MailRules.egg_waits(Session.state, reward.id) else "ui.result.egg"
		content.add_child(UiKit.centred(I18n.t(key, {"species": I18n.name_of(Catalog.p1().species(reward.id).name)}), "NumberLabel"))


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
	# Một thang đo cho mọi thanh, để so được cả giữa các cột.
	var most: int = 1
	for row: BattleReplay.Contribution in rows.values():
		most = maxi(most, maxi(row.dealt, maxi(row.taken, row.healed)))
	for id: String in _battle.team:
		var portrait: BattleState.Portrait = _battle.portraits.get(id)
		var who: HBoxContainer = UiKit.row(8)
		if portrait != null:
			who.add_child(UiKit.image(Art.species(portrait.species_id), 48))
			who.add_child(UiKit.label(I18n.name_of(portrait.name), "NumberLabel"))
		grid.add_child(who)
		for value: int in [rows[id].dealt, rows[id].taken, rows[id].healed]:
			grid.add_child(_measured(value, most))
		grid.add_child(_growth_cell(id))
	return grid


func _growth(id: String) -> String:
	var progress: BattleState.DragonProgress = _battle.progress.get(id)
	if _battle.xp <= 0 or progress == null:
		return ""
	var text: String = "+" + I18n.number(progress.xp)
	if progress.level_after > progress.level_before:
		text += "  " + I18n.t("ui.result.level_up", {"before": str(progress.level_before), "after": str(progress.level_after)})
	return text


## Số kèm thanh ngang bên dưới; số vẫn đọc được khi không nhìn rõ thanh.
static func _measured(value: int, most: int) -> Control:
	var cell: VBoxContainer = UiKit.column(2)
	cell.alignment = BoxContainer.ALIGNMENT_CENTER
	cell.add_child(_cell(I18n.number(value), "NumberLabel"))
	var track: ColorRect = ColorRect.new()
	track.color = Color(Palette.PLANK, 0.25)
	track.custom_minimum_size = Vector2(METER, 6)
	track.size_flags_horizontal = Control.SIZE_SHRINK_END
	track.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var fill: ColorRect = ColorRect.new()
	fill.color = Palette.MOSS
	fill.size = Vector2(METER * value / most, 6)
	fill.position.x = METER - fill.size.x
	fill.mouse_filter = Control.MOUSE_FILTER_IGNORE
	track.add_child(fill)
	cell.add_child(track)
	return cell


## XP nhận được và thanh chạy tới mức hiện tại. Trận cũ chỉ còn con số, vì rồng đã lớn thêm từ đó.
func _growth_cell(id: String) -> Control:
	var text: String = _growth(id)
	var dragon: DragonState = Session.state.dragon(id)
	if text.is_empty() or _archived or dragon == null:
		return _cell(text, "NumberLabel")
	var full: float = float(dragon.xp) / dragon.next_xp if dragon.next_xp > 0 else 1.0
	var bar: ProgressBar = UiKit.bar(full, text, Palette.XP)
	bar.custom_minimum_size.x = maxf(190, (bar.get_child(0) as Label).get_combined_minimum_size().x + 28)
	if not Settings.reduced_motion:
		var progress: BattleState.DragonProgress = _battle.progress[id]
		bar.value = 0.0 if progress.level_after > progress.level_before or dragon.next_xp <= 0 else maxf(0.0, float(dragon.xp - progress.xp) / dragon.next_xp)
		bar.ready.connect(func() -> void:
			var tween: Tween = bar.create_tween()
			tween.tween_property(bar, "value", full, XP_TIME).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
			_running.append(tween))
	return bar


func _appear(tile: Control, order: int) -> void:
	if Settings.reduced_motion:
		return
	tile.modulate.a = 0.0
	tile.ready.connect(func() -> void:
		var tween: Tween = tile.create_tween()
		tween.tween_interval(Juice.OPEN + order * REWARD_STEP)
		tween.tween_property(tile, "modulate:a", 1.0, REWARD_STEP)
		_running.append(tween))


## Chạm bất kỳ đâu thì hiện hết ngay; cú chạm vẫn tới nút bên dưới.
func _input(event: InputEvent) -> void:
	var tap: InputEventMouseButton = event as InputEventMouseButton
	if tap == null or not tap.pressed:
		return
	for tween: Tween in _running:
		if tween.is_valid():
			tween.custom_step(10.0)
	_running.clear()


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

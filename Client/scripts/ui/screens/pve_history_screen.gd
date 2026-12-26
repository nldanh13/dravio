class_name PveHistoryScreen
extends GameWindow
## Mười trận gần nhất máy chủ còn giữ. Xem lại dùng đúng nhật ký cũ, không gửi lệnh nào.


func _init() -> void:
	super("ui.pve.history")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if state.pve.history.is_empty():
		body.add_child(UiKit.empty(UiKit.image(Art.hud("pve"), 140), I18n.t("ui.history.empty")))
		return
	var list: VBoxContainer = UiKit.column(10)
	for record: BattleRecord in state.pve.history:
		if record.outcome != null:
			list.add_child(_row(record.outcome))
	body.add_child(UiKit.scroll(list))


func _row(battle: BattleState) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	var outcome: Label = UiKit.label(I18n.t("ui.result.win" if battle.win else "ui.result.lose"), "HeadingLabel")
	outcome.add_theme_color_override("font_color", Contrast.ink(Palette.SUCCESS_TEXT if battle.win else Palette.DANGER_TEXT))
	outcome.custom_minimum_size.x = 100
	line.add_child(outcome)
	var stage: PveCatalog.Stage = PveCatalog.p1().stage(battle.stage_id)
	var title: Label = UiKit.label("%s  ·  %s" % [stage.title() if stage != null else battle.stage_id, BattleScreen.clock(battle.seconds)], "NumberLabel")
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	line.add_child(title)
	for id: String in battle.team:
		var portrait: BattleState.Portrait = battle.portraits.get(id)
		if portrait != null:
			line.add_child(UiKit.sticker(UiKit.image(Art.species(portrait.species_id), 56)))
	if not battle.events.is_empty():
		line.add_child(UiKit.button(I18n.t("ui.replay.again"), BattleScreen.play.bind(battle, true)))
	return UiKit.panel("CardPanel", line)

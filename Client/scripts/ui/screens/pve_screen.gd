class_name PveScreen
extends GameWindow
## Bản đồ ải (S40): bên trái chọn ải, bên phải là thẻ ải với hai nút ghim ở đáy.

var _stage: PveCatalog.Stage


func _init() -> void:
	super("ui.pve.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if _stage == null:
		_stage = PveRules.next_stage(state)
		for stage: PveCatalog.Stage in PveCatalog.p1().stages:
			if stage.number == args.get("stage", 0):
				_stage = stage
	var split: HBoxContainer = UiKit.row(20)
	split.size_flags_vertical = Control.SIZE_EXPAND_FILL
	var map: StageMap = StageMap.new(state, _stage)
	map.size_flags_stretch_ratio = 1.5
	map.chosen.connect(_choose)
	split.add_child(map)
	split.add_child(_card(state))
	body.add_child(split)


func _choose(stage: PveCatalog.Stage) -> void:
	_stage = stage
	render()


func _card(state: IslandState) -> Control:
	var now: int = Session.server_now()
	var card: VBoxContainer = UiKit.column(10)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.paragraph(_stage.title(), "HeadingLabel", 300))
	info.add_child(UiKit.paragraph(I18n.t("ui.arena.desc." + _stage.id), "SoftLabel", 300))
	if not _stage.boss_phases.is_empty():
		info.add_child(UiKit.label(I18n.t("ui.pve.boss", {"n": str(_stage.boss_phases.size())}), "ErrorLabel"))
	var foes: HFlowContainer = HFlowContainer.new()
	foes.add_theme_constant_override("h_separation", 14)
	for foe: PveCatalog.Foe in _stage.foes:
		foes.add_child(foe_chip(foe))
	foes.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var versus: HBoxContainer = UiKit.row(14)
	versus.add_child(foes)
	var suggest: Label = UiKit.paragraph(I18n.t("ui.pve.suggest", {"lv": str(_stage.level), "n": str(_stage.team)}), "SoftLabel", 130)
	suggest.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	versus.add_child(suggest)
	info.add_child(versus)
	var claimed: bool = state.pve.first_wins.has(_stage.id)
	if claimed:
		info.add_child(UiKit.label(I18n.t("ui.pve.repeat_left", {"n": str(state.pve.repeat_left(now))}), "NumberLabel"))
		info.add_child(UiKit.reward_flow(_stage.repeat_win))
	else:
		info.add_child(UiKit.label(I18n.t("ui.pve.first_win"), "NumberLabel"))
		info.add_child(UiKit.reward_flow(_stage.first_win))
	card.add_child(UiKit.scroll(info))
	var lock: String = PveRules.lock_text(_stage, state)
	if not lock.is_empty():
		card.add_child(UiKit.label(lock, "ErrorLabel"))
	elif PveRules.can_quick(_stage, state):
		var missing: int = PveRules.quick_missing(state, now)
		var quick: Button = UiKit.button(I18n.t("ui.pve.quick") if missing == 0 else I18n.t("ui.pve.quick_missing", {"n": str(missing)}),
			_fight_again if missing == 0 else _prepare)
		quick.disabled = Session.is_busy()
		card.add_child(WriteLock.guard(quick) if missing == 0 else quick)
	var actions: HBoxContainer = UiKit.row()
	actions.add_child(UiKit.button(I18n.t("ui.pve.history"), Router.open.bind("pve_history")))
	var prepare: Button = UiKit.button(I18n.t("ui.pve.prepare"), _prepare, "PrimaryButton")
	prepare.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	prepare.disabled = not lock.is_empty()
	actions.add_child(prepare)
	card.add_child(actions)
	return card


func _prepare() -> void:
	PvePrepScreen.open_for(_stage.id)


func _fight_again() -> void:
	if Session.send(PveRules.RESOLVE, _stage.id, PveRules.payload(_stage, Session.state.pve.last_lineup, Session.state.pve.tactics)):
		render()


static func foe_chip(foe: PveCatalog.Foe, side: float = 84.0, variation: String = "NumberLabel") -> Control:
	var chip: VBoxContainer = UiKit.column(-2)
	chip.add_child(EnemyPortrait.new(foe.enemy, side))
	var line: HBoxContainer = UiKit.row(4)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(UiKit.image(Art.element(foe.enemy.element), 26))
	line.add_child(UiKit.label(I18n.t("ui.arena.level", {"n": str(foe.level)}), variation))
	chip.add_child(line)
	chip.tooltip_text = foe.enemy.title()
	return chip

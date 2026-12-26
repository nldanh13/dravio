class_name PveScreen
extends GameWindow
## Bản đồ ải (S40): quần đảo để chọn ải, bên phải là thẻ ải gọn: đánh ai, được gì, và nút vào trận.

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
	# Chữ lớn thì thẻ ải cần thêm bề ngang.
	map.size_flags_stretch_ratio = 1.5 if Settings.text_scale > 1.2 else 1.65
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
	var claimed: bool = state.pve.first_wins.has(_stage.id)
	var lock: String = PveRules.lock_text(_stage, state)
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.paragraph(_stage.title(), "HeadingLabel", 280))
	# Lời dạy chỉ có ích trước lần thắng đầu của một ải đã mở.
	if lock.is_empty() and not claimed:
		info.add_child(UiKit.paragraph(I18n.t("ui.arena.desc." + _stage.id), "SoftLabel", 280))
	var foes: HFlowContainer = HFlowContainer.new()
	foes.add_theme_constant_override("h_separation", 6)
	for foe: PveCatalog.Foe in _stage.foes:
		foes.add_child(_foe(foe, 64 if _stage.foes.size() > 3 else 88))
	info.add_child(foes)
	info.add_child(UiKit.paragraph(I18n.t("ui.pve.suggest", {"lv": str(_stage.level), "n": str(_stage.team)}), "SoftLabel", 280))
	var gains: VBoxContainer = UiKit.column(6)
	gains.add_child(UiKit.label(I18n.t("ui.pve.repeat_left", {"n": str(state.pve.repeat_left(now))}) if claimed else I18n.t("ui.pve.first_win"), "NumberLabel"))
	gains.add_child(UiKit.reward_flow(_stage.repeat_win if claimed else _stage.first_win))
	info.add_child(gains)
	card.add_child(UiKit.scroll(info))
	if not lock.is_empty():
		card.add_child(UiKit.label(lock, "ErrorLabel"))
	elif PveRules.can_quick(_stage, state):
		var missing: int = PveRules.quick_missing(state, now)
		var quick: Button = UiKit.button(I18n.t("ui.pve.quick") if missing == 0 else I18n.t("ui.pve.quick_missing", {"n": str(missing)}),
			_fight_again if missing == 0 else _prepare)
		quick.disabled = Session.is_busy()
		card.add_child(WriteLock.guard(quick) if missing == 0 else quick)
	var actions: HBoxContainer = UiKit.row()
	var history: Button = UiKit.glyph_button("clock", "ui.pve.history", Router.open.bind("pve_history"))
	history.custom_minimum_size.x = 72
	actions.add_child(history)
	var prepare: Button = UiKit.button(I18n.t("ui.pve.prepare"), _prepare, "PrimaryButton")
	prepare.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	prepare.disabled = not lock.is_empty()
	actions.add_child(prepare)
	card.add_child(actions)
	var panel: PanelContainer = UiKit.panel("CardPanel", card)
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return panel


func _prepare() -> void:
	PvePrepScreen.open_for(_stage.id)


func _fight_again() -> void:
	if Session.send(PveRules.RESOLVE, _stage.id, PveRules.payload(_stage, Session.state.pve.last_lineup, Session.state.pve.tactics)):
		render()


## Chân dung kẻ địch với dấu nguyên tố ở góc; chạm thì hiện tên và cấp.
static func _foe(foe: PveCatalog.Foe, side: float) -> Button:
	var node: Button = UiKit.button("", func() -> void: pass, "GhostButton")
	node.custom_minimum_size = Vector2(side, maxf(side, 64))
	node.add_child(EnemyPortrait.new(foe.enemy, side))
	var sign: TextureRect = UiKit.image(Art.element(foe.enemy.element), 26)
	node.add_child(sign)
	sign.position = Vector2(side - 26, side - 24)
	node.accessibility_name = "%s · %s" % [foe.enemy.title(), I18n.t("ui.hud.level", {"n": str(foe.level)})]
	node.pressed.connect(func() -> void: Hint.above(node, node.accessibility_name))
	return node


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

class_name PvePrepScreen
extends GameWindow
## Chuẩn bị đội (S41). Bản nháp đội hình nằm ở đây; chỉ trận được máy chủ nhận mới lưu đội.

static var _requested: String = ""

var _stage: PveCatalog.Stage
var _lineup: PackedStringArray = []
var _tactics: String = PveRules.TACTICS[0]
var _held: int = -1
var _error: String = ""
## Kết quả đánh thử của đúng đội và chiến thuật đang chọn.
var _trial: String = ""
var _tried: String = ""


static func open_for(stage_id: String) -> void:
	_requested = stage_id
	Router.open("pve_prep")


func _init() -> void:
	super("")


func _ready() -> void:
	var state: IslandState = Session.state
	_stage = PveCatalog.p1().stage(_requested)
	if _stage == null:
		_stage = PveRules.next_stage(state)
	_lineup = PveRules.last_lineup(state, Session.server_now())
	if "".join(_lineup).is_empty():
		_lineup = PveRules.suggested(_stage, _lineup, state, Session.server_now())
	if PveRules.TACTICS.has(state.pve.tactics):
		_tactics = state.pve.tactics
	Session.busy_changed.connect(_on_busy)
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	super()


func _title_text() -> String:
	return _stage.title()


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var now: int = Session.server_now()
	for i: int in _lineup.size():
		if not _lineup[i].is_empty() and state.dragon(_lineup[i]) == null:
			_lineup[i] = ""
	var split: HBoxContainer = UiKit.row(20)
	split.size_flags_vertical = Control.SIZE_EXPAND_FILL
	var field: Control = _field(state, now)
	field.size_flags_stretch_ratio = 1.35
	split.add_child(field)
	split.add_child(_roster(state, now))
	body.add_child(split)
	body.add_child(_footer(state, now))


# ── Sân: đội mình bên trái, kẻ địch bên phải ────────────────────────────────

func _field(state: IslandState, now: int) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(_rank("ui.prep.back", [3, 4], state, now))
	line.add_child(_rank("ui.prep.front", [0, 1, 2], state, now))
	line.add_child(UiKit.spacer())
	var foes: VBoxContainer = UiKit.column(6)
	foes.add_child(UiKit.label(I18n.t("ui.prep.enemies"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 1 if _stage.foes.size() == 1 else 2
	grid.size_flags_vertical = Control.SIZE_EXPAND | Control.SIZE_SHRINK_CENTER
	for foe: PveCatalog.Foe in _stage.foes:
		grid.add_child(PveScreen.foe_chip(foe, 150 if _stage.foes.size() == 1 else 96, "SceneLabel"))
	foes.add_child(grid)
	line.add_child(foes)
	var panel: PanelContainer = UiKit.panel("CardPanel", line)
	# Nền cùng màu đất của vùng sắp đánh.
	var soil: Color = BattleArena.ground_color(_stage.environment)
	var ground: StyleBoxFlat = StyleBoxFlat.new()
	ground.bg_color = soil.lightened(0.12)
	ground.border_color = soil.darkened(0.2)
	ground.set_border_width_all(4)
	ground.border_width_bottom = 8
	ground.set_corner_radius_all(20)
	ground.set_content_margin_all(16)
	panel.add_theme_stylebox_override("panel", ground)
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return panel


func _rank(title: String, slots: Array[int], state: IslandState, now: int) -> Control:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t(title), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var stack: VBoxContainer = UiKit.column(8)
	stack.alignment = BoxContainer.ALIGNMENT_CENTER
	stack.size_flags_vertical = Control.SIZE_EXPAND_FILL
	for slot: int in slots:
		stack.add_child(_slot(slot, state.dragon(_lineup[slot]) if not _lineup[slot].is_empty() else null, now))
	column.add_child(stack)
	return column


func _slot(slot: int, dragon: DragonState, now: int) -> Control:
	var button: Button = UiKit.button("" if dragon != null else str(slot + 1), _tap_slot.bind(slot), "TabButton")
	button.custom_minimum_size = Vector2(112, 104)
	button.toggle_mode = true
	button.set_pressed_no_signal(slot == _held)
	button.accessibility_name = I18n.t("ui.result.report.slot", {"n": str(slot + 1)})
	if dragon == null:
		return button
	button.accessibility_name += " " + dragon.display_name(I18n.locale)
	var art: TextureRect = UiKit.image(Art.species(dragon.species_id), 70)
	art.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	art.position.y -= 14
	button.add_child(art)
	var blocked: bool = not PveRules.blocked_key(dragon, now).is_empty()
	art.modulate.a = 0.45 if blocked else 1.0
	var level: Label = UiKit.label(I18n.t("ui.arena.level", {"n": str(dragon.level)}), "ErrorLabel" if blocked else "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
	level.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	level.offset_top = -30
	level.offset_bottom = -4
	UiKit.sized(level, 20)
	button.add_child(level)
	return button


## Chạm một ô rồi chạm ô khác để đổi chỗ.
func _tap_slot(slot: int) -> void:
	if _held < 0:
		_held = slot
	else:
		var moved: String = _lineup[_held]
		_lineup[_held] = _lineup[slot]
		_lineup[slot] = moved
		_held = -1
	render()


# ── Đàn rồng ────────────────────────────────────────────────────────────────

func _roster(state: IslandState, now: int) -> Control:
	var list: VBoxContainer = UiKit.column(8)
	var dragons: Array[DragonState] = state.dragons.duplicate()
	dragons.sort_custom(func(a: DragonState, b: DragonState) -> bool: return a.level > b.level if a.level != b.level else a.id < b.id)
	for dragon: DragonState in dragons:
		list.add_child(_roster_row(dragon, now))
	return UiKit.scroll(list)


func _roster_row(dragon: DragonState, now: int) -> Control:
	var in_team: bool = _lineup.has(dragon.id)
	var reason: String = PveRules.blocked_key(dragon, now)
	var button: Button = UiKit.button("", _tap_dragon.bind(dragon.id), "TabButton")
	button.custom_minimum_size = Vector2(0, 92)
	button.toggle_mode = true
	button.set_pressed_no_signal(in_team)
	button.disabled = not reason.is_empty() and not in_team
	button.accessibility_name = dragon.display_name(I18n.locale)
	var line: HBoxContainer = UiKit.row(10)
	UiKit.fill(line)
	line.offset_left = 12
	line.offset_right = -14
	line.add_child(UiKit.image(Art.species(dragon.species_id), 76))
	var names: VBoxContainer = UiKit.column(-4)
	names.alignment = BoxContainer.ALIGNMENT_CENTER
	names.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var title: Label = UiKit.label(dragon.display_name(I18n.locale), "NumberLabel")
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	names.add_child(title)
	var detail: HBoxContainer = UiKit.row(6)
	detail.add_child(UiKit.image(Art.element(dragon.element), 26))
	detail.add_child(UiKit.label(I18n.t("ui.arena.level", {"n": str(dragon.level)}), "SoftLabel"))
	names.add_child(detail)
	line.add_child(names)
	if not reason.is_empty():
		var why: Label = UiKit.paragraph(I18n.t(reason), "ErrorLabel", 150)
		why.size_flags_horizontal = Control.SIZE_SHRINK_END
		why.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		UiKit.sized(why, 19)
		line.add_child(why)
	else:
		var against: int = PveRules.matchup(dragon, _stage.main_enemy())
		if against != 0:
			var mark: Label = UiKit.label(I18n.t("ui.prep.match.up" if against > 0 else "ui.prep.match.down"), "NumberLabel" if against > 0 else "ErrorLabel")
			if against > 0:
				mark.add_theme_color_override("font_color", Palette.SUCCESS_TEXT)
			# Cùng hàng với cấp để tên rồng được trọn bề ngang.
			detail.add_child(UiKit.spacer())
			detail.add_child(mark)
	button.add_child(line)
	return button


func _tap_dragon(id: String) -> void:
	_error = ""
	var at: int = _lineup.find(id)
	if at >= 0:
		_lineup[at] = ""
	else:
		var slot: int = _held if _held >= 0 else _lineup.find("")
		if slot < 0:
			_error = I18n.t("ui.arena.full")
		else:
			_lineup[slot] = id
	_held = -1
	render()


# ── Chân màn ────────────────────────────────────────────────────────────────

func _footer(state: IslandState, now: int) -> Control:
	var line: HBoxContainer = UiKit.row()
	line.add_child(UiKit.button(I18n.t("ui.prep.tactics", {"t": I18n.t("ui.prep.tactic." + _tactics)}), _cycle_tactics))
	var better: PackedStringArray = PveRules.suggested(_stage, _lineup, state, now)
	if better != _lineup:
		line.add_child(UiKit.button(I18n.t("ui.prep.suggest_add", {"n": str(_count(better) - _count(_lineup))}), _use.bind(better)))
	else:
		var last: PackedStringArray = PveRules.last_lineup(state, now)
		if last != _lineup and _count(last) > 0:
			line.add_child(UiKit.button(I18n.t("ui.prep.auto_fill"), _use.bind(last)))
	var problem: String = _problem(state, now)
	if PveRules.can_try(state):
		var trial: Button = UiKit.button(I18n.t("ui.prep.try"), _try)
		trial.disabled = not problem.is_empty() or Session.is_busy()
		line.add_child(trial)
	var note: Label = UiKit.paragraph(problem if not problem.is_empty() else _error if not _error.is_empty() else _hint(), "ErrorLabel" if not problem.is_empty() or not _error.is_empty() else "SoftLabel", 120)
	note.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	line.add_child(note)
	var fight: Button = UiKit.button(I18n.t("ui.prep.fight" if not Session.is_busy() else "ui.battle.pending"), _fight, "PrimaryButton")
	fight.custom_minimum_size.x = 260
	fight.disabled = not problem.is_empty() or Session.is_busy()
	line.add_child(fight)
	return line


func _hint() -> String:
	if not _trial.is_empty() and _tried == PveRules.payload(_stage, _lineup, _tactics):
		return _trial
	return I18n.t("ui.prep.fewer", {"n": str(_stage.team)}) if _count(_lineup) < _stage.team else I18n.t("ui.prep.tactic.%s.desc" % _tactics)


func _problem(state: IslandState, now: int) -> String:
	if not PveRules.is_unlocked(_stage, state):
		return PveRules.lock_text(_stage, state)
	if _count(_lineup) == 0:
		return I18n.t("ui.prep.need_one")
	for id: String in _lineup:
		if not id.is_empty() and not PveRules.blocked_key(state.dragon(id), now).is_empty():
			return I18n.error_text("DRAGON_INELIGIBLE")
	return ""


static func _count(lineup: PackedStringArray) -> int:
	return lineup.size() - lineup.count("")


func _use(lineup: PackedStringArray) -> void:
	_lineup = lineup
	_held = -1
	_error = ""
	render()


func _cycle_tactics() -> void:
	_tactics = PveRules.TACTICS[(PveRules.TACTICS.find(_tactics) + 1) % PveRules.TACTICS.size()]
	render()


func _try() -> void:
	_error = ""
	_trial = ""
	_tried = PveRules.payload(_stage, _lineup, _tactics)
	Session.send(PveRules.TRIAL, _stage.id, _tried)


func _on_receipt(receipt: CommandReceipt) -> void:
	if receipt.trial_runs > 0 and _tried == PveRules.payload(_stage, _lineup, _tactics):
		_trial = I18n.t("ui.prep.tried", {"a": str(receipt.trial_wins), "b": str(receipt.trial_runs)})
		render()


func _fight() -> void:
	_error = ""
	Session.send(PveRules.RESOLVE, _stage.id, PveRules.payload(_stage, _lineup, _tactics))


func _on_busy(_busy: bool) -> void:
	render()


func _on_rejected(code: String) -> void:
	_error = I18n.error_text(code)
	render()

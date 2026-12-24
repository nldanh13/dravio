class_name CoreScreen
extends GameWindow
## Lõi Đảo: chăm lõi, chờ bão, rồi đưa rồng ra chống hoặc trú. Bên trái là tình hình, bên phải là việc làm được lúc này.

var _phase: CoreRules.Phase = CoreRules.Phase.CLOSED
var _team: PackedStringArray = []
## Rỗng nghĩa là thủ lĩnh tự chăm.
var _tender: String = ""
var _note: String = ""
var _defending: bool = false


func _init() -> void:
	super("ui.core.title")


func _ready() -> void:
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	super()


func _render(state: IslandState) -> void:
	var now: int = Session.server_now()
	var phase: CoreRules.Phase = CoreRules.phase(state, now)
	if phase != _phase:
		_note = ""
		if phase == CoreRules.Phase.CALM:
			_tender = _first_tender(state, now)
		elif phase == CoreRules.Phase.STORM:
			_team = CoreRules.suggested(state, now)
	_phase = phase
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(16)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column(12)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", left), 42))
	_situation(left, state, now)
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(right, 58))
	match phase:
		CoreRules.Phase.CALM: _calm(right, state, now)
		CoreRules.Phase.STORM: _storm(right, state, now)
		_: right.add_child(UiKit.empty(Glyph.new("shield", Palette.ENERGY, 110), I18n.t(CoreRules.phase_key(phase) + ".note")))


static func _first_tender(state: IslandState, now: int) -> String:
	for dragon: DragonState in state.dragons:
		if CoreRules.tender_block(dragon, now).is_empty():
			return dragon.id
	return ""


# ── Tình hình ───────────────────────────────────────────────────────────────

func _situation(side: VBoxContainer, state: IslandState, now: int) -> void:
	var core: CoreState = state.core
	var gem: Glyph = Glyph.new("gem", Palette.ENERGY if _phase != CoreRules.Phase.STORM else Palette.STORM, 120)
	gem.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	side.add_child(gem)
	side.add_child(UiKit.centred(I18n.t(CoreRules.phase_key(_phase)), "HeadingLabel"))
	var ends: int = CoreRules.phase_ends_at(state, now)
	if ends > now:
		var bar: ProgressBar = UiKit.bar(0.0, " ")
		var caption: Label = bar.get_child(0)
		var span: int = _span(core)
		count_down(ends, func(left: int) -> void:
			bar.value = clampf(1.0 - float(left) / span, 0.0, 1.0)
			caption.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
		side.add_child(bar)
	var facts: VBoxContainer = UiKit.column(6)
	if not core.last_result.is_empty():
		facts.add_child(UiKit.fact(I18n.t("ui.core.last"), I18n.t("ui.core.result." + core.last_result)))
	facts.add_child(UiKit.fact(I18n.t("ui.core.defended"), str(core.defended)))
	facts.add_child(UiKit.fact(I18n.t("ui.core.sheltered"), str(core.sheltered)))
	side.add_child(keep_scroll("facts", facts))
	if core.last_battle != null and not core.last_battle.events.is_empty():
		side.add_child(UiKit.button(I18n.t("ui.replay.again"), _replay))


func _span(core: CoreState) -> int:
	match _phase:
		CoreRules.Phase.TENDING: return CoreRules.LEADER_SECONDS if core.tender_id.is_empty() else CoreRules.TEND_SECONDS
		CoreRules.Phase.WARNING: return maxi(1, core.ends_at - CoreRules.STORM_SECONDS - core.tend_ends_at) if core.tend_ends_at > 0 else CoreRules.TEND_SECONDS
		CoreRules.Phase.STORM: return CoreRules.STORM_SECONDS
	return CoreRules.RECOVERY_SECONDS


# ── Việc làm được ───────────────────────────────────────────────────────────

func _calm(side: VBoxContainer, state: IslandState, now: int) -> void:
	if not _tender.is_empty() and (state.dragon(_tender) == null or not CoreRules.tender_block(state.dragon(_tender), now).is_empty()):
		_tender = ""
	side.add_child(UiKit.paragraph(I18n.t("ui.core.calm_note"), "SoftLabel"))
	var list: VBoxContainer = UiKit.column(8)
	var leader: HBoxContainer = UiKit.row(12)
	leader.add_child(UiKit.image(Art.texture("portrait.leader." + ("m" if state.account.leader_model == "m" else "f")), 60))
	leader.add_child(UiKit.caption(state.account.leader_name, UiKit.trimmed(UiKit.label(I18n.duration(CoreRules.LEADER_SECONDS), "SoftLabel"))))
	list.add_child(_row(leader, state.account.leader_name, "", _tender.is_empty()))
	for dragon: DragonState in state.dragons:
		var reason: String = CoreRules.tender_block(dragon, now)
		list.add_child(_dragon_row(dragon, reason, I18n.duration(CoreRules.TEND_SECONDS), _tender == dragon.id))
	side.add_child(keep_scroll("tenders", list))
	var block: String = CoreRules.tend_block(state)
	_warn(side, block)
	var act: Button = UiKit.button(I18n.t("ui.core.tend"), _tend, "PrimaryButton")
	act.disabled = not block.is_empty()
	side.add_child(act)


func _storm(side: VBoxContainer, state: IslandState, now: int) -> void:
	side.add_child(UiKit.section(I18n.t("ui.core.pick_team"), "%d/%d" % [_team.size(), PveProgress.TEAM_MAX]))
	var list: VBoxContainer = UiKit.column(8)
	var blocked: bool = false
	for dragon: DragonState in state.dragons:
		var reason: String = CoreRules.defender_block(dragon, now)
		blocked = blocked or (not reason.is_empty() and _team.has(dragon.id))
		list.add_child(_dragon_row(dragon, reason, I18n.t("ui.hud.level", {"n": str(dragon.level)}), _team.has(dragon.id)))
	side.add_child(keep_scroll("team", list))
	_warn(side, I18n.error_text("DRAGON_INELIGIBLE") if blocked else "")
	var line: HBoxContainer = UiKit.row()
	line.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.core.shelter"), _shelter)))
	var fight: Button = UiKit.button(I18n.t("ui.core.defend"), _defend, "PrimaryButton")
	fight.disabled = _team.is_empty() or blocked
	line.add_child(UiKit.flexible(fight))
	side.add_child(line)


func _warn(side: VBoxContainer, text: String) -> void:
	if not text.is_empty() or not _note.is_empty():
		side.add_child(UiKit.centred(text if not text.is_empty() else _note, "ErrorLabel"))


func _dragon_row(dragon: DragonState, reason: String, detail: String, chosen: bool) -> Control:
	var line: HBoxContainer = UiKit.row(12)
	line.add_child(UiKit.image(Art.species(dragon.species_id), 60))
	line.add_child(UiKit.caption(dragon.display_name(I18n.locale), UiKit.trimmed(UiKit.label(detail if reason.is_empty() else reason, "SoftLabel" if reason.is_empty() else "ErrorLabel"))))
	var row: Button = _row(line, dragon.display_name(I18n.locale), dragon.id, chosen)
	row.disabled = not reason.is_empty() and not chosen
	return row


func _row(line: HBoxContainer, spoken: String, id: String, chosen: bool) -> Button:
	if chosen:
		line.add_child(Glyph.new("check", Palette.MOSS, 34))
	var node: Button = UiKit.cell(line, _pick.bind(id), chosen, 10)
	node.accessibility_name = spoken
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _pick(id: String) -> void:
	_note = ""
	if _phase == CoreRules.Phase.CALM:
		_tender = id
	elif _team.has(id):
		_team.remove_at(_team.find(id))
	elif _team.size() < PveProgress.TEAM_MAX:
		_team.append(id)
	else:
		_note = I18n.t("ui.arena.full")
	render()


func _tend() -> void:
	Session.send(CoreRules.TEND, "", "dragon_id=" + _tender)


func _shelter() -> void:
	Session.send(CoreRules.SHELTER, "", CoreRules.shelter_payload(Session.state))


func _defend() -> void:
	_defending = Session.send(CoreRules.DEFEND, "", CoreRules.defend_payload(Session.state, _team))


func _replay() -> void:
	BattleScreen.play(Session.state.core.last_battle, true, I18n.t(CoreRules.phase_key(CoreRules.Phase.STORM)))


## Trận bão không vào lịch sử PvE nên biên nhận không kèm trận; trận nằm trong ảnh chụp đảo.
func _on_receipt(_receipt: CommandReceipt) -> void:
	if _defending and Session.state.core.last_battle != null:
		_replay()
	_defending = false


func _on_rejected(code: String) -> void:
	_defending = false
	_note = I18n.t("ui.core.passed") if code == "PREVIEW_EXPIRED" else I18n.error_text(code)
	render()

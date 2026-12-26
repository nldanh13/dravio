class_name PvePrepScreen
extends GameWindow
## Chuẩn bị đội (S41). Bản nháp đội hình nằm ở đây; chỉ trận được máy chủ nhận mới lưu đội.

## Khoảng giữa hai hàng khi có dải phản ứng chạy qua.
const LINK_GAP: int = 40

static var _requested: String = ""

var _stage: PveCatalog.Stage
var _lineup: PackedStringArray = []
var _tactics: String = PveRules.TACTICS[0]
var _held: int = -1
## Đang chỉ xem một nguyên tố hoặc những con khắc kẻ địch; rỗng là cả đàn.
var _pick: String = ""
var _pick_offset: int = 0
var _error: String = ""
## Kết quả đánh thử của đúng đội và chiến thuật đang chọn.
var _trial: String = ""
var _tried: String = ""
## Mở bảng trạng thái và phản ứng của đội đang xếp.
var _marks: Button
## Ô của đội trên sân, theo số ô.
var _slots: Array[Control] = [null, null, null, null, null]
## Phản ứng đội đã có ở lần vẽ trước; cái nào chưa có trong này là vừa mở ra.
var _known: PackedStringArray = []
var _drawn: bool = false


static func open_for(stage_id: String) -> void:
	_requested = stage_id
	Router.open("pve_prep")


func _init() -> void:
	super("ui.pve.title")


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
	if StatusRules.is_open(state):
		_marks = UiKit.button("", open_dialog.bind(_draw_marks))
		_purse.add_sibling(_marks)
		_name_marks()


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
	_name_marks()


func _team() -> Array[DragonState]:
	var team: Array[DragonState] = []
	for id: String in _lineup:
		if not id.is_empty():
			team.append(Session.state.dragon(id))
	return team


func _name_marks() -> void:
	if _marks != null:
		# Chưa có phản ứng nào thì không có gì để xem.
		_marks.visible = not StatusRules.reactions(_team()).is_empty()
		_marks.text = I18n.t("ui.status.button", {"n": str(StatusRules.reactions(_team()).size())})
		_marks.accessibility_name = _marks.text


## Đội này gây được trạng thái gì và cặp nguyên tố nào phản ứng với nhau.
func _draw_marks(column: VBoxContainer) -> void:
	column.add_child(UiKit.label(I18n.t("ui.status.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var list: VBoxContainer = UiKit.column(12)
	for row: Dictionary in StatusRules.statuses(_team()):
		var about: String = I18n.t("ui.status.chance", {"n": str(int(row["chance"])), "element": I18n.t("element." + str(row["element"]))})
		list.add_child(_mark_line([str(row["element"])], StatusRules.title(str(row["id"])), StatusRules.status_text(row), about))
	if list.get_child_count() == 0:
		list.add_child(UiKit.paragraph(I18n.t("ui.status.none"), "", 640))
	list.add_child(UiKit.label(I18n.t("ui.status.reactions"), "NumberLabel"))
	var reactions: Array[Dictionary] = StatusRules.reactions(_team())
	for row: Dictionary in reactions:
		var pair: Array[String] = [StatusRules.source(str(row["status"])), str(row["element"])]
		list.add_child(_mark_line(pair, StatusRules.title(str(row["id"])), StatusRules.reaction_text(row), StatusRules.condition_text(row)))
	if reactions.is_empty():
		list.add_child(UiKit.paragraph(I18n.t("ui.status.no_reaction"), "SoftLabel", 640))
	var scroll: ScrollContainer = keep_scroll("marks", list)
	scroll.custom_minimum_size = Vector2(700, minf(400, list.get_combined_minimum_size().y))
	column.add_child(scroll)
	var close: Button = UiKit.button(I18n.t("ui.btn.close"), close_dialog)
	close.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(close)


static func _mark_line(elements: Array[String], title: String, effect: String, about: String) -> Control:
	var line: HBoxContainer = UiKit.row(12)
	var icons: HBoxContainer = UiKit.row(2)
	icons.custom_minimum_size.x = 82
	icons.alignment = BoxContainer.ALIGNMENT_CENTER
	for element: String in elements:
		icons.add_child(UiKit.image(Art.element(element), 40))
	line.add_child(icons)
	var info: VBoxContainer = UiKit.column(0)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.paragraph("%s: %s" % [title, effect], "", 540))
	info.add_child(UiKit.paragraph(about, "SoftLabel", 540))
	line.add_child(info)
	return line


# ── Sân: đội mình bên trái, kẻ địch bên phải ────────────────────────────────

func _field(state: IslandState, now: int) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	var ranks: HBoxContainer = UiKit.row(LINK_GAP if StatusRules.is_open(state) else 14)
	var back: Control = _rank("ui.prep.back", [3, 4], state, now)
	ranks.add_child(back)
	ranks.add_child(_rank("ui.prep.front", [0, 1, 2], state, now))
	line.add_child(ranks)
	line.add_child(UiKit.spacer())
	var foes: VBoxContainer = UiKit.column(6)
	foes.add_child(UiKit.label(I18n.t("ui.prep.enemies"), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 1 if _stage.foes.size() == 1 else 2
	grid.size_flags_vertical = Control.SIZE_EXPAND | Control.SIZE_SHRINK_CENTER
	# Năm kẻ địch xếp ba hàng: hình nhỏ và sát lại, nếu không cả cửa sổ bị thu nhỏ.
	var crowded: bool = _stage.foes.size() > 4
	if crowded:
		grid.add_theme_constant_override("v_separation", 4)
	var sand: Color = BattleArena.ground_color(_stage.environment)
	for foe: PveCatalog.Foe in _stage.foes:
		var stand: PanelContainer = PanelContainer.new()
		stand.add_theme_stylebox_override("panel", BeachBox.tile(sand, Palette.DANGER.lerp(sand, 0.3), true))
		stand.add_child(PveScreen.foe_chip(foe, 150 if _stage.foes.size() == 1 else 64 if crowded else 96, "NumberLabel"))
		grid.add_child(stand)
	foes.add_child(grid)
	line.add_child(foes)
	var layout: VBoxContainer = UiKit.column(8)
	line.size_flags_vertical = Control.SIZE_EXPAND_FILL
	layout.add_child(line)
	var panel: PanelContainer = UiKit.panel("CardPanel", layout)
	# Chữ lớn mà thêm một hàng dưới sân thì nút Bắt đầu trận bị đẩy ra ngoài màn, nên xếp gọn dưới hàng sau.
	var large: bool = Settings.is_large_text()
	var perks: Container
	if large:
		perks = GridContainer.new()
		perks.columns = 2
	else:
		perks = UiKit.row(8)
	if StatusRules.is_open(state):
		panel.add_child(_link(perks))
	if MasteryRules.is_open(state):
		_synergies(perks, state)
	if perks.get_child_count() > 0:
		(back if large else layout).add_child(perks)
	else:
		perks.free()
	# Nền là bãi biển của vùng sắp đánh.
	panel.add_theme_stylebox_override("panel", BeachBox.new(_stage.environment))
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return panel


## Dải nối những ô có thể phản ứng với nhau, và tên của chúng ở hàng dưới sân. Hiện tối đa hai, còn lại xem ở nút trên cùng.
func _link(perks: Container) -> ReactionLinks:
	var team: Array[DragonState] = []
	for id: String in _lineup:
		team.append(Session.state.dragon(id) if not id.is_empty() else null)
	var rows: Array[Dictionary] = StatusRules.reactions(_team())
	var layer: ReactionLinks = ReactionLinks.new()
	var ids: PackedStringArray = []
	var fresh: bool = false
	for row: Dictionary in rows:
		ids.append(str(row["id"]))
	# Cái vừa mở ra được ưu tiên hiện.
	rows.sort_custom(func(a: Dictionary, b: Dictionary) -> bool: return not _known.has(str(a["id"])) and _known.has(str(b["id"])))
	for row: Dictionary in rows.slice(0, 2):
		var pair: Vector2i = StatusRules.link(row, team)
		var link: ReactionLinks.Link = ReactionLinks.Link.new()
		link.from = _slots[pair.x]
		link.to = _slots[pair.y]
		link.colors = [Palette.ELEMENTS[team[pair.x].element], Palette.ELEMENTS[team[pair.y].element]]
		link.fresh = _drawn and not _known.has(str(row["id"]))
		fresh = fresh or link.fresh
		layer.links.append(link)
		# Chữ lớn thì hàng này đẩy nút Bắt đầu trận ra ngoài; tên phản ứng vẫn có ở nút trên cùng.
		if Settings.is_large_text():
			continue
		for element: String in [team[pair.x].element, team[pair.y].element] as Array[String]:
			perks.add_child(UiKit.image(Art.element(element), 28))
		var maybe: String = I18n.t("ui.prep.reaction.maybe") + ": " if perks.get_child_count() == 2 else ""
		var text: Label = UiKit.trimmed(UiKit.label(maybe + StatusRules.title(str(row["id"])), "SceneLabel"))
		text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		perks.add_child(text)
	if fresh:
		AudioManager.play(AudioManager.Cue.REACTION)
	_known = ids
	_drawn = true
	return layer


## Đội có nhiều rồng cùng nguyên tố được cộng gì, ngay dưới sân để thấy khi đổi đội.
func _synergies(line: Container, state: IslandState) -> void:
	var team: Array[DragonState] = []
	for id: String in _lineup:
		if not id.is_empty():
			team.append(state.dragon(id))
	var groups: Array[MasteryRules.Synergy] = MasteryRules.synergies(team)
	if groups.is_empty():
		return
	# Một hàng duy nhất: có từ hai thứ thì nói ngắn, để ba ô hàng trước vẫn đủ chỗ.
	var brief: bool = groups.size() > 1 or line.get_child_count() > 0
	for group: MasteryRules.Synergy in groups:
		line.add_child(UiKit.image(Art.element(group.element), 28))
		var key: String = "ui.mastery.synergy" if not brief else "ui.mastery.synergy_short"
		var words: String = "+%d%%" % group.percent if Settings.is_large_text() else I18n.t(key, {"count": str(group.count), "n": str(group.percent)})
		var text: Label = UiKit.label(words, "SceneLabel")
		if not Settings.is_large_text():
			UiKit.trimmed(text)
		text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(text)


func _rank(title: String, slots: Array[int], state: IslandState, now: int) -> Control:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t(title), "SceneLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var stack: VBoxContainer = UiKit.column(8)
	stack.alignment = BoxContainer.ALIGNMENT_CENTER
	stack.size_flags_vertical = Control.SIZE_EXPAND_FILL
	for slot: int in slots:
		_slots[slot] = _slot(slot, state.dragon(_lineup[slot]) if not _lineup[slot].is_empty() else null, now)
		stack.add_child(_slots[slot])
	column.add_child(stack)
	return column


func _slot(slot: int, dragon: DragonState, now: int) -> Control:
	var button: Button = UiKit.button("" if dragon != null else str(slot + 1), _tap_slot.bind(slot), "TabButton")
	button.custom_minimum_size = Vector2(112, 104)
	button.toggle_mode = true
	button.set_pressed_no_signal(slot == _held)
	button.accessibility_name = I18n.t("ui.result.report.slot", {"n": str(slot + 1)})
	button.set_drag_forwarding(_lift.bind(slot, dragon), _can_land, _land_on.bind(slot))
	var sand: Color = BattleArena.ground_color(_stage.environment)
	for look: String in ["normal", "hover"]:
		button.add_theme_stylebox_override(look, BeachBox.tile(sand, Palette.MOSS, dragon != null))
	if dragon == null:
		return button
	button.accessibility_name += " " + dragon.display_name(I18n.locale)
	var art: TextureRect = Portraits.image(dragon, 66)
	art.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
	art.position.y -= 15
	button.add_child(art)
	UiKit.sticker(art)
	var blocked: bool = not PveRules.blocked_key(dragon, now).is_empty()
	art.modulate.a = 0.45 if blocked else 1.0
	var against: int = PveRules.matchup(dragon, _stage.main_enemy())
	if against != 0:
		var mark: Label = _match_mark(against, "▲" if against > 0 else "▼")
		mark.position = Vector2(8, 2)
		UiKit.sized(mark, 22)
		button.add_child(mark)
		button.accessibility_name += ", " + I18n.t("ui.prep.match.up" if against > 0 else "ui.prep.match.down")
	if dragon.health < 100:
		var health: Label = UiKit.label("%d%%" % dragon.health, "ErrorLabel" if dragon.health < PveRules.MIN_HEALTH else "NumberLabel", HORIZONTAL_ALIGNMENT_RIGHT)
		health.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
		health.offset_right = -8
		UiKit.sized(health, 18)
		button.add_child(health)
	var level: Label = UiKit.label(I18n.t("ui.arena.level", {"n": str(dragon.level)}), "ErrorLabel" if blocked else "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
	level.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_WIDE)
	level.grow_vertical = Control.GROW_DIRECTION_BEGIN
	level.offset_top = -7
	level.offset_bottom = -7
	UiKit.sized(level, 20)
	button.add_child(level)
	return button


## Mũi tên khắc chế, xanh khi rồng mạnh hơn kẻ địch chính.
static func _match_mark(against: int, text: String) -> Label:
	var mark: Label = UiKit.label(text, "NumberLabel" if against > 0 else "ErrorLabel")
	if against > 0:
		mark.add_theme_color_override("font_color", Contrast.ink(Palette.SUCCESS_TEXT))
	return mark


# Kéo ô sang ô khác để đổi chỗ, kéo ra hàng rồng để cho nghỉ (S41 §3).

func _lift(_at: Vector2, slot: int, dragon: DragonState) -> Variant:
	if dragon == null:
		return null
	var ghost: Control = Control.new()
	var art: TextureRect = Portraits.image(dragon, 96)
	art.position = Vector2(-48, -48)
	ghost.add_child(art)
	set_drag_preview(ghost)
	return {"slot": slot, "dragon": dragon.id}


## Đội có thể đổi giữa lúc kéo; chỉ nhận khi con rồng vẫn ở ô vừa nhấc lên.
func _can_land(_at: Vector2, data: Variant) -> bool:
	return data is Dictionary and data.has("slot") and _lineup[data["slot"]] == data["dragon"]


func _land_on(_at: Vector2, data: Variant, slot: int) -> void:
	_use(PveRules.swapped(_lineup, data["slot"], slot))


func _send_home(_at: Vector2, data: Variant) -> void:
	var left: PackedStringArray = _lineup.duplicate()
	left[data["slot"]] = ""
	_use(left)


## Chạm một ô rồi chạm ô khác để đổi chỗ.
func _tap_slot(slot: int) -> void:
	if _held < 0:
		_held = slot
	else:
		_lineup = PveRules.swapped(_lineup, _held, slot)
		_held = -1
	render()


# ── Đàn rồng ────────────────────────────────────────────────────────────────

func _roster(state: IslandState, now: int) -> Control:
	var side: VBoxContainer = UiKit.column(10)
	side.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var picks: Array[String] = PveRules.roster_picks(_stage, state)
	if not picks.has(_pick):
		_pick = ""
	if not picks.is_empty():
		side.add_child(_pick_line(picks))
	var list: VBoxContainer = UiKit.column(8)
	for dragon: DragonState in PveRules.roster(_stage, state, now, _pick):
		list.add_child(_roster_row(dragon, now))
	var scroll: ScrollContainer = keep_scroll("roster", list)
	scroll.set_drag_forwarding(Callable(), _can_land, _send_home)
	side.add_child(scroll)
	return side


## Chạm lại bộ lọc đang bật để xem cả đàn.
func _pick_line(picks: Array[String]) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	for id: String in picks:
		var strong: bool = id == PveRules.ADVANTAGE
		var tab: Button = UiKit.tab("▲" if strong else "", id == _pick, _filter_by.bind(id), 68)
		tab.custom_minimum_size.y = 64
		tab.accessibility_name = I18n.t("ui.prep.match.up" if strong else "element." + id)
		if not strong:
			var icon: TextureRect = UiKit.image(Art.element(id), 36)
			icon.set_anchors_and_offsets_preset(Control.PRESET_CENTER)
			tab.add_child(icon)
		line.add_child(tab)
	# Một hàng vuốt ngang, để danh sách rồng bên dưới còn đủ chỗ.
	var strip: ScrollContainer = UiKit.scroll(line)
	strip.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	strip.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	strip.size_flags_vertical = Control.SIZE_FILL
	strip.get_h_scroll_bar().changed.connect(func() -> void: strip.scroll_horizontal = _pick_offset, CONNECT_ONE_SHOT)
	strip.get_h_scroll_bar().value_changed.connect(func(value: float) -> void: _pick_offset = roundi(value))
	return strip


func _filter_by(id: String) -> void:
	_pick = "" if _pick == id else id
	_scrolls.erase("roster")
	render()


func _roster_row(dragon: DragonState, now: int) -> Control:
	var in_team: bool = _lineup.has(dragon.id)
	var reason: String = PveRules.blocked_key(dragon, now)
	var usable: bool = reason.is_empty() or in_team
	var button: Button = UiKit.button("", _tap_dragon.bind(dragon.id) if usable else open_dialog.bind(_draw_reason.bind(dragon.id)), "TabButton")
	button.custom_minimum_size = Vector2(0, 92)
	button.toggle_mode = true
	button.set_pressed_no_signal(in_team)
	button.toggled.connect(func(_on: bool) -> void: button.set_pressed_no_signal(in_team))
	button.accessibility_name = dragon.display_name(I18n.locale) if reason.is_empty() else "%s, %s" % [dragon.display_name(I18n.locale), I18n.t(reason)]
	var line: HBoxContainer = UiKit.row(10)
	UiKit.fill(line)
	line.offset_left = 12
	line.offset_right = -14
	var art: TextureRect = Portraits.image(dragon, 76)
	art.modulate.a = 1.0 if reason.is_empty() else 0.45
	line.add_child(art)
	UiKit.sticker(art)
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
			# Cùng hàng với cấp để tên rồng được trọn bề ngang.
			detail.add_child(UiKit.spacer())
			detail.add_child(_match_mark(against, I18n.t("ui.prep.match.up" if against > 0 else "ui.prep.match.down")))
	button.add_child(line)
	return button


## Vì sao con này chưa ra trận được, và cách gỡ: gọi về nếu nó đang giúp việc trên đảo.
func _draw_reason(column: VBoxContainer, id: String) -> void:
	var dragon: DragonState = Session.state.dragon(id)
	var reason: String = "" if dragon == null else PveRules.blocked_key(dragon, Session.server_now())
	if reason.is_empty():
		close_dialog()
		return
	column.add_child(UiKit.label(dragon.display_name(I18n.locale), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var art: TextureRect = Portraits.image(dragon, 140)
	art.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(art)
	column.add_child(UiKit.centred(I18n.t(reason), "NumberLabel"))
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(UiKit.button(I18n.t("ui.btn.close"), close_dialog))
	if WorkRules.can_recall(dragon):
		line.add_child(UiKit.button(I18n.t("ui.work.recall"), Session.send.bind(WorkRules.REST, id, ""), "PrimaryButton"))
	column.add_child(line)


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
	line.add_child(UiKit.button(I18n.t("ui.prep.tactics", {"t": I18n.t("ui.prep.tactic." + _tactics)}), open_dialog.bind(_draw_tactics)))
	var better: PackedStringArray = PveRules.suggested(_stage, _lineup, state, now)
	if better != _lineup:
		line.add_child(UiKit.button(I18n.t("ui.prep.suggest_add", {"n": str(_count(better) - _count(_lineup))}), _use.bind(better)))
	else:
		var last: PackedStringArray = PveRules.last_lineup(state, now)
		if last != _lineup and _count(last) > 0:
			line.add_child(UiKit.button(I18n.t("ui.prep.auto_fill"), _use.bind(last)))
	var problem: String = _problem(state, now)
	if PveRules.can_try(state):
		var trial: Button = WriteLock.guard(UiKit.button(I18n.t("ui.prep.try"), _try))
		trial.disabled = not problem.is_empty() or Session.is_busy()
		line.add_child(trial)
	# Đủ ba nút phụ thì chúng chia nhau chỗ, nếu không hàng này đẩy nút Bắt đầu ra ngoài màn.
	var tight: bool = line.get_child_count() > 2
	if tight:
		for button: Button in line.get_children():
			UiKit.flexible(button, 110).size_flags_stretch_ratio = button.text.length() + 5
	var wrong: String = problem if not problem.is_empty() else _error
	var note: Label = UiKit.paragraph(wrong if not wrong.is_empty() else _hint(), "ErrorLabel" if not wrong.is_empty() else "SoftLabel", 120)
	note.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	note.size_flags_stretch_ratio = 20.0 if tight else 1.0
	# Câu báo lỗi dài mà chen giữa hàng đã có hai nút phụ thì xuống bảy tám dòng, đẩy cả cửa sổ thu nhỏ; nó đứng riêng một dòng ở trên.
	var above: bool = line.get_child_count() > 1 and not wrong.is_empty()
	if above:
		# Rộng sẵn, để lần đo đầu không tưởng câu này xuống bảy tám dòng.
		note.custom_minimum_size.x = 700
		line.add_child(UiKit.spacer())
	else:
		if line.get_child_count() == 1:
			note.custom_minimum_size.x = 300
		line.add_child(note)
	var fight: Button = WriteLock.guard(UiKit.button(I18n.t("ui.prep.fight" if not Session.is_busy() else "ui.battle.pending"), _fight, "PrimaryButton"))
	fight.custom_minimum_size.x = 260
	fight.disabled = not problem.is_empty() or Session.is_busy()
	line.add_child(fight)
	if not above:
		return line
	var both: VBoxContainer = UiKit.column(6)
	both.add_child(note)
	both.add_child(line)
	return both


func _hint() -> String:
	if not _trial.is_empty() and _tried == PveRules.payload(_stage, _lineup, _tactics):
		return _trial
	return I18n.t("ui.prep.fewer", {"n": str(_stage.team)}) if _count(_lineup) < _stage.team else ""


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


## Bốn cách chọn mục tiêu, mỗi cách một câu giải thích (S41 §6).
func _draw_tactics(column: VBoxContainer) -> void:
	column.custom_minimum_size.x = 620
	column.add_child(UiKit.label(I18n.t("ui.prep.tactics_title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	for id: String in PveRules.TACTICS:
		var about: VBoxContainer = UiKit.column(0)
		about.add_child(UiKit.label(I18n.t("ui.prep.tactic." + id), "NumberLabel"))
		about.add_child(UiKit.paragraph(I18n.t("ui.prep.tactic.%s.desc" % id), "SoftLabel", 300))
		var choice: Button = UiKit.cell(about, _set_tactics.bind(id), id == _tactics)
		choice.accessibility_name = I18n.t("ui.prep.tactic." + id)
		column.add_child(choice)


func _set_tactics(id: String) -> void:
	_tactics = id
	close_dialog()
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

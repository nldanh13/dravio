class_name FestivalScreen
extends GameWindow
## Sự kiện (S76): bên trái là danh sách, bên phải là sự kiện đang chọn. Không có đếm ngược gấp và không báo món sắp mất.
## Tham số tùy chọn: `pick` là `week`, `holiday`, `return`, `weekend` hoặc `calendar`.

const WEEKEND: String = "weekend"
const CALENDAR: String = "calendar"
const ART: Dictionary[String, String] = {
	"EVT_BUILD_FESTIVAL": "brick", "EVT_NURTURE_SEASON": "warm", "EVT_FAMILY_TRIAL": "knower", "EVT_SEASON_FAIR": "stall",
}
const AHEAD: int = 4

var _picked: String = FestivalRules.WEEK


func _init() -> void:
	super("ui.fest.title")


func _ready() -> void:
	_picked = args.get("pick", _picked)
	super()


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var tracks: Array[FestivalRules.Track] = FestivalRules.tracks(state, Session.server_now())
	var weekend: bool = EventRules.is_running(state, Session.server_now())
	var open: Array = tracks.map(func(track: FestivalRules.Track) -> String: return track.id) + [CALENDAR] + ([WEEKEND] if weekend else [])
	if not open.has(_picked):
		_picked = FestivalRules.WEEK
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column(10)
	var side: VBoxContainer = UiKit.column(12)
	for track: FestivalRules.Track in tracks:
		list.add_child(_track_entry(track, state))
		if track.id == _picked:
			_track(side, track, state)
	if weekend:
		var left: Label = UiKit.label("", "SoftLabel")
		list.add_child(_entry(WEEKEND, UiKit.image(Art.event("weekend"), 64), I18n.t("ui.event.weekend.name"), left))
		count_down(EventRules.weekend_end(Session.server_now()), _show_left.bind(left))
	list.add_child(_entry(CALENDAR, Glyph.new("clock", Palette.WOOD_DARK, 56), I18n.t("ui.fest.calendar"), null))
	if not state.festival.owned.is_empty():
		list.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.fest.to_showcase"), Router.open.bind("leader", {"tab": "showcase"}))))
	columns.add_child(UiKit.share(keep_scroll("list", list), 36))
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", side), 64))
	match _picked:
		WEEKEND: _weekend(side, state)
		CALENDAR: _calendar(side, state)


func _track_entry(track: FestivalRules.Track, state: IslandState) -> Control:
	var note: Label = UiKit.label("", "SoftLabel")
	if track.waiting() > 0:
		note = UiKit.label(I18n.t("ui.fest.gift"), "NumberLabel")
	else:
		count_down((track.first + track.length) * FestivalRules.DAY, _show_left.bind(note))
	match track.id:
		FestivalRules.HOLIDAY: return _entry(track.id, _holiday_picture(state.festival.holiday, 64), FestivalRules.holiday_name(state.festival.holiday), note)
		FestivalRules.RETURN: return _entry(track.id, UiKit.image(Art.cosmetic("return"), 64), I18n.t("ui.fest.return"), note)
	return _entry(track.id, _picture(state.festival.week, 64), FestivalRules.name_of(state.festival.week), note)


static func _show_left(seconds: int, label: Label) -> void:
	label.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(seconds)})


func _entry(id: String, icon: Control, title: String, note: Label) -> Button:
	var line: HBoxContainer = UiKit.row(12)
	icon.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(icon)
	var words: VBoxContainer = UiKit.column(2)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.paragraph(title, "HeadingLabel", 130 * Settings.text_scale))
	if note != null:
		words.add_child(UiKit.trimmed(note))
	line.add_child(words)
	var node: Button = UiKit.cell(line, _pick.bind(id), id == _picked)
	node.accessibility_name = title
	return node


static func _picture(week: int, side: float) -> Control:
	return UiKit.image(Art.cosmetic(ART[FestivalRules.event_of(week)]), side)


static func _holiday_picture(id: String, side: float) -> Control:
	return UiKit.image(Art.cosmetic("holiday." + id.get_slice(".", 0)), side)


func _pick(id: String) -> void:
	_picked = id
	render()


# ── Sự kiện tính ngày ───────────────────────────────────────────────────────

func _track(side: VBoxContainer, track: FestivalRules.Track, state: IslandState) -> void:
	var today: int = Session.server_now() / FestivalRules.DAY - track.first
	var weekly: bool = track.id == FestivalRules.WEEK
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.paragraph(FestivalRules.rule_of(state.festival.week) if weekly else I18n.t("ui.fest.rule.any"), "", 200))
	info.add_child(UiKit.section(I18n.t("ui.fest.today_done" if track.is_marked(today) else "ui.fest.today_open"), I18n.t("ui.fest.progress", {"n": str(track.marked()), "m": str(track.length)})))
	info.add_child(_days(track, today))
	var gifts: HBoxContainer = UiKit.row(10)
	for step: int in track.steps.size():
		gifts.add_child(_gift(track, step))
	info.add_child(gifts)
	var window: String = _window_of(track.first, track.length)
	info.add_child(UiKit.paragraph("%s · %s" % [_season_of(state.festival.week), window] if weekly else window, "SoftLabel", 200))
	info.add_child(UiKit.paragraph("%s %s" % [I18n.t("ui.fest.new_day", {"t": I18n.clock(track.first * FestivalRules.DAY)}), I18n.t("ui.fest.kept_after")], "SoftLabel", 200))
	side.add_child(keep_scroll(track.id, info))


static func _season_of(week: int) -> String:
	return I18n.t("ui.fest.season", {"name": FestivalRules.season_name(FestivalRules.season_of(week))})


static func _window_of(first: int, length: int) -> String:
	return I18n.t("ui.fest.window", {"from": I18n.day(first * FestivalRules.DAY), "to": I18n.day((first + length) * FestivalRules.DAY - 1)})


## Từng ngày của sự kiện: ngày đã tính có dấu, hôm nay có viền.
static func _days(track: FestivalRules.Track, today: int) -> Control:
	var line: HBoxContainer = UiKit.row(6)
	for day: int in track.length:
		var done: bool = track.is_marked(day)
		var cell: VBoxContainer = UiKit.column(0)
		var name: String = I18n.t("ui.fest.day.%d" % FestivalRules.weekday((track.first + day) * FestivalRules.DAY))
		cell.add_child(UiKit.label(name, "NumberLabel" if day == today else "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		var mark: Control = Glyph.new("check", Palette.MOSS, 26) if done else Control.new()
		mark.custom_minimum_size = Vector2(26, 26)
		mark.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		cell.add_child(mark)
		var box: PanelContainer = UiKit.panel("ReadyPanel" if day == today else "ChipPanel", cell)
		box.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		box.accessibility_name = "%s, %s" % [name, I18n.t("ui.fest.day_done")] if done else name
		line.add_child(box)
	return line


func _gift(track: FestivalRules.Track, step: int) -> Control:
	var goal: FestivalRules.Step = track.steps[step]
	var ready: bool = track.can_claim(step)
	var column: VBoxContainer = UiKit.column(4)
	column.add_child(UiKit.label(I18n.t("ui.fest.goal", {"n": str(goal.goal)}), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var pieces: HBoxContainer = UiKit.row(10)
	pieces.size_flags_vertical = Control.SIZE_EXPAND_FILL
	var names: PackedStringArray = []
	for id: String in goal.rewards:
		var piece: VBoxContainer = UiKit.column(4)
		piece.add_child(Showcase.picture(id, 68))
		piece.add_child(UiKit.small_caption(FestivalRules.cosmetic_name(id)))
		pieces.add_child(UiKit.share(piece, 1))
		names.append(FestivalRules.cosmetic_name(id))
	column.add_child(pieces)
	if ready:
		var claim: Button = UiKit.button(I18n.t("ui.quest.claim"), Session.send.bind(FestivalRules.CLAIM, goal.target, track.payload))
		claim.accessibility_name = "%s: %s" % [I18n.t("ui.quest.claim"), ", ".join(names)]
		column.add_child(UiKit.flexible(claim, 90))
	else:
		var note: String = I18n.t("ui.fest.claimed") if track.is_claimed(step) else "%d/%d" % [track.marked(), goal.goal]
		var words: Label = UiKit.label(note, "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
		words.custom_minimum_size.y = 64
		words.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		column.add_child(words)
	return UiKit.share(UiKit.panel("ReadyPanel" if ready else "CardPanel", column), 1)


# ── Cuối tuần nghiên cứu ────────────────────────────────────────────────────

func _weekend(side: VBoxContainer, state: IslandState) -> void:
	var info: VBoxContainer = UiKit.column(12)
	info.add_child(UiKit.paragraph(I18n.t("ui.event.weekend.name"), "TitleLabel", 200))
	var picture: Control = UiKit.image(Art.event("weekend"), 150)
	picture.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	info.add_child(picture)
	info.add_child(UiKit.paragraph(I18n.t("ui.event.weekend.effect", {"n": str(ResearchCatalog.p2().weekend_cut)}), "HeadingLabel", 200))
	info.add_child(UiKit.paragraph(I18n.t("ui.event.weekend.rule"), "SoftLabel", 200))
	side.add_child(keep_scroll("weekend", info))
	side.add_child(EventScreen.go_button(state))


# ── Lịch ────────────────────────────────────────────────────────────────────

## Bốn tuần tới, ngày lễ đứng trước tuần mà nó mở ra.
func _calendar(side: VBoxContainer, state: IslandState) -> void:
	var list: VBoxContainer = UiKit.column(10)
	var today: int = Session.server_now() / FestivalRules.DAY
	var first: int = FestivalRules.start_of(state.festival.week) / FestivalRules.DAY
	var feasts: Array[FestivalRules.Holiday] = FestivalRules.holidays_between(today, first + AHEAD * 7)
	for week: int in range(state.festival.week, state.festival.week + AHEAD):
		var from: int = FestivalRules.start_of(week) / FestivalRules.DAY
		while not feasts.is_empty() and feasts[0].first < from + 7:
			var feast: FestivalRules.Holiday = feasts.pop_front()
			var open: bool = feast.first <= today
			list.add_child(_plan(_holiday_picture(feast.id, 64), FestivalRules.holiday_name(feast.id), _window_of(feast.first, feast.length), "", I18n.t("ui.fest.rule.any"), open))
		list.add_child(_plan(_picture(week, 64), FestivalRules.name_of(week), _window_of(from, 7), _season_of(week), FestivalRules.rule_of(week), week == state.festival.week))
	side.add_child(UiKit.paragraph(I18n.t("ui.fest.calendar_note"), "SoftLabel", 200))
	side.add_child(keep_scroll("calendar", list))


static func _plan(picture: Control, title: String, window: String, note: String, rule: String, running: bool) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	line.add_child(picture)
	var words: VBoxContainer = UiKit.column(2)
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.paragraph(title, "HeadingLabel", 200))
	var detail: String = I18n.t("ui.fest.now") if running else note
	words.add_child(UiKit.paragraph(window if detail.is_empty() else "%s · %s" % [window, detail], "SoftLabel", 200))
	words.add_child(UiKit.paragraph(rule, "", 200))
	line.add_child(words)
	return UiKit.panel("ReadyPanel" if running else "CardPanel", line)

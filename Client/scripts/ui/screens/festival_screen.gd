class_name FestivalScreen
extends GameWindow
## Sự kiện (S76): bên trái là danh sách, bên phải là sự kiện đang chọn. Không có đếm ngược gấp và không báo món sắp mất.
## Tham số tùy chọn: `pick` là `week`, `weekend` hoặc `calendar`.

const WEEK: String = "week"
const WEEKEND: String = "weekend"
const CALENDAR: String = "calendar"
const ART: Dictionary[String, String] = {
	"EVT_BUILD_FESTIVAL": "brick", "EVT_NURTURE_SEASON": "warm", "EVT_FAMILY_TRIAL": "knower", "EVT_SEASON_FAIR": "stall",
}
const AHEAD: int = 4

var _picked: String = WEEK


func _init() -> void:
	super("ui.fest.title")


func _ready() -> void:
	_picked = args.get("pick", _picked)
	super()


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var weekend: bool = EventRules.is_running(state, Session.server_now())
	if _picked == WEEKEND and not weekend:
		_picked = WEEK
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column(10)
	list.add_child(_week_entry(state))
	if weekend:
		var left: Label = UiKit.label("", "SoftLabel")
		list.add_child(_entry(WEEKEND, UiKit.image(Art.event("weekend"), 64), I18n.t("ui.event.weekend.name"), left))
		count_down(EventRules.weekend_end(Session.server_now()), _show_left.bind(left))
	list.add_child(_entry(CALENDAR, Glyph.new("clock", Palette.WOOD_DARK, 56), I18n.t("ui.fest.calendar"), null))
	if not state.festival.owned.is_empty():
		list.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.fest.to_showcase"), Router.open.bind("leader", {"tab": "showcase"}))))
	columns.add_child(UiKit.share(keep_scroll("list", list), 36))
	var side: VBoxContainer = UiKit.column(12)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", side), 64))
	match _picked:
		WEEKEND: _weekend(side, state)
		CALENDAR: _calendar(side, state)
		_: _week(side, state)


func _week_entry(state: IslandState) -> Control:
	var note: Label = UiKit.label("", "SoftLabel")
	if FestivalRules.waiting_count(state) > 0:
		note = UiKit.label(I18n.t("ui.fest.gift"), "NumberLabel")
	else:
		count_down(FestivalRules.start_of(state.festival.week + 1), _show_left.bind(note))
	return _entry(WEEK, _picture(state.festival.week, 64), FestivalRules.name_of(state.festival.week), note)


static func _show_left(seconds: int, label: Label) -> void:
	label.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(seconds)})


func _entry(id: String, icon: Control, title: String, note: Label) -> Button:
	var line: HBoxContainer = UiKit.row(12)
	icon.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(icon)
	var words: VBoxContainer = UiKit.column(2)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.paragraph(title, "HeadingLabel", 100))
	if note != null:
		words.add_child(UiKit.trimmed(note))
	line.add_child(words)
	var node: Button = UiKit.cell(line, _pick.bind(id), id == _picked)
	node.accessibility_name = title
	return node


static func _picture(week: int, side: float) -> Control:
	return UiKit.image(Art.cosmetic(ART[FestivalRules.event_of(week)]), side)


func _pick(id: String) -> void:
	_picked = id
	render()


# ── Sự kiện của tuần ────────────────────────────────────────────────────────

func _week(side: VBoxContainer, state: IslandState) -> void:
	var book: FestivalRules.Book = state.festival
	var now: int = Session.server_now()
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.paragraph(FestivalRules.rule_of(book.week), "", 200))
	var today: bool = FestivalRules.is_marked(book, FestivalRules.weekday(now))
	info.add_child(UiKit.section(I18n.t("ui.fest.today_done" if today else "ui.fest.today_open"), I18n.t("ui.fest.progress", {"n": str(FestivalRules.marked_count(book))})))
	info.add_child(_days(book, FestivalRules.weekday(now)))
	var gifts: HBoxContainer = UiKit.row(10)
	for step: int in mini(book.rewards.size(), FestivalRules.milestones().size()):
		gifts.add_child(_gift(book, step))
	info.add_child(gifts)
	info.add_child(UiKit.paragraph("%s · %s" % [I18n.t("ui.fest.season", {"name": FestivalRules.season_name(FestivalRules.season_of(book.week))}), _window_of(book.week)], "SoftLabel", 200))
	info.add_child(UiKit.paragraph("%s %s" % [I18n.t("ui.fest.new_day", {"t": I18n.clock(FestivalRules.start_of(book.week))}), I18n.t("ui.fest.kept")], "SoftLabel", 200))
	side.add_child(keep_scroll("week", info))


static func _window_of(week: int) -> String:
	return I18n.t("ui.fest.window", {"from": I18n.day(FestivalRules.start_of(week)), "to": I18n.day(FestivalRules.start_of(week + 1) - 1)})


## Bảy ngày của tuần: ngày đã tính có dấu, hôm nay có viền.
static func _days(book: FestivalRules.Book, today: int) -> Control:
	var line: HBoxContainer = UiKit.row(6)
	for day: int in 7:
		var done: bool = FestivalRules.is_marked(book, day)
		var cell: VBoxContainer = UiKit.column(0)
		var name: String = I18n.t("ui.fest.day.%d" % day)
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


func _gift(book: FestivalRules.Book, step: int) -> Control:
	var id: String = book.rewards[step]
	var days: int = FestivalRules.milestones()[step]
	var ready: bool = FestivalRules.can_claim(book, step)
	var column: VBoxContainer = UiKit.column(4)
	column.add_child(UiKit.label(I18n.t("ui.fest.goal", {"n": str(days)}), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	column.add_child(Showcase.picture(id, 68))
	var title: Label = UiKit.small_caption(FestivalRules.cosmetic_name(id))
	title.size_flags_vertical = Control.SIZE_EXPAND_FILL
	column.add_child(title)
	if ready:
		var claim: Button = UiKit.button(I18n.t("ui.quest.claim"), Session.send.bind(FestivalRules.CLAIM, str(days), "week=%d" % book.week))
		claim.accessibility_name = "%s: %s" % [I18n.t("ui.quest.claim"), title.text]
		column.add_child(UiKit.flexible(claim, 90))
	else:
		var note: String = I18n.t("ui.fest.claimed") if FestivalRules.is_claimed(book, step) else "%d/%d" % [FestivalRules.marked_count(book), days]
		var words: Label = UiKit.label(note, "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
		words.custom_minimum_size.y = 64
		words.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		column.add_child(words)
	var card: Control = UiKit.panel("ReadyPanel" if ready else "CardPanel", column)
	return UiKit.share(card, 1)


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

func _calendar(side: VBoxContainer, state: IslandState) -> void:
	var list: VBoxContainer = UiKit.column(10)
	for week: int in range(state.festival.week, state.festival.week + AHEAD):
		var running: bool = week == state.festival.week
		var line: HBoxContainer = UiKit.row(14)
		line.add_child(_picture(week, 64))
		var words: VBoxContainer = UiKit.column(2)
		words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		words.add_child(UiKit.paragraph(FestivalRules.name_of(week), "HeadingLabel", 200))
		words.add_child(UiKit.paragraph("%s · %s" % [_window_of(week), I18n.t("ui.fest.now") if running else I18n.t("ui.fest.season", {"name": FestivalRules.season_name(FestivalRules.season_of(week))})], "SoftLabel", 200))
		words.add_child(UiKit.paragraph(FestivalRules.rule_of(week), "", 200))
		line.add_child(words)
		list.add_child(UiKit.panel("ReadyPanel" if running else "CardPanel", line))
	side.add_child(UiKit.paragraph(I18n.t("ui.fest.calendar_note"), "SoftLabel", 200))
	side.add_child(keep_scroll("calendar", list))

class_name LeaderScreen
extends GameWindow
## Hồ sơ thủ lĩnh (S26): cấp, bốn con số về đảo, mã người chơi, thành tựu và danh hiệu. Tham số tùy chọn: `tab`.

const ICONS: Dictionary[String, String] = {
	"owned_species_discovered": "codex", "breed_eggs": "dragons", "build_steps": "build", "pve_first_wins": "pve",
	"evolve_success": "dragons",
}

var _tab: String = "profile"
## Nhóm đang lọc ở tab Lịch sử, rỗng là tất cả.
var _group: String = ""
## Danh hiệu chưa xem lúc mở màn này, giữ dấu tới khi rời trang.
var _fresh_titles: Dictionary[String, bool] = {}


func _init() -> void:
	super("ui.leader.title")


func _ready() -> void:
	_tab = args.get("tab", _tab)
	super()


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var tabs: Array[String] = ["profile", "achievements"]
	var ready: int = AchievementRules.waiting_count(state)
	var achievements: String = I18n.t("ui.bag.src.achievement")
	var captions: PackedStringArray = [I18n.t("ui.leader.tab.profile"), achievements if ready == 0 else "%s (%d)" % [achievements, ready]]
	if state.achievements_enabled:
		tabs.append("titles")
		for id: String in AchievementRules.new_titles(state):
			_fresh_titles[id] = true
		if _tab == "titles":
			SeenItems.first_look(AchievementRules.TITLES, state, AchievementRules.titles(state))
		var unread: int = _fresh_titles.size()
		var words: String = I18n.t("ui.leader.tab.titles")
		captions.append(words if unread == 0 or _tab == "titles" else "%s (%d)" % [words, unread])
	if FestivalRules.is_open(state):
		tabs.append("showcase")
		captions.append(I18n.t("ui.leader.tab.showcase"))
	if state.history_enabled:
		tabs.append("history")
		captions.append(I18n.t("ui.leader.tab.history"))
	var head: HBoxContainer = UiKit.tabs(tabs, captions, _tab, _select, 200)
	body.add_child(head)
	if _tab == "achievements" and not state.achievements_enabled:
		var note: Label = UiKit.paragraph(I18n.t("ui.godot.ach.note"), "SoftLabel", 200)
		note.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		head.add_child(note)
	match _tab:
		"achievements": _achievements(state)
		"titles": _titles(state)
		"showcase": _showcase(state)
		"history": _history(state)
		_: _profile(state)


func _select(tab: String) -> void:
	# Xem xong rồi rời đi thì hết mới.
	if _tab == "titles":
		_fresh_titles.clear()
	_tab = tab
	render()


func _profile(state: IslandState) -> void:
	var account: AccountState = state.account
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var side: VBoxContainer = UiKit.column(6)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	columns.add_child(UiKit.share(side, 36))
	side.add_child(_leader(state, 300))
	side.add_child(UiKit.trimmed(UiKit.label(account.leader_name, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER)))
	if state.achievements_enabled:
		var worn: String = AchievementRules.title_of(account.equipped_title)
		side.add_child(UiKit.trimmed(UiKit.label(worn if not worn.is_empty() else I18n.t("ui.leader.no_title"), "NumberLabel" if not worn.is_empty() else "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)))
	var public: Button = UiKit.button(I18n.t("ui.leader.view_public"), open_dialog.bind(_public))
	public.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	side.add_child(public)

	var main: VBoxContainer = UiKit.column(14)
	var level: VBoxContainer = UiKit.column(8)
	level.add_child(UiKit.label(I18n.t("ui.hud.level", {"n": str(account.leader_level)}), "HeadingLabel"))
	var xp: String = "XP %s / %s" % [I18n.number(account.leader_exp), I18n.number(account.leader_next_xp)] if account.leader_next_xp > 0 else I18n.t("ui.leader.max")
	level.add_child(UiKit.stat_bar("xp", account.leader_xp_ratio(), xp))
	level.add_child(UiKit.paragraph(I18n.t("ui.leader.note"), "SoftLabel", 200))
	main.add_child(UiKit.panel("CardPanel", level))
	var facts: VBoxContainer = UiKit.column(8)
	facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.dragons"), I18n.number(state.owned_count())))
	var friend: DragonState = state.dragon(RosterRules.representative(state))
	if friend != null:
		# Tên dài liền chữ phải xuống dòng trong cột, không đẩy nút đóng ra khỏi màn.
		var row := UiKit.row()
		row.add_child(UiKit.label(I18n.t("ui.represent.chip"), "SoftLabel"))
		var nickname := UiKit.paragraph(friend.display_name(I18n.locale), "NumberLabel")
		nickname.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		row.add_child(nickname)
		facts.add_child(row)
	var hall: HBoxContainer = UiKit.fact(I18n.t("ui.leader.stat.hq"), I18n.t("ui.hud.level", {"n": str(account.hq_level)}))
	if account.tutorial_done:
		hall.add_child(UiKit.button(I18n.t("ui.progress.open"), Router.open.bind("progress")))
	facts.add_child(hall)
	facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.codex"), "%d/%d" % [CodexRules.opened_count(state), Catalog.p1().species_list.size()]))
	if account.created_at > 0:
		var days: int = maxi(0, Session.server_now() - account.created_at) / 86400 + 1
		facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.days"), I18n.t("ui.leader.days", {"n": I18n.number(days)})))
	main.add_child(UiKit.panel("CardPanel", facts))
	var id_line: HBoxContainer = UiKit.row()
	# Mã đã rút gọn ở giữa, cần giữ cả bốn ký tự cuối để người chơi đối chiếu.
	id_line.add_child(UiKit.paragraph(I18n.t("ui.leader.uid", {"id": short_uid(account.uid)}), "SoftLabel"))
	var copy: Button = UiKit.button(I18n.t("ui.leader.copy"), func() -> void: DisplayServer.clipboard_set(account.uid))
	copy.pressed.connect(func() -> void: Hint.above(copy, I18n.t("ui.leader.copied")))
	id_line.add_child(copy)
	main.add_child(id_line)
	columns.add_child(UiKit.share(keep_scroll("profile", main), 64))


func _public(column: VBoxContainer) -> void:
	column.add_child(PlayerCard.draw(Session.state))
	column.add_child(UiKit.centred(I18n.t("ui.leader.public_note"), "SoftLabel"))
	var close: Button = UiKit.button(I18n.t("ui.leader.view_self"), close_dialog)
	close.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(close)


static func short_uid(uid: String) -> String:
	return uid if uid.length() <= 13 else uid.left(8) + "…" + uid.right(4)


## Chuỗi có thưởng đứng trước.
func _achievements(state: IslandState) -> void:
	var list: VBoxContainer = UiKit.column()
	var rest: Array[Catalog.Achievement] = []
	for series: Catalog.Achievement in AchievementRules.shown(state):
		if AchievementRules.waiting(series, state).is_empty():
			rest.append(series)
		else:
			list.add_child(_series(series, state))
	for series: Catalog.Achievement in rest:
		list.add_child(_series(series, state))
	body.add_child(keep_scroll("achievements", list))


## Có bậc chờ nhận thì hiện thưởng của mọi bậc đó, còn không thì của bậc sắp tới.
func _series(series: Catalog.Achievement, state: IslandState) -> Control:
	var steps: int = series.steps.size()
	var reached: int = AchievementRules.reached(series, state)
	var waiting: Array[Catalog.Milestone] = AchievementRules.waiting(series, state)
	var next: Catalog.Milestone = series.steps[mini(reached, steps - 1)]
	var have: int = mini(AchievementRules.progress(series.event, state), next.goal)
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.hud(ICONS[series.event]), 64))
	var info: VBoxContainer = UiKit.column(4)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.godot.ach." + series.event), "HeadingLabel")))
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.godot.ach.goal." + series.event, {"n": I18n.number(waiting[-1].goal if not waiting.is_empty() else next.goal)}), "SoftLabel")))
	if state.achievements_enabled and (not waiting.is_empty() or reached < steps):
		info.add_child(UiKit.rewards(AchievementRules.total(waiting) if not waiting.is_empty() else next.rewards))
	content.add_child(info)
	var side: VBoxContainer = UiKit.column(6)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	side.custom_minimum_size.x = 260
	side.add_child(UiKit.label(I18n.t("ui.godot.ach.step", {"a": str(reached), "b": str(steps)}), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if waiting.is_empty():
		var text: String = I18n.t("ui.leader.ready") if reached == steps else "%s / %s" % [I18n.number(have), I18n.number(next.goal)]
		side.add_child(UiKit.bar(float(have) / next.goal, text))
	else:
		# Nhận bậc cao nhất thì máy chủ trả luôn các bậc trước còn chờ.
		side.add_child(UiKit.button(I18n.t("ui.quest.claim"), Session.send.bind(AchievementRules.CLAIM, waiting[-1].id, "")))
	content.add_child(side)
	return UiKit.panel("CardPanel" if waiting.is_empty() else "ReadyPanel", content)


## Đang đeo gì thì ảnh mang đúng món đó.
## Chữ càng lớn thì ảnh càng nhỏ, để tên và nút bên dưới còn nằm trong cửa sổ.
static func _leader(state: IslandState, most: float) -> Control:
	var side: float = most / maxf(1.0, Settings.text_scale)
	if FestivalRules.is_open(state) and state.festival.worn.values().any(func(id: String) -> bool: return not id.is_empty()):
		return Showcase.leader(state, side)
	var portrait: TextureRect = Showcase.portrait(state, side)
	portrait.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	return portrait


## Đồ từ sự kiện tuần: chạm để đeo, chạm lần nữa để cất.
func _showcase(state: IslandState) -> void:
	if state.festival.owned.is_empty():
		body.add_child(UiKit.empty(UiKit.image(Art.cosmetic("guest"), 140), I18n.t("ui.cos.empty"), UiKit.button(I18n.t("ui.cos.to_events"), Router.open.bind("event"), "PrimaryButton")))
		return
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var preview: VBoxContainer = UiKit.column(12)
	preview.alignment = BoxContainer.ALIGNMENT_CENTER
	preview.add_child(_leader(state, 260))
	preview.add_child(UiKit.centred(I18n.t("ui.cos.note"), "SoftLabel"))
	columns.add_child(UiKit.share(preview, 34))
	var list: VBoxContainer = UiKit.column(12)
	for slot: String in FestivalRules.SLOTS:
		var owned: PackedStringArray = FestivalRules.owned(state, slot)
		if owned.is_empty():
			continue
		list.add_child(UiKit.section(I18n.t("ui.cos.slot." + slot), str(owned.size())))
		var grid: GridContainer = GridContainer.new()
		grid.columns = UiKit.columns(4)
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 10)
		for id: String in owned:
			grid.add_child(_piece(id, slot, state.festival.worn.get(slot, "") == id))
		# Ít món thì ô vẫn giữ bề rộng một phần tư.
		for _blank: int in maxi(0, grid.columns - owned.size()):
			var blank: Control = Control.new()
			blank.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			grid.add_child(blank)
		list.add_child(grid)
	columns.add_child(UiKit.share(keep_scroll("showcase", list), 66))


static func _piece(id: String, slot: String, worn: bool) -> Button:
	var content: VBoxContainer = UiKit.column(4)
	content.add_child(Showcase.picture(id, 84))
	content.add_child(UiKit.small_caption(FestivalRules.cosmetic_name(id)))
	if worn:
		content.add_child(UiKit.label(I18n.t("ui.leader.equipped"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var cell: Button = UiKit.cell(content, Session.send.bind(FestivalRules.WEAR, slot if worn else id, ""), worn, 6)
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cell.accessibility_name = FestivalRules.cosmetic_name(id)
	return cell


## Chạm một danh hiệu để đeo, chạm lần nữa để cất.
func _titles(state: IslandState) -> void:
	var owned: PackedStringArray = AchievementRules.titles(state)
	body.add_child(UiKit.paragraph(I18n.t("ui.leader.titles_empty" if owned.is_empty() else "ui.leader.titles_note"), "SoftLabel"))
	var list: VBoxContainer = UiKit.column()
	var grid: GridContainer = _title_grid()
	list.add_child(grid)
	for id: String in owned:
		var worn: bool = state.account.equipped_title == id
		var line: HBoxContainer = UiKit.row()
		var name: Label = UiKit.trimmed(UiKit.label(AchievementRules.title_of(id), "HeadingLabel"))
		name.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(name)
		if worn:
			line.add_child(UiKit.label(I18n.t("ui.leader.equipped"), "SoftLabel"))
		var cell: Button = UiKit.cell(line, Session.send.bind(AchievementRules.DISPLAY, "" if worn else id, ""), worn)
		cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		cell.accessibility_name = AchievementRules.title_of(id)
		if _fresh_titles.has(id):
			cell.add_child(UiKit.new_mark())
			cell.accessibility_name += ", " + I18n.t("ui.bag.new")
		grid.add_child(cell)
	var ahead: GridContainer = _title_grid()
	for series: Catalog.Achievement in AchievementRules.shown(state):
		var step: Catalog.Milestone = AchievementRules.next_title(series, state)
		if step != null:
			ahead.add_child(_title_ahead(series, step, state))
	if ahead.get_child_count() > 0:
		list.add_child(UiKit.label(I18n.t("ui.leader.titles_ahead"), "HeadingLabel"))
		list.add_child(ahead)
	else:
		ahead.free()
	body.add_child(keep_scroll("titles", list))


static func _title_grid() -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	return grid


## Danh hiệu kế tiếp của một chuỗi: cần gì và đã được tới đâu. Chạm thì sang trang Thành tựu, nơi nhận nó (S26).
func _title_ahead(series: Catalog.Achievement, step: Catalog.Milestone, state: IslandState) -> Button:
	var have: int = mini(AchievementRules.progress(series.event, state), step.goal)
	var info: VBoxContainer = UiKit.column(4)
	info.add_child(UiKit.trimmed(UiKit.label(AchievementRules.title_of(step.id), "SoftLabel")))
	info.add_child(UiKit.paragraph(I18n.t("ui.godot.ach.goal." + series.event, {"n": I18n.number(step.goal)}), "SoftLabel", 100))
	var text: String = I18n.t("ui.leader.ready") if have == step.goal else "%s / %s" % [I18n.number(have), I18n.number(step.goal)]
	info.add_child(UiKit.bar(float(have) / step.goal, text))
	var cell: Button = UiKit.cell(info, _select.bind("achievements"))
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cell.accessibility_name = "%s, %s" % [AchievementRules.title_of(step.id), text]
	return cell


func _history(state: IslandState) -> void:
	if state.history.is_empty():
		body.add_child(UiKit.empty(UiKit.image(Art.hud("quests"), 120), I18n.t("ui.leader.history_empty")))
		return
	var groups: Array[String] = HistoryRules.groups(state)
	if not groups.has(_group):
		_group = ""
	if groups.size() > 1:
		var ids: Array[String] = [""]
		var captions: PackedStringArray = [I18n.t("ui.history.all")]
		for group: String in groups:
			ids.append(group)
			captions.append(I18n.t("ui.history.group." + group))
		body.add_child(UiKit.tabs(ids, captions, _group, _filter, 170))
	var list: VBoxContainer = UiKit.column(8)
	for item: RefundRecord in HistoryRules.shown(state, _group):
		list.add_child(_refund(item))
	list.add_child(UiKit.centred(I18n.t("ui.history.note"), "SoftLabel"))
	body.add_child(keep_scroll("history" + _group, list))


func _filter(group: String) -> void:
	_group = group
	render()


func _refund(item: RefundRecord) -> Control:
	var line: HBoxContainer = UiKit.row(18)
	line.custom_minimum_size.y = 72
	var info: VBoxContainer = UiKit.column(2)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.paragraph(HistoryRules.title(item), "HeadingLabel"))
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.history.ago", {"t": I18n.ago(Session.server_now() - item.at)}), "SoftLabel")))
	line.add_child(info)
	line.add_child(UiKit.amounts(item.amounts))
	return UiKit.panel("CardPanel", line)

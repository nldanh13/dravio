class_name BagScreen
extends GameWindow
## Túi đồ: tab bên trái, lưới vật phẩm ở giữa, chi tiết và nơi dùng bên phải.

const COLUMNS: int = 4
const SOURCES_SHOWN: int = 3
const MADE_SHOWN: int = 4
## Ít loại hơn mức này thì nhìn là thấy, không cần nút tìm.
const SEARCH_FROM: int = 8

## Cách xếp giữ tới khi tắt game.

var _tab: String = "all"
## Vật phẩm chưa xem lần nào; xem rồi thì mất chấm.
var _fresh: Dictionary[String, bool] = {}
var _picked: String = ""
var _query: String = ""
## Đang mở nhóm cuộn kỹ năng.
var _in_scrolls: bool = false
var _quantity: int = 1
var _job: String = ""
var _young: String = ""


func _init() -> void:
	super("ui.bag.title")


## Mở từ thẻ công trình đang xây thì vào thẳng hộp tăng tốc cho đúng việc đó.
func _ready() -> void:
	super()
	add_child(KeyboardLift.new())
	for job: JobState in BagRules.speedup_targets(Session.state, Session.server_now()):
		var item: Catalog.Item = BagRules.best_speedup(job, Session.state, Session.server_now())
		if job.id == args.get("job", "") and item != null:
			_picked = item.id
			render()
			_open_speedup(item, job)


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	_fresh = SeenItems.fresh(state)
	SeenItems.open_bag(state)
	var owned: Array[Catalog.Item] = BagRules.owned(_tab, state)
	var items: Array[Catalog.Item] = BagRules.view(owned, _query, Settings.bag_sort, _fresh, state)
	var searching: bool = not _query.strip_edges().is_empty()
	var scrolls: Array[Catalog.Item] = []
	var others: Array[Catalog.Item] = []
	for item: Catalog.Item in items:
		if item.category == "skill_scroll" and not searching:
			scrolls.append(item)
		else:
			others.append(item)
	if scrolls.is_empty():
		_in_scrolls = false
	var shown: Array[Catalog.Item] = scrolls if _in_scrolls else others
	# Khi xóa từ khóa, các cuộn vẫn có trong túi nhưng đã nằm sau ô nhóm.
	if _picked.is_empty() or not shown.has(Catalog.p1().item(_picked)):
		_picked = shown[0].id if not shown.is_empty() else ""
	if _fresh.erase(_picked):
		SeenItems.mark(state, _picked)
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var tabs: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(tabs, 18))
	for tab: String in BagRules.TABS:
		tabs.add_child(UiKit.tab(I18n.t("ui.bag.tab." + tab), tab == _tab, _set_tab.bind(tab), 0))
	if searching or owned.size() >= SEARCH_FROM:
		var find: Button = UiKit.glyph_button("search", "ui.bag.search", open_dialog.bind(_draw_search))
		find.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		tabs.add_child(find)
	var middle: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(middle, 47))
	if _in_scrolls:
		middle.add_child(UiKit.button("‹ " + I18n.t("ui.bag.scroll_group"), _show_scrolls.bind(false)))
	if searching:
		middle.add_child(_search_line(items.size()))
	if items.is_empty() and searching:
		middle.size_flags_stretch_ratio = 82
		middle.add_child(UiKit.empty(UiKit.image(Art.hud("bag"), 140), I18n.t("ui.bag.search.none", {"q": _query.strip_edges()})))
		return
	elif items.is_empty():
		# Không có gì để xem chi tiết thì bỏ cả cột phải.
		middle.size_flags_stretch_ratio = 82
		middle.add_child(UiKit.empty(UiKit.image(Art.hud("bag"), 140), I18n.t("ui.bag.empty." + _tab), UiKit.button(I18n.t("ui.bag.empty.go"), Router.open.bind("quests"))))
		return
	else:
		var grid: GridContainer = GridContainer.new()
		# Chữ từ 130% thì bớt một cột, không thì từ dài trong tên bị bẻ đôi.
		grid.columns = COLUMNS if Settings.text_scale < 1.3 else COLUMNS - 1
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 10)
		for item: Catalog.Item in shown:
			grid.add_child(_cell(UiKit.item(item, 60), I18n.name_of(item.name), state.item_count(item.id), _pick.bind(item.id), item.id == _picked, _fresh.has(item.id)))
		if not _in_scrolls and not scrolls.is_empty():
			var count: int = 0
			for item: Catalog.Item in scrolls:
				count += state.item_count(item.id)
			grid.add_child(_cell(UiKit.item(scrolls[0], 60), I18n.t("ui.bag.scroll_group"), count, _show_scrolls.bind(true), false, scrolls.any(func(item: Catalog.Item) -> bool: return _fresh.has(item.id))))
		while grid.get_child_count() < grid.columns:
			var blank: Control = UiKit.spacer()
			blank.size_flags_vertical = Control.SIZE_FILL
			grid.add_child(blank)
		middle.add_child(keep_scroll("items_%s_%s" % [_tab, _in_scrolls], grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 35))
	var picked: Catalog.Item = Catalog.p1().item(_picked)
	if picked != null:
		_detail(right, state, picked)


func _search_line(count: int) -> Control:
	var line: HBoxContainer = UiKit.row()
	var text: Label = UiKit.trimmed(UiKit.label(I18n.t("ui.bag.matched", {"n": str(count)}), "NumberLabel"), 100)
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(text)
	line.add_child(UiKit.button(I18n.t("ui.bag.search.clear"), _search.bind("")))
	return line


## Tìm theo tên và chọn cách xếp. Lưới phía sau chỉ dựng lại khi đóng hộp, để ô gõ không mất con trỏ.
func _draw_search(column: VBoxContainer) -> void:
	column.custom_minimum_size.x = 640
	var field: LineEdit = LineEdit.new()
	field.text = _query
	field.placeholder_text = I18n.t("ui.bag.search.hint")
	field.max_length = 40
	field.clear_button_enabled = true
	field.custom_minimum_size.y = 64
	column.add_child(field)
	column.add_child(UiKit.label(I18n.t("ui.dlist.sort"), "NumberLabel"))
	var captions: PackedStringArray = []
	for sort: String in BagRules.SORTS:
		captions.append(I18n.t("ui.bag.sort." + sort))
	column.add_child(UiKit.tabs(BagRules.SORTS, captions, Settings.bag_sort, func(sort: String) -> void:
		Settings.bag_sort = sort
		Settings.save()
		render()))
	var show_all: Button = UiKit.button("", close_dialog, "PrimaryButton")
	column.add_child(show_all)
	var count: Callable = func() -> void:
		show_all.text = I18n.t("ui.bag.show", {"n": str(BagRules.view(BagRules.owned(_tab, Session.state), _query, Settings.bag_sort, _fresh, Session.state).size())})
	field.text_changed.connect(func(text: String) -> void:
		_query = text
		count.call())
	field.text_submitted.connect(func(_text: String) -> void: close_dialog())
	count.call()


## Lưới phía sau hộp phải theo kịp chữ vừa gõ.
func close_dialog() -> bool:
	var closed: bool = super()
	if closed:
		render()
	return closed


func _search(query: String) -> void:
	_query = query
	_picked = ""
	render()


func _cell(picture: Control, title: String, count: int, action: Callable, chosen: bool, fresh: bool = false) -> Control:
	var content: VBoxContainer = UiKit.column(2)
	content.add_child(picture)
	content.add_child(UiKit.small_caption(title))
	content.add_child(UiKit.label("×" + I18n.compact(count, 1000), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var node: Button = UiKit.cell(content, action, chosen, 5)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.accessibility_name = "%s ×%d" % [title, count]
	if fresh:
		node.add_child(UiKit.new_mark())
		node.accessibility_name += ", " + I18n.t("ui.bag.new")
	return node


func _detail(side: VBoxContainer, state: IslandState, item: Catalog.Item) -> void:
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.item(item, 96))
	info.add_child(UiKit.centred(I18n.name_of(item.name), "HeadingLabel"))
	info.add_child(UiKit.centred("%s · %s" % [I18n.t("ui.bag.cat." + item.category), I18n.t("ui.bag.owned", {"n": I18n.number(state.item_count(item.id))})], "SoftLabel"))
	info.add_child(UiKit.paragraph(I18n.t("ui.bag.desc." + item.category, {"t": I18n.duration(item.seconds)})))
	var skill: Catalog.Skill = Catalog.p1().skill_of_scroll(item.id)
	if skill != null:
		info.add_child(UiKit.paragraph(DragonSkillsTab.effect_text(skill, 1), "NumberLabel"))
		if SkillRules.NOT_APPLIED.has(skill.effect):
			info.add_child(UiKit.paragraph(I18n.t("ui.skills.not_applied"), "ErrorLabel"))
	var sources: Array[Catalog.ItemSource] = BagRules.sources(item, state)
	if not sources.is_empty():
		info.add_child(UiKit.label(I18n.t("ui.bag.sources"), "HeadingLabel"))
		for i: int in mini(SOURCES_SHOWN, sources.size()):
			info.add_child(source_row(sources[i], item, state))
		if sources.size() > SOURCES_SHOWN:
			info.add_child(UiKit.label(I18n.t("ui.bag.more_sources", {"n": str(sources.size() - SOURCES_SHOWN)}), "SoftLabel"))
	var made: PackedStringArray = BagRules.made_from(item.id, state)
	if not made.is_empty():
		info.add_child(UiKit.label(I18n.t("ui.bag.made"), "HeadingLabel"))
		var names: String = " · ".join(made.slice(0, MADE_SHOWN))
		info.add_child(UiKit.paragraph(names if made.size() <= MADE_SHOWN else "%s · %s" % [names, I18n.t("ui.bag.more_made", {"n": str(made.size() - MADE_SHOWN)})], "SoftLabel"))
	side.add_child(keep_scroll("item", info))
	match item.action:
		"job.speedup":
			var none: bool = BagRules.speedup_targets(state, Session.server_now()).is_empty()
			if none:
				side.add_child(UiKit.paragraph(I18n.t("ui.bag.reason.no_job"), "SoftLabel"))
			var use: Button = UiKit.button(I18n.t("ui.bag.use"), _open_speedup.bind(item), "PrimaryButton")
			use.disabled = none
			side.add_child(use)
		"dragon.growth_speedup":
			var nobody: bool = BagRules.growing(state).is_empty()
			if nobody:
				side.add_child(UiKit.paragraph(I18n.t("ui.bag.reason.no_young"), "SoftLabel"))
			var grow: Button = UiKit.button(I18n.t("ui.bag.use_on_dragon"), _open_catalyst.bind(item), "PrimaryButton")
			grow.disabled = nobody
			side.add_child(grow)
		"skill.learn", "skill.upgrade":
			side.add_child(UiKit.button(I18n.t("ui.bag.use_on_dragon"), _choose_dragon.bind("skills", item.id), "PrimaryButton"))
		"gear.enhance", "gear.socket":
			side.add_child(UiKit.button(I18n.t("ui.gear.open"), _choose_dragon.bind("gear", item.id), "PrimaryButton"))
		"evolution.extend" when state.branches_enabled:
			side.add_child(UiKit.button(I18n.t("ui.bag.use_on_dragon"), _choose_dragon.bind("evo", item.id), "PrimaryButton"))
		"recipe.craft":
			var recipe: Catalog.Recipe = CraftRules.using_item(item.id, state)
			if recipe != null:
				side.add_child(UiKit.button(I18n.t("ui.bag.use_craft"), Router.open.bind("craft", {"recipe": recipe.id}), "PrimaryButton"))
		"blueprint.unlock":
			side.add_child(UiKit.button(I18n.t("ui.bag.use_craft"), Router.open.bind("craft"), "PrimaryButton"))
		_:
			side.add_child(UiKit.paragraph(I18n.t("ui.godot.item_later"), "SoftLabel"))


## Một nguồn kiếm và nút dẫn tới đó.
static func source_row(source: Catalog.ItemSource, item: Catalog.Item, state: IslandState) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.paragraph(I18n.t("ui.bag.src." + source.kind, {"n": str(source.stage)}), "SoftLabel", 100))
	var place: BagRules.Place = BagRules.place(source, item, state)
	if place != null:
		line.add_child(UiKit.button(I18n.t("ui.quest.go"), Router.open.bind(place.screen, place.args)))
	return line


func _choose_dragon(tab: String, item_id: String) -> void:
	pick_dragon(I18n.t("ui.breed.pick"), Session.state.dragons, func(dragon: DragonState) -> String:
			return I18n.t("ui.evo.tries.full", {"n": str(EvolutionRules.extra_max())}) if tab == "evo" and not EvolutionRules.can_extend(dragon, Session.state) else "",
		func(dragon: DragonState) -> bool:
			Router.open("dragon", {"id": dragon.id, "tab": tab, "scroll": item_id})
			return true)


# ── Tăng tốc ────────────────────────────────────────────────────────────────

func _open_speedup(item: Catalog.Item, job: JobState = null) -> void:
	var now: int = Session.server_now()
	if job == null:
		var targets: Array[JobState] = BagRules.speedup_targets(Session.state, now)
		if targets.is_empty():
			render()
			return
		job = targets[0]
	_job = job.id
	_quantity = BagRules.enough(item, job, Session.state, now)
	open_dialog(_draw_speedup.bind(item))


func _draw_speedup(column: VBoxContainer, item: Catalog.Item) -> void:
	var state: IslandState = Session.state
	var now: int = Session.server_now()
	var targets: Array[JobState] = BagRules.speedup_targets(state, now)
	# Việc cũ có thể đã xong. Không chuyển số vật phẩm đã chọn sang việc khác.
	var job: JobState = null
	for target: JobState in targets:
		if target.id == _job:
			job = target
			break
	if job == null or state.item_count(item.id) == 0:
		close_dialog.call_deferred()
		return
	var most: int = mini(999, state.item_count(item.id))
	_quantity = clampi(_quantity, 1, most)
	column.add_child(UiKit.label(I18n.name_of(item.name), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	for target: JobState in targets:
		var pick: Button = UiKit.tab("", target == job, _set_job.bind(target.id))
		count_down(target.end_at, func(left: int) -> void:
			pick.text = "%s · %s" % [_job_name(target), I18n.t("ui.bag.left", {"t": I18n.countdown(left)})])
		column.add_child(pick)
	column.add_child(UiKit.stepper(_quantity, most, _set_quantity))
	var cut: int = item.seconds * _quantity
	var left: int = job.seconds_left(now)
	column.add_child(UiKit.paragraph(I18n.t("ui.bag.preview", {"job": _job_name(job), "t": I18n.duration(mini(cut, left)), "left": I18n.duration(maxi(0, left - cut))}), "NumberLabel"))
	if cut - left >= item.seconds:
		column.add_child(UiKit.paragraph(I18n.t("ui.bag.waste", {"t": I18n.duration(cut - left)}), "ErrorLabel"))
		column.add_child(UiKit.button(I18n.t("ui.bag.just_enough"), _set_quantity.bind(BagRules.enough(item, job, state, now))))
	column.add_child(dialog_actions(I18n.t("ui.bag.use"), Session.send.bind(BagRules.USE, item.id, BagRules.use_payload(item, _quantity, job))))


## Chỉ chọn mặc định lúc mở hộp. Khi đồng bộ đảo, thứ tự rồng có thể thay đổi.
func _open_catalyst(item: Catalog.Item) -> void:
	var herd: Array[DragonState] = BagRules.growing(Session.state)
	if herd.is_empty():
		render()
		return
	if not herd.has(Session.state.dragon(_young)):
		_young = herd[0].id
	open_dialog(_draw_catalyst.bind(item))


func _draw_catalyst(column: VBoxContainer, item: Catalog.Item) -> void:
	var herd: Array[DragonState] = BagRules.growing(Session.state)
	var young: DragonState = Session.state.dragon(_young)
	if not herd.has(young) or Session.state.item_count(item.id) == 0:
		close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(I18n.name_of(item.name), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var list: VBoxContainer = UiKit.column(10)
	for dragon: DragonState in herd:
		var pick: Button = UiKit.tab("", dragon == young, _set_young.bind(dragon.id))
		count_down(dragon.grows_at, func(left: int) -> void:
			pick.text = "%s · %s" % [dragon.display_name(I18n.locale), I18n.t("ui.bag.left", {"t": I18n.countdown(left)})])
		list.add_child(pick)
	if herd.size() > 3:
		var scroll: ScrollContainer = keep_scroll("growing", list)
		scroll.custom_minimum_size.y = 260
		column.add_child(scroll)
	else:
		column.add_child(list)
	var preview: Label = UiKit.paragraph("", "NumberLabel")
	column.add_child(preview)
	count_down(young.grows_at, func(left: int) -> void:
		preview.text = I18n.t("ui.bag.preview_growth", {"name": young.display_name(I18n.locale), "t": I18n.duration(young.catalyst_cut), "left": I18n.duration(maxi(0, left - young.catalyst_cut))}))
	column.add_child(dialog_actions(I18n.t("ui.bag.use"), Session.send.bind(BagRules.USE, item.id, BagRules.growth_payload(young))))


func _set_young(id: String) -> void:
	_young = id
	render()


static func _job_name(job: JobState) -> String:
	return I18n.t("ui.bld.title", {"name": I18n.name_of(job.building_name), "n": str(maxi(1, job.target_level))})


func _set_job(id: String) -> void:
	_job = id
	render()


func _set_quantity(value: int) -> void:
	_quantity = value
	render()


func _set_tab(tab: String) -> void:
	_tab = tab
	_in_scrolls = false
	_picked = ""
	render()


func _show_scrolls(on: bool) -> void:
	_in_scrolls = on
	_picked = ""
	render()


func _pick(id: String) -> void:
	_picked = id
	render()

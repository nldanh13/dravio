class_name DragonListScreen
extends GameWindow
## Đàn rồng: trên đảo, tất cả, Khu bảo tồn. Chạm một rồng để mở hồ sơ.
## Nút Tìm & lọc mở hộp chọn; bộ lọc giữ tới khi tắt game, cách xếp thì nhớ luôn trên máy. Tham số tùy chọn: `species` chỉ hiện một loài.

const TABS: Array[String] = ["active", "all", "preserved", "favorite"]
## Số thẻ dựng mỗi lượt: đàn có thể tới 1.000 con.
const PAGE: int = 50

static var _filter: HerdRules.Filter = HerdRules.Filter.new()

var _tab: String = "active"
var _shown: int = PAGE


## UX10 §6. Nhả ô chân dung đã cuộn xa để các hàng sau vẫn có ảnh riêng.
class PortraitGrid extends GridContainer:
	var _dragons: Array[DragonState] = []
	var _faces: Array[TextureRect] = []
	var _first: int = 0
	var _end: int = 0
	var _buffer: int
	var _scrolling: bool = false

	func picture(dragon: DragonState) -> Control:
		var face := UiKit.image(Art.species(dragon.species_id), 84)
		_dragons.append(dragon)
		_faces.append(face)
		return UiKit.framed(face, dragon.rarity, 100)

	func _ready() -> void:
		if DisplayServer.get_name() == "headless":
			return
		_buffer = 1 if PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW else 2
		# Chờ GridContainer xếp xong, kể cả khi khôi phục vị trí cuộn sau khi đổi bộ lọc.
		sort_children.connect(_refresh, CONNECT_DEFERRED)
		item_rect_changed.connect(_refresh, CONNECT_DEFERRED)
		visibility_changed.connect(_refresh, CONNECT_DEFERRED)
		var list := get_parent_control() as ScrollContainer
		list.resized.connect(_refresh, CONNECT_DEFERRED)
		list.scroll_started.connect(_on_scroll.bind(true))
		list.scroll_ended.connect(_on_scroll.bind(false))

	func _on_scroll(moving: bool) -> void:
		_scrolling = moving
		Portraits.wait_for_scroll()

	## Tìm hàng theo vị trí thật vì mỗi hàng có thể cao khác nhau khi tăng cỡ chữ.
	## Ở mép trên tìm hàng đầu còn lộ, ở mép dưới tìm hàng đầu nằm hẳn bên ngoài.
	func _row_at(y: float, bottom: bool = false) -> int:
		var low := 0
		var high := ceili(float(_faces.size()) / columns)
		while low < high:
			var mid := (low + high) >> 1
			var cell := get_child(mid * columns) as Control
			var before := cell.position.y < y if bottom else cell.get_rect().end.y <= y
			if before:
				low = mid + 1
			else:
				high = mid
		return low

	func _refresh() -> void:
		if not is_inside_tree():
			return
		if _scrolling:
			Portraits.wait_for_scroll()
		var first := 0
		var end := 0
		if is_visible_in_tree() and size.y > 0:
			var top := -position.y
			first = maxi(0, _row_at(top) - _buffer) * columns
			end = mini(_faces.size(), (_row_at(top + get_parent_control().size.y, true) + _buffer) * columns)
		if first == _first and end == _end:
			return
		for i in range(_first, _end):
			if i < first or i >= end:
				Portraits.set_in_range(_dragons[i], _faces[i], false)
		for i in range(first, end):
			if i < _first or i >= _end:
				Portraits.set_in_range(_dragons[i], _faces[i], true)
		_first = first
		_end = end


func _init() -> void:
	super("ui.hud.main.dragons")


func _ready() -> void:
	_filter.sort = Settings.herd_sort
	if args.has("species"):
		_tab = "all"
	super()
	add_child(KeyboardLift.new())


func _title_text() -> String:
	return I18n.name_of(Catalog.p1().species(args["species"] as String).name) if args.has("species") else super()


func _spends() -> Array[String]:
	return ["food"]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if _tab == "favorite" and state.favorites.is_empty():
		_tab = "all"
	if not args.has("species"):
		body.add_child(_head(state))
	var filtering: bool = _filter.count() > 0 and not args.has("species")
	var dragons: Array[DragonState] = _herd(state)
	if filtering and not dragons.is_empty():
		body.add_child(_filter_line())
	elif _tab == "active" and not args.has("species") and HerdShow.can_choose(state):
		body.add_child(_show_line(state))
	if args.has("species"):
		dragons = dragons.filter(func(dragon: DragonState) -> bool: return dragon.species_id == args["species"])
	else:
		dragons = HerdRules.view(dragons, _filter)
	var ids: PackedStringArray = []
	for dragon: DragonState in dragons:
		ids.append(dragon.id)
	var grid := PortraitGrid.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	for dragon: DragonState in dragons.slice(0, _shown):
		grid.add_child(_card(dragon, state, ids, grid.picture(dragon)))
	if grid.get_child_count() == 0:
		grid.free()
		if filtering and not _herd(state).is_empty():
			body.add_child(UiKit.empty(UiKit.image(Art.hud("dragons"), 130), I18n.t("ui.dlist.none")))
			return
		body.add_child(UiKit.empty(UiKit.image(Art.hud("dragons"), 130), I18n.t("ui.dlist.empty_preserved" if _tab == "preserved" else "ui.godot.empty_dragons")))
		return
	if dragons.size() > _shown:
		grid.add_child(_more_cell(dragons.size() - _shown))
	elif _tab == "active" and not args.has("species") and not filtering:
		var room: int = state.active_cap - state.dragons.size()
		if room > 0:
			grid.add_child(_vacant(room))
	body.add_child(keep_scroll("dragons_" + _tab, grid))


func _herd(state: IslandState) -> Array[DragonState]:
	if _tab == "favorite":
		return RosterRules.favorites(state)
	var dragons: Array[DragonState] = []
	if _tab != "preserved":
		dragons.append_array(state.dragons)
	if _tab != "active":
		dragons.append_array(state.preserved)
	return dragons


## Nhắc là danh sách đang thiếu bớt, và cách bỏ.
func _filter_line() -> Control:
	var line: HBoxContainer = UiKit.row()
	var count: int = HerdRules.view(_herd(Session.state), _filter).size()
	var text: Label = UiKit.trimmed(UiKit.label(I18n.t("ui.dlist.matched", {"n": str(count), "all": str(_herd(Session.state).size())}), "NumberLabel"), 150)
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(text)
	line.add_child(UiKit.button(I18n.t("ui.dlist.clear"), _clear_filter))
	return line


## Bao nhiêu con đang hiện trên đảo, và lối vào màn chọn.
func _show_line(state: IslandState) -> Control:
	var line: HBoxContainer = UiKit.row()
	line.add_child(UiKit.paragraph(I18n.t("ui.show.count", {"n": str(HerdShow.shown(state).size()), "all": str(state.dragons.size())}), "SoftLabel"))
	line.add_child(UiKit.button(I18n.t("ui.show.open"), Router.open.bind("herd_show")))
	return line


func _more_cell(left: int) -> Control:
	var cell: Button = UiKit.button(I18n.t("ui.dlist.more", {"n": str(left)}), func() -> void:
		_shown += PAGE
		render())
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return cell


func _head(state: IslandState) -> Control:
	var captions: PackedStringArray = [
		I18n.t("ui.dlist.tab.active", {"n": str(state.dragons.size()), "cap": str(state.active_cap)}),
		I18n.t("ui.dlist.tab.all", {"n": str(state.owned_count()), "cap": str(HatchRules.owned_cap(state.account.hq_level))}),
		I18n.t("ui.dlist.tab.preserved", {"n": str(state.preserved.size())}),
	]
	var line: HBoxContainer = UiKit.tabs(TABS.slice(0, captions.size()), captions, _tab, _set_tab)
	for tab: Button in line.get_children():
		UiKit.flexible(tab, 130)
	if not state.favorites.is_empty():
		var starred: Button = UiKit.tab("★ %d" % state.favorites.size(), _tab == "favorite", _set_tab.bind("favorite"), 84)
		starred.accessibility_name = I18n.t("ui.favorite.tab", {"n": str(state.favorites.size())})
		line.add_child(starred)
	if state.owned_count() > 1:
		line.add_child(UiKit.glyph_button("search", "ui.dlist.find", open_dialog.bind(_draw_filter)))
	var food: int = 0
	for dragon: DragonState in state.dragons:
		if dragon.satiety < TodoRules.HUNGRY and not FeedRules.reserved(dragon):
			food += dragon.feed_cost()
	if food > 0 and _tab != "preserved":
		var empty: bool = state.balance("food") < 1
		var caption: String = I18n.t("ui.reason.no_food") if empty else I18n.t("ui.dlist.feed_all", {"food": I18n.number(food)})
		var feed: Button = UiKit.button(caption, Session.send.bind(TodoRules.FEED_ALL, "", ""))
		feed.disabled = empty
		line.add_child(feed)
	elif _tab != "preserved":
		var auto: Button = UiKit.button(I18n.t("ui.feed.open_on" if state.feed_enabled else "ui.feed.open_off"), Router.open.bind("auto_feed"))
		line.add_child(UiKit.flexible(auto, 200))
	return line


func _card(dragon: DragonState, state: IslandState, ids: PackedStringArray, picture: Control) -> Control:
	var content: HBoxContainer = UiKit.row(16)
	if state.favorites.has(dragon.id):
		var star: Glyph = Glyph.new("star", Palette.HONEY, 34)
		star.position = Vector2(-4, -4)
		picture.add_child(star)
	content.add_child(picture)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	var title: Label = UiKit.label(dragon.display_name(I18n.locale), "HeadingLabel")
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	info.add_child(title)
	# Tên dài được cả bề ngang; nút Cho ăn chỉ đứng cạnh hai dòng dưới.
	var below: HBoxContainer = UiKit.row(16)
	info.add_child(below)
	var facts: VBoxContainer = UiKit.column(6)
	facts.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	facts.alignment = BoxContainer.ALIGNMENT_CENTER
	below.add_child(facts)
	var active: bool = state.dragon(dragon.id) != null
	var badge: String = HerdRules.badge(dragon) if active else ""
	var traits: HBoxContainer = UiKit.row(8)
	traits.add_child(UiKit.image(Art.element(dragon.element), 28))
	var stage: Label = UiKit.label("%s · %s" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.t(badge if not badge.is_empty() else dragon.age_key())], "SoftLabel")
	UiKit.sized(stage, 20)
	stage.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	stage.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	traits.add_child(stage)
	facts.add_child(traits)
	facts.add_child(BottomCard.satiety_bar(dragon) if active else UiKit.label(I18n.t("ui.dlist.chip.preserved"), "SoftLabel") as Control)
	content.add_child(info)
	if active and dragon.satiety < 100 and not FeedRules.reserved(dragon):
		var feed: Button = BottomCard.feed_button(state, dragon, true)
		feed.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		below.add_child(UiKit.flexible(feed, 166 if feed.disabled else 128))
		feed.size_flags_horizontal = Control.SIZE_FILL
	var card: Button = UiKit.cell(content, Router.open.bind("dragon", {"id": dragon.id, "herd": ids}))
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	card.accessibility_name = dragon.display_name(I18n.locale) if not state.favorites.has(dragon.id) else "%s, %s" % [dragon.display_name(I18n.locale), I18n.t("ui.favorite.name")]
	return card


## Các chỗ còn trống trong đàn gộp thành một ô, chạm để đi ấp trứng.
static func _vacant(room: int) -> Control:
	var content: HBoxContainer = UiKit.row(16)
	content.custom_minimum_size.y = 100
	content.alignment = BoxContainer.ALIGNMENT_CENTER
	content.add_child(Glyph.new("egg", Palette.PLANK, 64))
	content.add_child(UiKit.label(I18n.t("ui.btn.hatch"), "NumberLabel"))
	content.add_child(UiKit.label("×%d" % room, "SoftLabel"))
	var card: Button = UiKit.cell(content, Router.open.bind("hatch"))
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	card.accessibility_name = I18n.t("ui.btn.hatch")
	return card


func _set_tab(tab: String) -> void:
	_tab = tab
	_shown = PAGE
	render()


# ── Tìm và lọc ──────────────────────────────────────────────────────────────

func _draw_filter(column: VBoxContainer) -> void:
	column.custom_minimum_size.x = 820
	var field: LineEdit = LineEdit.new()
	field.text = _filter.query
	field.placeholder_text = I18n.t("ui.dlist.search.hint")
	field.max_length = 40
	field.clear_button_enabled = true
	field.custom_minimum_size.y = 64
	column.add_child(field)
	var groups: VBoxContainer = UiKit.column(10)
	groups.add_child(_group("ui.dlist.sort", HerdRules.SORTS, "ui.dlist.sort.", [_filter.sort], func(id: String) -> void:
		_filter.sort = id
		Settings.herd_sort = id
		Settings.save()))
	var elements: Array[String] = []
	for dragon: DragonState in _herd(Session.state):
		if not elements.has(dragon.element):
			elements.append(dragon.element)
	elements.sort()
	if elements.size() > 1 or not _filter.elements.is_empty():
		groups.add_child(_group("ui.gene.elements", elements, "element.", _filter.elements, _flip.bind(_filter.elements)))
	groups.add_child(_group("ui.dlist.state", HerdRules.STATES, "ui.dlist.state.", _filter.states, _flip.bind(_filter.states)))
	groups.add_child(_group("ui.dlist.age", HerdRules.AGES, "", _filter.ages, _flip.bind(_filter.ages)))
	var scroll: ScrollContainer = keep_scroll("filter", groups)
	scroll.custom_minimum_size.y = 400
	column.add_child(scroll)
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	var clear: Button = UiKit.button(I18n.t("ui.dlist.clear"), _clear_filter)
	line.add_child(clear)
	var show_all: Button = UiKit.button("", close_dialog, "PrimaryButton")
	line.add_child(show_all)
	column.add_child(line)
	var count: Callable = func() -> void:
		clear.disabled = _filter.count() == 0
		show_all.text = I18n.t("ui.dlist.show", {"n": str(HerdRules.view(_herd(Session.state), _filter).size())})
	field.text_changed.connect(func(text: String) -> void:
		_filter.query = text
		count.call())
	field.text_submitted.connect(func(_text: String) -> void: close_dialog())
	count.call()


func _group(title: String, ids: Array[String], prefix: String, chosen: Array[String], pick: Callable) -> Control:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t(title), "NumberLabel"))
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 10)
	flow.add_theme_constant_override("v_separation", 10)
	for id: String in ids:
		flow.add_child(UiKit.tab(I18n.t(prefix + id), chosen.has(id), func() -> void:
			pick.call(id)
			_shown = PAGE
			render(), 110))
	column.add_child(flow)
	return column


static func _flip(id: String, list: Array[String]) -> void:
	if list.has(id):
		list.erase(id)
	else:
		list.append(id)


func _clear_filter() -> void:
	_filter.clear()
	render()


## Danh sách phía sau hộp phải theo kịp chữ vừa gõ.
func close_dialog() -> bool:
	var closed: bool = super()
	if closed:
		render()
	return closed

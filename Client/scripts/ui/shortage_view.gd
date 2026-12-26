class_name ShortageView
extends RefCounted
## Thẻ thiếu tài nguyên (C-16): thiếu bao nhiêu, bao lâu thì đủ, kiếm ở đâu. Không bao giờ mời mua.

const SOURCES_SHOWN: int = 3
## Danh sách cao nhất bằng chừng này phần màn hình rồi mới cuộn, để tiêu đề và nút đóng luôn thấy được.
const LIST_SHARE: float = 0.56


## Nút thay cho nút chính đang khóa vì thiếu. Trong cửa sổ thì mở hộp thoại tại chỗ, để đóng xong còn nguyên chỗ đang xem.
static func button(cost: Dictionary[String, int], window: GameWindow = null, items: Dictionary[String, int] = {}) -> Button:
	var caption: String = I18n.t("ui.short.open")
	if window != null:
		return UiKit.button(caption, window.open_dialog.bind(draw.bind(cost, items, window.close_dialog)))
	return UiKit.button(caption, Router.open.bind("shortage", {"cost": cost}))


## [param close] rỗng khi khung chứa đã có nút đóng riêng.
static func draw(column: VBoxContainer, cost: Dictionary[String, int], items: Dictionary[String, int], close: Callable) -> void:
	var state: IslandState = Session.state
	if close.is_valid():
		column.add_child(UiKit.label(I18n.t("ui.short.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var gaps: Array[ShortageRules.Gap] = ShortageRules.gaps(cost, state, Session.server_now())
	var ready: bool = false
	var list: VBoxContainer = UiKit.column(16)
	column.add_child(_scrolling(list))
	for gap: ShortageRules.Gap in gaps:
		ready = ready or gap.ready > 0
		list.add_child(_resource(gap, state))
	var enough: bool = gaps.is_empty()
	for id: String in items:
		if state.item_count(id) < items[id]:
			enough = false
			list.add_child(_item(Catalog.p1().item(id), items[id] - state.item_count(id), state))
	if enough:
		column.add_child(UiKit.centred(I18n.t("ui.short.enough"), "NumberLabel"))
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	if close.is_valid():
		line.add_child(UiKit.button(I18n.t("ui.btn.close"), close, "PrimaryButton" if not ready else ""))
	if ready:
		line.add_child(UiKit.button(I18n.t("ui.todo.harvest_all"), Session.send.bind(TodoRules.HARVEST_ALL, "", ""), "PrimaryButton"))
	if line.get_child_count() > 0:
		column.add_child(line)
	else:
		line.free()


## Cỡ chữ lớn thì cả hộp đã cuộn ([FitScroll]) nên danh sách không cuộn riêng.
static func _scrolling(list: VBoxContainer) -> Control:
	if Settings.is_large_text():
		return list
	var scroll: ScrollContainer = ScrollContainer.new()
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = 12
	scroll.scroll_hint_mode = ScrollContainer.SCROLL_HINT_MODE_ALL
	list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(list)
	var fit: Callable = func() -> void:
		if scroll.is_inside_tree():
			scroll.custom_minimum_size.y = minf(list.get_combined_minimum_size().y, scroll.get_viewport_rect().size.y * LIST_SHARE)
	list.minimum_size_changed.connect(fit)
	scroll.ready.connect(func() -> void:
		UiKit.pass_drags(list)
		fit.call())
	return scroll


static func _resource(gap: ShortageRules.Gap, state: IslandState) -> Control:
	var card: VBoxContainer = _head(UiKit.image(Art.resource_icon(gap.id), 44), I18n.t("res." + gap.id), gap.amount, _when(gap))
	var build: Catalog.Building = ShortageRules.to_build(gap.id, state)
	if build != null:
		_source(card, I18n.t("ui.short.build", {"name": I18n.name_of(build.name)}), "build")
	var tab: String = ShortageRules.quest_tab(gap.id, state)
	if not tab.is_empty():
		_source(card, I18n.t("ui.short.quest"), "quests", {"tab": tab})
	var stage: PveCatalog.Stage = ShortageRules.stage(gap.id, state, Session.server_now())
	if stage != null:
		_source(card, I18n.t("ui.short.pve", {"stage": stage.title()}), "pve", {"stage": stage.number})
	var site: WorldCatalog.Poi = ExpeditionRules.site_for(gap.id, state, Session.server_now())
	if site != null and not ExpeditionRules.ready_dragons(state, Session.server_now()).is_empty():
		_source(card, I18n.t("ui.short.site", {"place": ExpeditionRules.name_of(site, state)}), "world", {"poi": site.id})
	return UiKit.panel("CardPanel", card)


## Một câu cho biết phải chờ bao lâu, rỗng khi đảo không làm ra thứ này.
static func _when(gap: ShortageRules.Gap) -> String:
	var seconds: int = gap.seconds()
	if seconds < 0:
		return ""
	if seconds == 0:
		return I18n.t("ui.short.collect", {"n": I18n.number(gap.ready)})
	var key: String = "ui.short.wait_after" if gap.ready > 0 else "ui.short.wait"
	return I18n.t(key, {"n": I18n.number(gap.ready), "t": I18n.countdown(maxi(60, seconds))})


static func _item(item: Catalog.Item, amount: int, state: IslandState) -> Control:
	var card: VBoxContainer = _head(UiKit.item(item, 44), I18n.name_of(item.name), amount, "")
	for source: Catalog.ItemSource in BagRules.sources(item, state).slice(0, SOURCES_SHOWN):
		card.add_child(BagScreen.source_row(source, item, state))
	return UiKit.panel("CardPanel", card)


static func _head(picture: Control, title: String, amount: int, note: String) -> VBoxContainer:
	var card: VBoxContainer = UiKit.column(8)
	var line: HBoxContainer = UiKit.row(12)
	line.add_child(picture)
	var words: String = I18n.t("ui.bld.short", {"what": "%s %s" % [I18n.number(amount), title.to_lower()]})
	if note.is_empty():
		line.add_child(UiKit.paragraph(words, "NumberLabel", 200))
	else:
		line.add_child(UiKit.caption(words, UiKit.paragraph(note, "SoftLabel", 200)))
	card.add_child(line)
	return card


static func _source(card: VBoxContainer, text: String, screen: String, args: Dictionary = {}) -> void:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.paragraph(text, "SoftLabel", 100))
	line.add_child(UiKit.button(I18n.t("ui.quest.go"), Router.open.bind(screen, args)))
	card.add_child(line)

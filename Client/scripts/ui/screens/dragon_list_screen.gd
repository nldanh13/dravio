class_name DragonListScreen
extends GameWindow
## Đàn rồng: trên đảo, tất cả, Khu bảo tồn. Chạm một rồng để mở hồ sơ. Tham số tùy chọn: `species` chỉ hiện một loài.

const TABS: Array[String] = ["active", "all", "preserved"]

var _tab: String = "active"


func _init() -> void:
	super("ui.hud.main.dragons")


func _ready() -> void:
	if args.has("species"):
		_tab = "all"
	super()


func _title_text() -> String:
	return I18n.name_of(Catalog.p1().species(args["species"] as String).name) if args.has("species") else super()


func _spends() -> Array[String]:
	return ["food"]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if not args.has("species"):
		body.add_child(_head(state))
	var dragons: Array[DragonState] = []
	if _tab != "preserved":
		dragons.append_array(state.dragons)
	if _tab != "active":
		dragons.append_array(state.preserved)
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	for dragon: DragonState in dragons:
		if not args.has("species") or dragon.species_id == args["species"]:
			grid.add_child(_card(dragon, state))
	if grid.get_child_count() == 0:
		grid.free()
		body.add_child(UiKit.empty(UiKit.image(Art.hud("dragons"), 130), I18n.t("ui.dlist.empty_preserved" if _tab == "preserved" else "ui.godot.empty_dragons")))
		return
	if _tab == "active" and not args.has("species"):
		var room: int = state.active_cap - state.dragons.size()
		if room > 0:
			grid.add_child(_vacant(room))
	body.add_child(keep_scroll("dragons_" + _tab, grid))


func _head(state: IslandState) -> Control:
	var captions: PackedStringArray = [
		I18n.t("ui.dlist.tab.active", {"n": str(state.dragons.size()), "cap": str(state.active_cap)}),
		I18n.t("ui.dlist.tab.all", {"n": str(state.owned_count()), "cap": str(HatchRules.owned_cap(state.account.hq_level))}),
		I18n.t("ui.dlist.tab.preserved", {"n": str(state.preserved.size())}),
	]
	var line: HBoxContainer = UiKit.tabs(TABS, captions, _tab, _set_tab, 180)
	line.add_child(UiKit.spacer())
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


func _card(dragon: DragonState, state: IslandState) -> Control:
	var content: HBoxContainer = UiKit.row(16)
	content.add_child(UiKit.dragon(dragon, 100))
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
	var traits: HBoxContainer = UiKit.row(8)
	traits.add_child(UiKit.image(Art.element(dragon.element), 28))
	var stage: Label = UiKit.label("%s · %s" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.t("ui.world.away" if ExpeditionRules.is_away(dragon) else "ui.badge.evolving" if dragon.evolving else dragon.age_key())], "SoftLabel")
	UiKit.sized(stage, 20)
	stage.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	stage.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	traits.add_child(stage)
	facts.add_child(traits)
	var active: bool = state.dragon(dragon.id) != null
	facts.add_child(BottomCard.satiety_bar(dragon) if active else UiKit.label(I18n.t("ui.dlist.chip.preserved"), "SoftLabel") as Control)
	content.add_child(info)
	if active and dragon.satiety < 100 and not FeedRules.reserved(dragon):
		var feed: Button = BottomCard.feed_button(state, dragon, true)
		feed.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		below.add_child(UiKit.flexible(feed, 166 if feed.disabled else 128))
		feed.size_flags_horizontal = Control.SIZE_FILL
	var card: Button = UiKit.cell(content, Router.open.bind("dragon", {"id": dragon.id}))
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	card.accessibility_name = dragon.display_name(I18n.locale)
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
	render()

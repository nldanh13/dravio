class_name ScrollScreen
extends GameWindow
## Nơi nhận cuộn kỹ năng: quà của màn đã thắng và một cuộn tự chọn mỗi tuần. Bên trái chọn cuộn, bên phải nói nó làm gì.

const COLUMNS: int = 4

var _filter: String = "all"
var _picked: String = ""


func _init() -> void:
	super("ui.scroll.title")


## Nút mở màn này cho các màn khác; null khi máy chủ không phát cuộn.
static func entry(state: IslandState) -> Button:
	if not ScrollRules.is_open(state):
		return null
	var count: int = ScrollRules.waiting_count(state)
	return UiKit.button(I18n.t("ui.scroll.open") + (" (%d)" % count if count > 0 else ""), Router.open.bind("scroll"))


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var shown: Array[Catalog.Skill] = ScrollRules.ordered(_filter, state)
	if not shown.has(Catalog.p1().skill(_picked)):
		_picked = shown[0].id
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(left, 62))
	var filters: HBoxContainer = UiKit.row(8)
	for id: String in ScrollRules.FILTERS:
		var tab: Button = UiKit.tab(I18n.t("ui.scroll.filter." + id), id == _filter, _set_filter.bind(id), 0)
		tab.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		filters.add_child(UiKit.flexible(tab, 110))
	left.add_child(filters)
	left.add_child(_weekly(state))
	var grid: GridContainer = GridContainer.new()
	grid.columns = COLUMNS
	grid.add_theme_constant_override("h_separation", 10)
	grid.add_theme_constant_override("v_separation", 10)
	for skill: Catalog.Skill in shown:
		grid.add_child(_cell(skill, state))
	left.add_child(keep_scroll("scrolls_" + _filter, grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 38))
	_detail(right, Catalog.p1().skill(_picked), state)


static func _weekly(state: IslandState) -> Control:
	var most: String = str(ScrollRules.weekly_wins())
	var note: String = I18n.t("ui.scroll.weekly_progress", {"n": str(ScrollRules.wins(state)), "m": most})
	if ScrollRules.is_chosen(state):
		note = I18n.t("ui.scroll.weekly_done")
	elif ScrollRules.can_choose(state):
		note = I18n.t("ui.scroll.weekly_ready", {"m": most})
	return UiKit.panel("ReadyPanel" if ScrollRules.can_choose(state) else "CardPanel",
		UiKit.caption(I18n.t("ui.scroll.weekly"), UiKit.trimmed(UiKit.label(note, "SoftLabel"))))


func _cell(skill: Catalog.Skill, state: IslandState) -> Control:
	var scroll: Catalog.Item = Catalog.p1().item(skill.scroll)
	var status: ScrollRules.Status = ScrollRules.status(skill, state)
	var note: String = "×%d" % state.item_count(scroll.id)
	if status == ScrollRules.Status.GIFT:
		note = I18n.t("ui.scroll.gift")
	elif status == ScrollRules.Status.LOCKED:
		note = I18n.t("ui.scroll.stage", {"n": str(ScrollRules.stage_of(skill))})
	var content: VBoxContainer = UiKit.column(2)
	var picture: Control = UiKit.item(scroll, 56)
	if status == ScrollRules.Status.LOCKED:
		picture.modulate.a = 0.45
	content.add_child(picture)
	content.add_child(UiKit.small_caption(I18n.name_of(skill.name)))
	content.add_child(UiKit.label(note, "SoftLabel" if status == ScrollRules.Status.LOCKED else "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var node: Button = UiKit.cell(content, _pick.bind(skill.id), skill.id == _picked, 5)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.accessibility_name = "%s, %s" % [I18n.name_of(skill.name), note]
	return node


func _detail(side: VBoxContainer, skill: Catalog.Skill, state: IslandState) -> void:
	var scroll: Catalog.Item = Catalog.p1().item(skill.scroll)
	var stage: Dictionary[String, String] = {"n": str(ScrollRules.stage_of(skill))}
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.item(scroll, 88))
	info.add_child(UiKit.centred(I18n.name_of(skill.name), "HeadingLabel"))
	info.add_child(UiKit.centred(I18n.t("ui.bag.owned", {"n": str(state.item_count(scroll.id))}), "SoftLabel"))
	info.add_child(UiKit.paragraph(I18n.name_of(skill.description), "SoftLabel"))
	for level: int in [1, SkillRules.max_level()] as Array[int]:
		info.add_child(UiKit.fact(I18n.t("ui.skills.next", {"n": str(level)}), DragonSkillsTab.effect_text(skill, level)))
	if SkillRules.NOT_APPLIED.has(skill.effect):
		info.add_child(UiKit.paragraph(I18n.t("ui.skills.not_applied"), "ErrorLabel"))
	side.add_child(keep_scroll("skill", info))
	match ScrollRules.status(skill, state):
		ScrollRules.Status.LOCKED:
			side.add_child(UiKit.centred(I18n.t("ui.scroll.locked", stage), "ErrorLabel"))
		ScrollRules.Status.GIFT:
			side.add_child(UiKit.centred(I18n.t("ui.scroll.gift_waiting", stage), "SoftLabel"))
			var claim: Button = UiKit.button(I18n.t("ui.scroll.claim"), Session.send.bind(ScrollRules.GIFT, ScrollRules.gift_id(skill)), "PrimaryButton")
			claim.disabled = Session.is_busy()
			side.add_child(claim)
		ScrollRules.Status.OPEN:
			var choose: Button = UiKit.button(I18n.t("ui.scroll.choose"), _ask.bind(skill), "PrimaryButton")
			choose.disabled = not ScrollRules.can_choose(state)
			side.add_child(UiKit.flexible(choose))


func _ask(skill: Catalog.Skill) -> void:
	confirm(I18n.t("ui.scroll.weekly"), func(column: VBoxContainer) -> void:
		column.add_child(UiKit.paragraph(I18n.t("ui.scroll.choose_ask", {"name": I18n.name_of(skill.name)}), "NumberLabel")),
		I18n.t("ui.scroll.choose"), Session.send.bind(ScrollRules.CHOOSE, skill.scroll))


func _pick(id: String) -> void:
	_picked = id
	render()


func _set_filter(id: String) -> void:
	_filter = id
	_picked = ""
	render()

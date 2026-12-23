class_name QuestScreen
extends GameWindow

const TABS: Array[String] = ["main", "daily", "weekly"]

var _tab: String = "main"


func _init() -> void:
	super("ui.quest.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var tabs: HBoxContainer = UiKit.row()
	for tab: String in TABS:
		var button: Button = UiKit.button(I18n.t("ui.quest.tab." + tab), _select.bind(tab), "TabButton")
		button.toggle_mode = true
		button.set_pressed_no_signal(tab == _tab)
		button.custom_minimum_size.x = 170
		tabs.add_child(button)
	body.add_child(tabs)
	var list: VBoxContainer = UiKit.column()
	var quests: Array[Catalog.Quest] = QuestRules.visible(_tab, state)
	if quests.is_empty():
		list.add_child(UiKit.label(I18n.t("ui.quest.empty"), "SoftLabel"))
	for quest: Catalog.Quest in quests:
		list.add_child(_row(quest, state))
	body.add_child(UiKit.scroll(list))


func _row(quest: Catalog.Quest, state: IslandState) -> Control:
	var content: HBoxContainer = UiKit.row(20)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.label(Hud.quest_name(quest), "HeadingLabel"))
	info.add_child(UiKit.rewards(quest.rewards))
	content.add_child(info)
	if QuestRules.status(quest, state) == QuestRules.Status.CLAIMABLE:
		content.add_child(UiKit.button(I18n.t("ui.quest.claim"), Session.send.bind(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, state.quests))))
	else:
		var have: int = mini(QuestRules.progress_of(quest, state), quest.threshold)
		var bar: ProgressBar = UiKit.bar(float(have) / quest.threshold, "%s / %s" % [I18n.number(have), I18n.number(quest.threshold)])
		bar.size_flags_horizontal = Control.SIZE_SHRINK_END
		bar.custom_minimum_size.x = 240
		content.add_child(bar)
	return UiKit.panel("CardPanel", content)


func _select(tab: String) -> void:
	_tab = tab
	render()

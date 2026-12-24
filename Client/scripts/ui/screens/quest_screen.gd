class_name QuestScreen
extends GameWindow

const TABS: Array[String] = ["main", "daily", "weekly"]
## Ảnh theo loại việc; việc không có trong bảng dùng ảnh nhiệm vụ.
const ICONS: Dictionary[String, String] = {
	"build_steps": "icon.hud.build", "build_steps_or_pve_win": "icon.hud.build", "hq_level": "icon.hud.build",
	"collect_gold": "icon.res.gold", "collect_food": "icon.res.food", "collect_wood": "icon.res.wood", "collect_stone": "icon.res.stone",
	"collect_any": "icon.res.gold", "feed_food": "icon.res.food", "pve_first_wins": "icon.hud.pve",
	"hatch_eggs": "icon.hud.dragons", "breed_eggs": "icon.hud.dragons", "visit_dragon_profile": "icon.hud.dragons",
}

var _tab: String = "main"


func _init() -> void:
	super("ui.quest.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var captions: PackedStringArray = []
	for tab: String in TABS:
		captions.append(I18n.t("ui.quest.tab." + tab))
	body.add_child(UiKit.tabs(TABS, captions, _tab, _select, 170))
	var list: VBoxContainer = UiKit.column()
	var quests: Array[Catalog.Quest] = QuestRules.visible(_tab, state)
	if quests.is_empty():
		list.free()
		body.add_child(UiKit.empty(UiKit.image(Art.hud("quest"), 130), I18n.t("ui.quest.empty")))
		return
	for i: int in quests.size():
		list.add_child(_row(quests[i], state, i == 0))
	body.add_child(keep_scroll("quests_" + _tab, list))


## Việc nhận được nằm trên cùng; chỉ cái đầu tiên có nút vàng.
func _row(quest: Catalog.Quest, state: IslandState, first: bool) -> Control:
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.texture(ICONS.get(quest.event, "icon.hud.quest") as String), 64))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var title: Label = UiKit.label(Hud.quest_name(quest), "HeadingLabel")
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	info.add_child(title)
	info.add_child(UiKit.rewards(quest.rewards))
	content.add_child(info)
	var ready: bool = QuestRules.status(quest, state) == QuestRules.Status.CLAIMABLE
	if ready:
		var claim: Button = UiKit.button(I18n.t("ui.quest.claim"), Session.send.bind(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, state.quests)), "PrimaryButton" if first else "")
		claim.custom_minimum_size.x = 170
		claim.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(claim)
	else:
		var have: int = mini(QuestRules.progress_of(quest, state), quest.threshold)
		var bar: ProgressBar = UiKit.bar(float(have) / quest.threshold, "%s / %s" % [I18n.number(have), I18n.number(quest.threshold)])
		bar.size_flags_horizontal = Control.SIZE_SHRINK_END
		bar.custom_minimum_size.x = 240
		content.add_child(bar)
	return UiKit.panel("ReadyPanel" if ready else "CardPanel", content)


func _select(tab: String) -> void:
	_tab = tab
	render()

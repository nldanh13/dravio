class_name QuestScreen
extends GameWindow
## Mục tiêu của người chơi ở một chỗ: việc làm được ngay, rồi nhiệm vụ chính, ngày và tuần.

## Mở thẻ của một công trình trên đảo.
signal building_wanted(id: String)

const TODO: String = "todo"
const TABS: Array[String] = [TODO, "main", "daily", "weekly"]
## Ảnh theo loại việc; việc không có trong bảng dùng ảnh nhiệm vụ.
const ICONS: Dictionary[String, String] = {
	"build_steps": "icon.hud.build", "build_steps_or_pve_win": "icon.hud.build", "hq_level": "icon.hud.build",
	"collect_gold": "icon.res.gold", "collect_food": "icon.res.food", "collect_wood": "icon.res.wood", "collect_stone": "icon.res.stone",
	"collect_any": "icon.res.gold", "feed_food": "icon.res.food", "pve_first_wins": "icon.hud.pve",
	"hatch_eggs": "icon.hud.dragons", "breed_eggs": "icon.hud.dragons", "visit_dragon_profile": "icon.hud.dragons",
}
const TODO_ICONS: Dictionary[TodoRules.Kind, String] = {
	TodoRules.Kind.STORM: "icon.element.ice", TodoRules.Kind.BATTLE: "icon.hud.pve", TodoRules.Kind.HARVEST: "icon.res.gold", TodoRules.Kind.FEED: "icon.res.food", TodoRules.Kind.HATCH_READY: "icon.hud.dragons",
	TodoRules.Kind.EVOLVED: "icon.hud.dragons", TodoRules.Kind.QUEST: "icon.hud.quest", TodoRules.Kind.STORY: "icon.hud.quest", TodoRules.Kind.ACHIEVEMENT: "icon.hud.codex", TodoRules.Kind.JOURNEY: "icon.hud.quest", TodoRules.Kind.BUILDER: "icon.hud.build", TodoRules.Kind.RESEARCH: "portrait.building.BLD_009", TodoRules.Kind.HATCH: "icon.hud.dragons",
	TodoRules.Kind.PVE: "icon.hud.pve", TodoRules.Kind.EXPEDITION: "icon.hud.world", TodoRules.Kind.MAIL: "icon.hud.mail",
}
## Màn có việc của nhiệm vụ. Việc xây, nâng và thu hoạch dẫn tới công trình, xem [method _go].
const PLACES: Dictionary[String, String] = {
	"build_steps": "build", "build_steps_or_pve_win": "build", "feed_food": "dragons", "visit_dragon_profile": "dragons",
	"hatch_eggs": "hatch", "breed_eggs": "breed",
}

var _tab: String = TODO
## Tab đang được Nhận tất cả, [constant TODO] là mọi tab, rỗng nếu không. Mỗi biên nhận gửi tiếp một cái.
var _claiming: String = ""
## Mã các nhiệm vụ máy chủ đã từ chối trong lượt này.
var _refused: PackedStringArray = []
var _asked: String = ""


func _init() -> void:
	super("ui.quest.title")


func _ready() -> void:
	_tab = args.get("tab", TODO)
	super()
	Session.receipt_received.connect(func(_receipt: CommandReceipt) -> void: _claim_next())
	Session.command_rejected.connect(_on_rejected)


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var head: HBoxContainer = UiKit.row()
	for tab: String in TABS:
		var caption: String = I18n.t("ui.hud.main.todo" if tab == TODO else "ui.quest.tab." + tab)
		var gifts: int = 0 if tab == TODO else QuestRules.claimable(tab, state).size()
		if gifts > 0:
			caption = "%s (%d)" % [caption, gifts]
		head.add_child(UiKit.flexible(UiKit.tab(caption, tab == _tab, _select.bind(tab)), 210 if tab == TODO else 130))
	if state.story_enabled:
		var story: String = I18n.t("ui.quest.tab.story")
		var waiting: int = StoryRules.claimable_count(state)
		head.add_child(UiKit.flexible(UiKit.tab(story if waiting == 0 else "%s (%d)" % [story, waiting], false, Router.open.bind("story")), 190))
	body.add_child(head)
	if _tab == TODO:
		_render_todo(state)
	else:
		_render_quests(state, head)


# ── Việc cần làm ────────────────────────────────────────────────────────────

func _render_todo(state: IslandState) -> void:
	var now: int = Session.server_now()
	var items: Array[TodoRules.Item] = TodoRules.items(state, now)
	var next: int = TodoRules.next_at(state, now)
	if next > 0:
		# Tới giờ thì màn tự dựng lại và việc mới hiện ra.
		count_down(next, func(_left: int) -> void: pass)
	if items.is_empty():
		var text: String = I18n.t("ui.todo.empty", {"time": I18n.clock(next)}) if next > 0 else I18n.t("ui.quest.empty")
		body.add_child(UiKit.empty(UiKit.image(Art.hud("dragons"), 130), text))
		return
	var list: VBoxContainer = UiKit.column()
	for i: int in items.size():
		list.add_child(_todo_row(items[i], state, i == 0))
	body.add_child(keep_scroll(TODO, list))


static func todo_icon(kind: TodoRules.Kind) -> Texture2D:
	return Art.scroll("explore") if kind == TodoRules.Kind.SCROLL else Art.texture(TODO_ICONS[kind])


func _todo_row(item: TodoRules.Item, state: IslandState, first: bool) -> Control:
	var content: HBoxContainer = UiKit.row(18)
	var egg: bool = item.kind == TodoRules.Kind.HATCH_READY or item.kind == TodoRules.Kind.HATCH
	content.add_child(Glyph.new("egg", Palette.PLANK, 64) if egg else UiKit.image(todo_icon(item.kind), 64) as Control)
	var info: VBoxContainer = UiKit.column(2)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	var title := TodoRules.title(item, state)
	if item.kind == TodoRules.Kind.JOURNEY:
		# Mục tiêu có thể nằm ở cuối câu, sau số bước và tên công trình.
		info.add_child(UiKit.paragraph(title, "HeadingLabel"))
	else:
		info.add_child(UiKit.trimmed(UiKit.label(title, "HeadingLabel")))
	if not item.detail.is_empty():
		info.add_child(UiKit.trimmed(UiKit.label(item.detail, "SoftLabel")))
	content.add_child(info)
	if item.kind == TodoRules.Kind.JOURNEY:
		return _journey_row(content, info, state, first)
	var action: Button = UiKit.button(I18n.t(_todo_verb(item)), _do.bind(item), "PrimaryButton" if first else "")
	if item.kind == TodoRules.Kind.FEED and state.balance("food") < 1:
		action.disabled = true
		action.text = I18n.t("ui.reason.no_food")
	if item.kind in [TodoRules.Kind.HARVEST, TodoRules.Kind.FEED, TodoRules.Kind.QUEST]:
		WriteLock.guard(action)
	content.add_child(UiKit.flexible(action, 260 if first else 220))
	action.size_flags_horizontal = Control.SIZE_FILL
	action.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	return UiKit.panel("ReadyPanel" if item.is_urgent() else "CardPanel", content)


## Bước hành trình có thêm phần thưởng; đang dọn cây thì chỉ còn chờ.
func _journey_row(content: HBoxContainer, info: VBoxContainer, state: IslandState, first: bool) -> Control:
	var step: Catalog.JourneyStep = JourneyRules.current(state)
	if step.builder > 0:
		info.add_child(UiKit.label(I18n.t("ui.journey.builder", {"n": str(step.builder)}), "NumberLabel"))
	elif step.rewards.is_empty():
		info.add_child(UiKit.label(I18n.t("ui.journey.egg"), "NumberLabel"))
	else:
		info.add_child(UiKit.rewards(step.rewards))
	if step.event != JourneyRules.STARTER_PATH or JourneyRules.clearing_until(state) == 0:
		var command: String = JourneyRules.starter_action(step, state)
		var verb: String = "ui.quest.go" if command.is_empty() else "ui.journey.pave" if command == JourneyRules.ROAD else "ui.journey.clear"
		var action: Button = UiKit.button(I18n.t(verb), _follow.bind(step), "PrimaryButton" if first else "")
		if not command.is_empty():
			action.disabled = state.balance("gold") < JourneyRules.PRICE
			WriteLock.guard(action)
		content.add_child(UiKit.flexible(action, 260 if first else 220))
		action.size_flags_horizontal = Control.SIZE_FILL
		action.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	return UiKit.panel("CardPanel", content)


func _follow(step: Catalog.JourneyStep) -> void:
	var command: String = JourneyRules.starter_action(step, Session.state)
	if not command.is_empty():
		Session.send(command)
	elif step.event == JourneyRules.SECOND_EGG:
		Router.open("hatch")
	else:
		var building: BuildingState = Session.state.building_of_type(JourneyRules.BUILDINGS.get(step.event, IslandState.HQ))
		if building != null:
			building_wanted.emit(building.id)
		else:
			Router.open("build")


static func _todo_verb(item: TodoRules.Item) -> String:
	match item.kind:
		# Nhận ngay tại đây, không phải tìm từng tab.
		TodoRules.Kind.QUEST: return "ui.quest.claim" if item.count == 1 else "ui.mail.claim_all"
		TodoRules.Kind.BATTLE: return "ui.todo.watch"
		TodoRules.Kind.HARVEST: return "ui.todo.harvest_all"
		TodoRules.Kind.FEED: return "ui.todo.feed_all"
		TodoRules.Kind.HATCH_READY: return "ui.hatch.claim"
		TodoRules.Kind.EVOLVED, TodoRules.Kind.ACHIEVEMENT, TodoRules.Kind.SCROLL: return "ui.btn.open"
		TodoRules.Kind.HATCH: return "ui.hatch.start"
		TodoRules.Kind.MAIL: return "ui.btn.open"
	return "ui.quest.go"


func _do(item: TodoRules.Item) -> void:
	match item.kind:
		TodoRules.Kind.STORM: Router.open("core")
		TodoRules.Kind.BATTLE: BattleScreen.play(BattleWatch.pending(Session.state, Session.server_now()).outcome, true)
		TodoRules.Kind.HARVEST: Session.send(TodoRules.HARVEST_ALL)
		TodoRules.Kind.FEED: Session.send(TodoRules.FEED_ALL)
		TodoRules.Kind.HATCH_READY, TodoRules.Kind.HATCH: Router.open("hatch")
		TodoRules.Kind.EVOLVED: Router.open("dragon", {"id": item.target, "tab": "evo"})
		TodoRules.Kind.QUEST: _claim_all()
		TodoRules.Kind.STORY: Router.open("story")
		TodoRules.Kind.SCROLL: Router.open("scroll")
		TodoRules.Kind.ACHIEVEMENT: Router.open("leader", {"tab": "achievements"})
		TodoRules.Kind.BUILDER: building_wanted.emit(item.target)
		TodoRules.Kind.RESEARCH: Router.open("research")
		TodoRules.Kind.PVE: Router.open("pve")
		TodoRules.Kind.EXPEDITION: Router.open("world", {"poi": item.target})
		TodoRules.Kind.MAIL: Router.open("mail")


# ── Nhiệm vụ ────────────────────────────────────────────────────────────────

func _render_quests(state: IslandState, head: HBoxContainer) -> void:
	var ready: Array[Catalog.Quest] = QuestRules.claimable(_tab, state)
	if ready.size() > 1:
		var all: Button = UiKit.button(I18n.t("ui.quest.claim_all", {"n": str(ready.size())}), _claim_all)
		WriteLock.guard(all)
		head.add_child(UiKit.flexible(all, 180))
	elif _tab != "main":
		var reset: Label = UiKit.label("", "SoftLabel", HORIZONTAL_ALIGNMENT_RIGHT)
		reset.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		head.add_child(UiKit.trimmed(reset, 230))
		count_down(QuestRules.resets_at(_tab, Session.server_now()), func(left: int) -> void:
			reset.text = I18n.t("ui.quest.reset_in", {"t": I18n.countdown(left)}))
	var quests: Array[Catalog.Quest] = QuestRules.visible(_tab, state)
	var milestone: bool = _tab == "main" and state.account.tutorial_done and ProgressRules.next_level(state) > 0
	var done: Array[Catalog.Quest] = QuestRules.claimed(_tab, state)
	if quests.is_empty() and not milestone and (_tab == "main" or done.is_empty()):
		body.add_child(UiKit.empty(UiKit.image(Art.hud("quest"), 130), I18n.t("ui.quest.empty")))
		return
	var list: VBoxContainer = UiKit.column()
	for i: int in quests.size():
		list.add_child(_row(quests[i], state, i == 0))
	if milestone:
		list.add_child(_milestone_row(state))
		list.move_child(list.get_child(-1), ready.size())
	if _tab != "main":
		for quest: Catalog.Quest in done:
			list.add_child(_done_row(quest))
	body.add_child(keep_scroll("quests_" + _tab, list))


## Mốc Nhà chính kế tiếp, đứng ngay sau các nhiệm vụ nhận được.
static func _milestone_row(state: IslandState) -> Control:
	var level: int = ProgressRules.next_level(state)
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.building(IslandState.HQ), 64))
	var info: VBoxContainer = UiKit.column(2)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.progress.next", {"n": str(level)}), "HeadingLabel")))
	info.add_child(UiKit.trimmed(UiKit.label("%s: %s" % [I18n.t("ui.progress.unlocks", {"n": str(level)}), ProgressRules.unlocks(level, state)[0].text], "SoftLabel")))
	content.add_child(info)
	var open: Button = UiKit.flexible(UiKit.button(I18n.t("ui.progress.open"), Router.open.bind("progress")), 180)
	open.size_flags_horizontal = Control.SIZE_FILL
	open.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	content.add_child(open)
	return UiKit.panel("CardPanel", content)


## Việc đã nhận thưởng trong kỳ này, mờ và nằm cuối.
static func _done_row(quest: Catalog.Quest) -> Control:
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.texture(ICONS.get(quest.event, "icon.hud.quest") as String), 48))
	var title: Label = UiKit.trimmed(UiKit.label(Hud.quest_name(quest), "SoftLabel"))
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	content.add_child(title)
	content.add_child(Glyph.new("check", Palette.MOSS, 28))
	content.add_child(UiKit.label(I18n.t("ui.quest.claimed"), "SoftLabel"))
	return UiKit.panel("CardPanel", content)


## Việc nhận được nằm trên cùng; chỉ cái đầu tiên có nút vàng.
func _row(quest: Catalog.Quest, state: IslandState, first: bool) -> Control:
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.texture(ICONS.get(quest.event, "icon.hud.quest") as String), 64))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(Hud.quest_name(quest), "HeadingLabel")))
	info.add_child(UiKit.rewards(quest.rewards))
	content.add_child(info)
	var ready: bool = QuestRules.status(quest, state) == QuestRules.Status.CLAIMABLE
	if ready:
		var claim: Button = WriteLock.guard(UiKit.button(I18n.t("ui.quest.claim"), _claim.bind(quest), "PrimaryButton" if first else ""))
		claim.custom_minimum_size.x = 170
		claim.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(claim)
	else:
		var have: int = mini(QuestRules.progress_of(quest, state), quest.threshold)
		var bar: ProgressBar = UiKit.bar(float(have) / quest.threshold, "%s / %s" % [I18n.number(have), I18n.number(quest.threshold)])
		bar.size_flags_horizontal = Control.SIZE_SHRINK_END
		bar.custom_minimum_size.x = 200
		content.add_child(bar)
		var go: Button = UiKit.flexible(UiKit.button(I18n.t("ui.quest.go"), _go.bind(quest)), 140)
		go.size_flags_horizontal = Control.SIZE_FILL
		go.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		content.add_child(go)
	return UiKit.panel("ReadyPanel" if ready else "CardPanel", content)


## Đưa người chơi tới đúng chỗ làm nhiệm vụ.
func _go(quest: Catalog.Quest) -> void:
	if quest.event.begins_with("daily_"):
		_select("daily")
	else:
		lead_to(quest.event, building_wanted)


## Mở chỗ làm việc [param event]; việc của một công trình thì báo mã nó qua [param building].
static func lead_to(event: String, building: Signal) -> void:
	var state: IslandState = Session.state
	if PLACES.has(event):
		Router.open(PLACES[event])
	elif event in ["pve_first_wins", "rewarded_pve_wins"] and state.account.hq_level >= TodoRules.PVE_HQ:
		Router.open("pve")
	elif event.begins_with("collect_"):
		var maker: BuildingState = QuestRules.producer(event.trim_prefix("collect_"), state)
		if maker != null:
			building.emit(maker.id)
		else:
			Router.open("build")
	else:
		building.emit(state.building_of_type(IslandState.HQ).id)


func _claim(quest: Catalog.Quest) -> bool:
	return Session.send(QuestRules.CLAIM, quest.id, QuestRules.payload(quest, Session.state.quests))


func _claim_all() -> void:
	_claiming = _tab
	_refused.clear()
	_claim_next()


## Nhận một cái có thể mở cái sau vốn đã đạt, nên mỗi lượt đọc lại danh sách.
func _claim_next() -> void:
	if _claiming.is_empty():
		return
	for tab: String in TABS:
		if tab == TODO or _claiming != TODO and _claiming != tab:
			continue
		for quest: Catalog.Quest in QuestRules.claimable(tab, Session.state):
			if not _refused.has(quest.id):
				_asked = quest.id
				if not _claim(quest):
					_claiming = ""
				return
	_claiming = ""


## Một cái bị từ chối không chặn các cái sau; mất mạng thì dừng hẳn.
func _on_rejected(_code: String) -> void:
	if Session.link != Session.Link.ONLINE:
		_claiming = ""
	_refused.append(_asked)
	_claim_next()


func _select(tab: String) -> void:
	_tab = tab
	render()

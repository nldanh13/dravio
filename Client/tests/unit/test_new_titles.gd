extends TestCase
## Danh hiệu mới: chấm trên ảnh thủ lĩnh và dấu ở trang Danh hiệu, xem rồi thì hết (H03).


func _dots(hud: Hud) -> bool:
	return hud._title_mark.visible


func test_a_new_title_is_marked_until_it_is_seen() -> void:
	var previous: IslandState = Session.state
	var path: String = SeenItems._path
	SeenItems._path = "user://new_titles_test.cfg"
	DirAccess.remove_absolute(SeenItems._path)
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	state.account.tutorial_done = true
	state.achievements_enabled = true
	var steps: Array[String] = []
	for step: Variant in Catalog.p1().achievements[0].steps:
		steps.append(step.id)
	state.account.titles_owned = {steps[0]: true}
	var hud: Hud = Hud.new()
	Session.add_child(hud)
	hud.refresh(state)
	check(not _dots(hud), "titles from before this device are not new")
	state.account.titles_owned[steps[1]] = true
	hud.refresh(state)
	check(_dots(hud), "a new title puts a dot on the portrait")

	hud.hide()
	var screen: LeaderScreen = LeaderScreen.new()
	Session.add_child(screen)
	var tab: String = "%s (1)" % I18n.t("ui.leader.tab.titles")
	check(_named(screen, tab), "the tab counts it")
	screen._select("titles")
	screen.render()
	var name: String = "%s, %s" % [AchievementRules.title_of(steps[1]), I18n.t("ui.bag.new")]
	check(_named(screen, name), "the new title keeps its mark while the page is open")
	screen._select("profile")
	check(not _named(screen, tab), "nothing left to see")
	screen.free()
	hud.show()
	check(not _dots(hud), "the dot goes away once seen")
	hud.free()
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = path
	Session.state = previous


func test_the_page_shows_what_comes_next() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	state.achievements_enabled = true
	var series: Catalog.Achievement = Catalog.p1().achievements[0]
	state.account.titles_owned = {}
	equal(AchievementRules.next_title(series, state).id, series.steps[0].id, "the first step comes first")
	var screen: LeaderScreen = LeaderScreen.new()
	screen.args = {"tab": "titles"}
	Session.add_child(screen)
	var ahead: Array[Node] = screen.find_children("*", "Button", true, false).filter(func(node: Node) -> bool:
		return (node as Button).accessibility_name.begins_with(AchievementRules.title_of(series.steps[0].id) + ", "))
	equal(ahead.size(), 1, "an island without titles still sees the next one")
	if not ahead.is_empty():
		(ahead[0] as Button).pressed.emit()
		equal(screen._tab, "achievements", "it leads to where the title is claimed")
	screen.free()
	for step: Catalog.Milestone in series.steps:
		state.account.titles_owned[step.id] = true
	check(AchievementRules.next_title(series, state) == null, "nothing after the last step")
	Session.state = previous


func test_new_things_in_the_bag_and_the_shop_put_a_dot_on_their_buttons() -> void:
	var previous: IslandState = Session.state
	var path: String = SeenItems._path
	SeenItems._path = "user://new_titles_test.cfg"
	DirAccess.remove_absolute(SeenItems._path)
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	state.account.tutorial_done = true
	state.account.hq_level = 2
	state.inventory = {"ITM_001": 2}
	var hud: Hud = Hud.new()
	Session.add_child(hud)
	hud.refresh(state)
	check(not hud._bag_mark.visible and not hud._build_mark.visible, "nothing is new on the first visit")
	state.inventory["ITM_001"] = 5
	hud.refresh(state)
	check(not hud._bag_mark.visible, "more of the same is not new")
	state.inventory["ITM_003"] = 1
	state.account.hq_level = 12
	hud.refresh(state)
	check(hud._bag_mark.visible and hud._build_mark.visible, "a new item and a new building are marked")
	for screen: GameWindow in [BagScreen.new(), BuildScreen.new()] as Array[GameWindow]:
		hud.hide()
		Session.add_child(screen)
		screen.free()
		hud.show()
	check(not hud._bag_mark.visible and not hud._build_mark.visible, "opening the screens clears both")
	hud.free()
	DirAccess.remove_absolute(SeenItems._path)
	SeenItems._path = path
	Session.state = previous


func _named(root: Node, text: String) -> bool:
	return root.find_children("*", "Button", true, false).any(func(node: Node) -> bool:
		return (node as Button).text == text or (node as Button).accessibility_name == text)

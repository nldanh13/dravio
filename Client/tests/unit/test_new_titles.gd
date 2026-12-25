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


func _named(root: Node, text: String) -> bool:
	return root.find_children("*", "Button", true, false).any(func(node: Node) -> bool:
		return (node as Button).text == text or (node as Button).accessibility_name == text)

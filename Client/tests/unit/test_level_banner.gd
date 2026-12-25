extends TestCase
## Bảng mừng lên cấp: kể đúng những gì vừa mở và không chặn cú chạm.


func test_two_levels_at_once_tell_both() -> void:
	var state: IslandState = IslandState.new()
	var one: int = ProgressRules.unlocks(3, state).size()
	var two: int = ProgressRules.unlocks(4, state).size()
	equal(LevelBanner.opened(3, 4, state).size(), two)
	var both: Array[ProgressRules.Unlock] = LevelBanner.opened(2, 4, state)
	equal(both.size(), one + two - 1, "the level cap is told once")
	equal(both[-1].text, I18n.t("ui.progress.u.level_cap", {"n": "4"}))


func test_touches_pass_through() -> void:
	var before: IslandState = IslandState.new()
	var after: IslandState = IslandState.new()
	after.account.leader_level = before.account.leader_level + 1
	var banner: LevelBanner = LevelBanner.new()
	Session.add_child(banner)
	banner.follow(before, before)
	equal(banner._leader_to, 0, "nothing changed")
	banner.follow(before, after)
	equal(banner._leader_to, after.account.leader_level)
	banner._show_leader(after)
	check(banner.visible, "it shows")
	for node: Node in banner.find_children("*", "Control", true, false):
		equal((node as Control).mouse_filter, Control.MOUSE_FILTER_IGNORE, node.get_class())
	banner._close()
	check(not banner.visible, "it goes away")
	banner.free()

extends TestCase


func test_write_button_freed_before_deferred_lock() -> void:
	var tree: SceneTree = Engine.get_main_loop() as SceneTree
	var button: Button = WriteLock.guard(Button.new())
	tree.current_scene.add_child(button)
	check(button.is_in_group(WriteLock.GROUP), "Nút chưa được theo dõi khi vào màn")
	# Đổi màn ngay khi vừa mở. Bộ chạy test kiểm tra lỗi engine ở khung sau.
	button.free()


func test_journey_locks_only_commands_and_restores_gold_requirement() -> void:
	var state := IslandState.new()
	state.account.tutorial_done = true
	state.balances["gold"] = JourneyRules.PRICE
	var screen := QuestScreen.new()
	var item := TodoRules.Item.new(TodoRules.Kind.JOURNEY, 1)
	_check_lock(screen._todo_row(item, state, true), I18n.t("ui.quest.go"), false)
	state.account.tutorial_flags["farm_second_collect"] = true
	_check_lock(screen._todo_row(item, state, true), I18n.t("ui.journey.pave"), true)
	state.account.tutorial_flags["TUT_018.road5"] = true
	_check_lock(screen._todo_row(item, state, false), I18n.t("ui.journey.clear"), true)
	state.balances["gold"] -= 1
	_check_lock(screen._todo_row(item, state, false), I18n.t("ui.journey.clear"), true, true)
	screen.free()


func test_quest_tab_locks_claim_all() -> void:
	var state := IslandState.new()
	state.account.tutorial_done = true
	for quest: Catalog.Quest in Catalog.p1().quests:
		if quest.tab == "daily":
			state.quests.daily[quest.event] = quest.threshold
	var count: int = QuestRules.claimable("daily", state).size()
	check(count > 1, "Cần nhiều phần thưởng để có nút nhận tất cả")
	var screen := QuestScreen.new()
	screen._tab = "daily"
	screen.body = UiKit.column()
	screen._render(state)
	_check_lock(screen.body, I18n.t("ui.quest.claim_all", {"n": str(count)}), true)
	screen.free()


func _check_lock(content: Control, caption: String, writes: bool, disabled: bool = false) -> void:
	var tree: SceneTree = Engine.get_main_loop() as SceneTree
	var was_locked := WriteLock.is_on()
	WriteLock.turn(tree, false)
	tree.current_scene.add_child(content)
	var found := false
	for button: Button in content.find_children("*", "Button", true, false):
		if button.text != caption:
			continue
		found = true
		equal(button.disabled, disabled, caption)
		WriteLock.turn(tree, true)
		equal(button.disabled, writes, caption)
		equal(button.text, I18n.t("ui.reason.offline") if writes else caption, caption)
		WriteLock.turn(tree, false)
		equal(button.text, caption)
		equal(button.disabled, disabled, caption)
		break
	check(found, "Thiếu nút " + caption)
	content.free()
	WriteLock.turn(tree, was_locked)

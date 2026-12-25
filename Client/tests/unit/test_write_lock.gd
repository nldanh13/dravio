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


func test_placement_locks_confirmation_but_keeps_local_controls() -> void:
	var previous := Session.state
	Session.state = IslandState.new()
	var card := BottomCard.new()
	Session.add_child(card)
	var confirm := func() -> void: pass
	var picture := Art.building(IslandState.FARM)
	card.show_placement(picture, "Farm", confirm)
	_check_button(card, I18n.t("ui.catalog.build"), true)
	_check_button(card, I18n.t("ui.place.turn"), false)
	card.show_placement(picture, "Farm", confirm, true)
	_check_button(card, I18n.t("ui.place.confirm"), true)
	_check_button(card, I18n.t("ui.btn.cancel"), false)
	card.blocked = "Occupied"
	_check_button(card, I18n.t("ui.place.confirm"), true, true)
	card.blocked = ""
	var kind := Catalog.p1().decorations[0]
	Session.state.decor_kept[kind.id] = 1
	card.show_decorating(kind, confirm)
	_check_button(card, I18n.t("ui.decor.place"), true)
	card.free()
	Session.state = previous


func test_paving_locks_confirmation_but_keeps_the_draft_editable() -> void:
	var previous := Session.state
	Session.state = IslandState.new()
	var card := BottomCard.new()
	Session.add_child(card)
	var painter := RoadPainter.new()
	painter.changed.connect(card.redraw)
	card.show_roads(painter)
	_check_button(card, I18n.t("ui.journey.pave"), true, true)
	var cell := Vector2i(32, 32)
	Session.state.roads_kept = 1
	painter.tap(cell)
	_check_button(card, I18n.t("ui.journey.pave"), true)
	_check_button(card, I18n.t("ui.road.undo"), false)
	Session.state.roads[cell] = 1
	painter.reset(true)
	painter.tap(cell)
	_check_button(card, I18n.t("ui.road.lift_now"), true)
	_check_button(card, I18n.t("ui.road.clear"), false)
	painter.free()
	card.free()
	Session.state = previous


func _check_lock(content: Control, caption: String, writes: bool, disabled: bool = false) -> void:
	Session.add_child(content)
	_check_button(content, caption, writes, disabled)
	content.free()


func _check_button(content: Control, caption: String, writes: bool, disabled: bool = false) -> void:
	var tree: SceneTree = Engine.get_main_loop() as SceneTree
	var was_locked := WriteLock.is_on()
	WriteLock.turn(tree, false)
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
	WriteLock.turn(tree, was_locked)

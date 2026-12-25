extends TestCase


func _state() -> IslandState:
	return IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state


func _button(root: Node, caption: String, disabled: bool, where: String) -> void:
	var found: bool = false
	for node: Node in root.find_children("*", "Button", true, false):
		var button: Button = node as Button
		if button.text == caption:
			found = true
			equal(button.disabled, disabled, where + " " + caption)
		elif disabled and button.text.begins_with(I18n.t("ui.btn.feed")):
			check(button.disabled, where + " still offers " + button.text)
	check(found, where + " missing " + caption)


func test_feed_one_checks_food_in_profile_list_and_island_card() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = _state()
	Session.state = state
	var dragon: DragonState = state.dragons[0]
	dragon.task = null
	dragon.age = DragonState.Age.ADULT
	dragon.satiety = 98
	dragon.nickname = "Đốm Mộc"
	state.account.tutorial_done = true
	state.quests.daily[DragonScreen.VISIT] = 1
	var profile: DragonScreen = DragonScreen.new()
	profile.args = {"id": dragon.id}
	Session.add_child(profile)
	var quick: BottomCard = BottomCard.new()
	Session.add_child(quick)
	quick.show_dragon(dragon.id)
	# Dựng danh sách thật để kiểm tra đúng thẻ sau khi lọc đàn.
	var previous_filter: HerdRules.Filter = DragonListScreen._filter
	DragonListScreen._filter = HerdRules.Filter.new()
	DragonListScreen._filter.query = "dom moc"
	var herd: DragonListScreen = DragonListScreen.new()
	Session.add_child(herd)
	for food: int in [5, 6]:
		state.balances["food"] = food
		profile.render()
		quick.redraw()
		herd.render()
		var short_text: String = I18n.t("ui.reason.no_food" if food < 6 else "ui.btn.feed")
		var price: String = short_text + ("\n5/6" if food < 6 else " · 6")
		_button(profile, price, food < 6, "profile")
		_button(quick, price, food < 6, "island")
		_button(quick, I18n.t("ui.work.assign_job"), false, "idle dragon can work regardless of food")
		_button(herd.body, short_text, food < 6, "filtered herd")
	DragonListScreen._filter.query = "zzz"
	herd.render()
	_button(herd.body, I18n.t("ui.dlist.clear"), false, "empty results")
	for button: Button in herd.body.find_children("*", "Button", true, false):
		check(button.text != I18n.t("ui.btn.feed"), "hidden dragon still has a feed button")
	herd.free()
	DragonListScreen._filter = previous_filter
	dragon.task = DragonState.Task.new()
	for kind: String in ["core", "expedition", "production"]:
		dragon.task.kind = kind
		profile.render()
		quick.redraw()
		var busy: bool = kind != "production"
		var caption: String = I18n.t("ui.reason.busy") if busy else I18n.t("ui.btn.feed") + " · " + I18n.number(6)
		_button(quick, caption, busy, "island " + kind)
		if kind == "production":
			_button(quick, I18n.t("ui.work.recall"), false, "working dragon can be recalled and fed")
		_button(profile, caption, busy, "profile " + kind)
	dragon.satiety = 100
	profile.render()
	quick.redraw()
	_button(quick, I18n.t("ui.reason.full"), true, "full")
	_button(profile, I18n.t("ui.reason.full"), true, "profile full")
	quick.free()
	profile.free()
	Session.state = previous


func test_feed_price_is_rechecked_when_work_assignment_returns_to_the_card() -> void:
	var previous := Session.state
	var state := _state()
	Session.state = state
	state.account.tutorial_done = true
	var dragon: DragonState = state.dragons[0]
	dragon.task = null
	dragon.satiety = 98
	dragon.age = DragonState.Age.ADULT
	state.balances["food"] = 6
	var card := BottomCard.new()
	Session.add_child(card)
	card.show_sending(dragon.id)
	equal(card.sending, dragon.id, "pick a building")
	_button(card, I18n.t("ui.work.list"), false, "can open the job list")
	# Biên nhận giao việc trả về cùng số dư mới.
	state.balances["food"] = 5
	dragon.task = DragonState.Task.new()
	dragon.task.kind = "production"
	card.redraw()
	equal(card.sending, "", "leave site selection")
	_button(card, I18n.t("ui.work.recall"), false, "can recall with too little food")
	_button(card, I18n.t("ui.reason.no_food") + "\n5/6", true, "new balance after assignment")
	state.balances["food"] = 6
	card.redraw()
	_button(card, I18n.t("ui.btn.feed") + " · 6", false, "enough food while working")
	card.free()
	Session.state = previous


func test_manual_feed_cost_by_age() -> void:
	var state: IslandState = _state()
	var dragon: DragonState = state.dragons[0]
	dragon.task = null
	dragon.satiety = 75
	for age: DragonState.Age in [DragonState.Age.BABY, DragonState.Age.JUVENILE, DragonState.Age.ADULT]:
		dragon.age = age
		var need: int = [25, 50, 75][age]
		state.balances["food"] = need - 1
		equal(FeedRules.manual_block(state, dragon), "ui.reason.no_food", dragon.age_key())
		state.balances["food"] = need
		equal(FeedRules.manual_block(state, dragon), "", dragon.age_key())


func test_feed_action_keeps_the_quote_from_when_the_button_was_drawn() -> void:
	var dragon: DragonState = DragonState.new()
	dragon.id = "young"
	dragon.satiety = 99
	var first: Callable = FeedRules.manual_action(dragon)
	dragon.age = DragonState.Age.JUVENILE
	dragon.satiety = 98
	equal(first.get_bound_arguments(), ["UI_dragon_profile_feed", "young", "age=Baby&food=1"], "original quote")
	equal(FeedRules.manual_action(dragon).get_bound_arguments()[2], "age=Juvenile&food=4", "after growth")
	dragon.age = DragonState.Age.ADULT
	equal(FeedRules.manual_action(dragon).get_bound_arguments()[2], "age=Adult&food=6", "adult")


func test_feed_all_is_blocked_with_an_empty_pantry() -> void:
	var state: IslandState = _state()
	for dragon: DragonState in state.dragons:
		dragon.satiety = 100
	var hungry: DragonState = state.dragons[0]
	hungry.task = null
	hungry.satiety = 20
	var herd: DragonListScreen = DragonListScreen.new()
	var quests: QuestScreen = QuestScreen.new()
	var item: TodoRules.Item = TodoRules.Item.new(TodoRules.Kind.FEED, 1)
	for food: int in [0, hungry.feed_cost()]:
		state.balances["food"] = food
		var head: Control = herd._head(state)
		var todo: Control = quests._todo_row(item, state, false)
		var reason: String = I18n.t("ui.reason.no_food")
		var cost: String = I18n.t("ui.dlist.feed_all", {"food": I18n.number(hungry.feed_cost())})
		_button(head, reason if food == 0 else cost, food == 0, "herd header")
		_button(todo, reason if food == 0 else I18n.t("ui.todo.feed_all"), food == 0, "to-do")
		head.free()
		todo.free()
	state.account.tutorial_done = true
	hungry.task = DragonState.Task.new()
	for kind: String in ["core", "expedition", "production"]:
		hungry.task.kind = kind
		var can_feed: bool = kind == "production"
		var items: Array[TodoRules.Item] = TodoRules.items(state, Session.server_now())
		equal(items.any(func(row: TodoRules.Item) -> bool: return row.kind == TodoRules.Kind.FEED), can_feed, kind)
		var head: Control = herd._head(state)
		var caption: String = I18n.t("ui.dlist.feed_all", {"food": I18n.number(hungry.feed_cost())})
		if not can_feed:
			caption = I18n.t("ui.feed.open_on" if state.feed_enabled else "ui.feed.open_off")
		_button(head, caption, false, "herd " + kind)
		head.free()
	quests.free()
	herd.free()


func test_nourish_prices_reach_the_next_levels_and_stop_at_the_cap() -> void:
	var dragon: DragonState = _state().dragons[0]
	dragon.task = null
	dragon.rarity = "Common"
	dragon.form = ""
	dragon.level = 3
	dragon.xp = 40
	dragon.next_xp = 440
	equal(FeedRules.nourish_block(dragon), "", "a full dragon can still be fed")
	equal(FeedRules.nourish_cost(dragon, 1), 400, "one level")
	equal(FeedRules.nourish_cost(dragon, 3), 400 + 649 + 878, "three levels") # 100 × 4^1,35 và 5^1,35
	equal(FeedRules.nourish_steps(dragon), [1, 5] as Array[int], "far from the cap")
	dragon.level = EvolutionRules.level_cap(dragon) - 2
	equal(FeedRules.nourish_steps(dragon), [1, 2] as Array[int], "near the cap")
	dragon.level += 1
	equal(FeedRules.nourish_steps(dragon), [1] as Array[int], "one level left")
	dragon.next_xp = 0
	equal(FeedRules.nourish_block(dragon), "ui.dprof.level_max", "at the cap")
	dragon.next_xp = 440
	dragon.evolving = true
	equal(FeedRules.nourish_block(dragon), "ui.reason.busy", "evolving")


func test_nourish_dialog_offers_only_what_the_store_can_pay() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = _state()
	Session.state = state
	state.account.tutorial_done = true
	state.quests.daily[DragonScreen.VISIT] = 1
	var dragon: DragonState = state.dragons[0]
	dragon.task = null
	dragon.satiety = 100
	dragon.rarity = "Common"
	dragon.form = ""
	dragon.level = 1
	dragon.xp = 0
	dragon.next_xp = 100
	var profile: DragonScreen = DragonScreen.new()
	profile.args = {"id": dragon.id}
	Session.add_child(profile)
	_button(profile, I18n.t("ui.nourish.open"), false, "full dragon")
	for food: int in [60, 100]:
		state.balances["food"] = food
		var column: VBoxContainer = VBoxContainer.new()
		profile._draw_nourish(column)
		_button(column, I18n.t("ui.nourish.step", {"n": "2", "food": "100"}), food < 100, "next level")
		equal(column.find_children("*", "Button", true, false).any(func(node: Button) -> bool: return node.text == I18n.t("ui.nourish.all", {"food": "60"})), food == 60, "all that is left")
		column.free()
	profile.free()
	Session.state = previous

extends TestCase
## Dựng thật từng màn bằng đảo mẫu, tiếng Việt và tiếng Anh: không thiếu chữ, không tràn bề ngang, chỉ một nút vàng.

const FIXTURE: String = "res://tests/fixtures/battle_reply.bin"
## Bề ngang nội dung cửa sổ ở khung 1280 × 720.
const WIDTH: float = 1126.0

var _host: Control
var _known: Dictionary[String, bool] = {}


func test_screens_in_both_languages() -> void:
	_open_host()
	var profile: Dictionary = {"id": "DRG_A4"}
	for locale: String in I18n.LOCALES:
		I18n.set_language(locale)
		_check_screen(HatchScreen.new(), {})
		_check_screen(BreedScreen.new(), profile)
		_check_screen(CraftScreen.new(), {})
		_check_screen(CraftScreen.new(), {"recipe": "REC_001"})
		_check_screen(MailScreen.new(), {})
		_check_screen(FaqScreen.new(), {})
		_check_screen(SettingsScreen.new(), {})
		_check_screen(DragonListScreen.new(), {})
		_check_screen(DragonListScreen.new(), {"species": "DRG_010"})
		_check_screen(DragonScreen.new(), {"id": "DRG_P1"})
		_check_evolution()
		for dragon: DragonState in Session.state.dragons:
			for tab: String in DragonScreen.TABS:
				_check_screen(DragonScreen.new(), {"id": dragon.id, "tab": tab, "scroll": "ITM_030"})
	_close_host()


## Câu dài thêm 40% (bản dịch khác) vẫn phải vừa bề ngang cửa sổ.
func test_long_text_fits_the_window() -> void:
	_open_host()
	I18n.stretch = 0.4
	_check_every_screen()
	I18n.stretch = 0.0
	_close_host()


func test_large_text_fits_the_window() -> void:
	_open_host()
	var normal: int = ThemeDB.get_project_theme().default_font_size
	for text: float in [1.3, 1.5] as Array[float]:
		Settings.set_text_scale(text)
		equal(ThemeDB.get_project_theme().default_font_size, roundi(normal * text))
		_check_every_screen()
	Settings.set_text_scale(1.0)
	equal(ThemeDB.get_project_theme().default_font_size, normal)
	_close_host()


## Mỗi nhiệm vụ đang làm phải dẫn được tới một chỗ.
func test_every_quest_leads_somewhere() -> void:
	_open_host()
	var screen: QuestScreen = QuestScreen.new()
	var wanted: PackedStringArray = []
	screen.building_wanted.connect(func(id: String) -> void: wanted.append(id))
	Router.setup(_host)
	for id: String in ["build", "dragons", "hatch", "breed", "pve"]:
		Router.register(id, Control.new)
	_host.add_child(screen)
	var tried: Dictionary[String, bool] = {}
	for quest: Catalog.Quest in Catalog.p1().quests:
		if tried.has(quest.event):
			continue
		tried[quest.event] = true
		wanted.clear()
		screen._tab = "main"
		screen._go(quest)
		check(not wanted.is_empty() or not Router.current().is_empty() or screen._tab != "main", quest.event + " leads nowhere")
		for id: String in wanted:
			check(Session.state.building(id) != null, quest.event + " leads to a missing building")
		Router.clear()
	_close_host()


## Từ lúc nhận: lời kết của nhân vật, lời Rồng Mộc, rồi mới sang nhiệm vụ sau, kể cả khi nó ở chương mới.
func test_the_story_is_heard_to_the_end() -> void:
	_open_host()
	var state: IslandState = Session.state
	state.story_enabled = true
	state.account.tutorial_done = true
	for id: String in state.quests.claimed.keys():
		if id.begins_with("STQ_"):
			state.quests.claimed.erase(id)
	for i: int in range(1, 5):
		state.quests.claimed["STQ_00%d" % i] = 1
	state.quests.lifetime["hatch_eggs"] = 2
	var tale: StoryCatalog = StoryCatalog.load_once()
	var last: StoryCatalog.Quest = tale.quest("STQ_005")
	var screen: StoryScreen = StoryScreen.new()
	_host.add_child(screen)
	equal(screen._lines[0].text, StoryRules.bubbles(last.start.vi)[0], "the open quest speaks first")
	screen._chapter = "CHP_001"
	screen._quest = last.id
	state.quests.claimed[last.id] = 1
	screen.render()
	var heard: PackedStringArray = []
	var dragon: PackedStringArray = []
	while screen._quest == last.id:
		var line: StoryScreen.Line = screen._lines[screen._at]
		(dragon if line.by_dragon else heard).append(line.text)
		screen._next()
	equal(" ".join(heard), last.complete.vi)
	equal(" ".join(dragon), last.companion.vi)
	equal(screen._lines[0].text, StoryRules.bubbles(tale.quest("STQ_006").start.vi)[0], "chapter two begins")
	screen.free()
	for locale: String in I18n.LOCALES:
		I18n.set_language(locale)
		for chapter: StoryCatalog.Chapter in tale.chapters:
			var other: StoryScreen = StoryScreen.new()
			other._chapter = chapter.id
			_check_screen(other, {})
	_close_host()


## Bốn dáng của tab Tiến hóa: chưa đủ điều kiện hay đủ, đang chạy, tới giờ, đã xong.
func _check_evolution() -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.dragon("DRG_A4")
	var args: Dictionary = {"id": dragon.id, "tab": "evo"}
	var node: Catalog.Evolution = EvolutionRules.branches(dragon.species_id)[0]
	state.evolution_enabled = true
	_check_screen(DragonScreen.new(), args)
	state.evolution = EvolutionRules.Running.new()
	state.evolution.dragon = dragon.id
	state.evolution.node = node.id
	for left: int in [3600, 0]:
		state.evolution.end_at = Session.server_now() + left
		_check_screen(DragonScreen.new(), args)
	# Rồng khác đang tiến hóa: xếp hàng được, rồi đang chờ lượt.
	state.evolution.dragon = "DRG_A5"
	_check_screen(DragonScreen.new(), args)
	var order: EvolutionRules.Running = EvolutionRules.Running.new()
	order.dragon = dragon.id
	order.node = node.id
	state.evolution_queue.append(order)
	_check_screen(DragonScreen.new(), args)
	state.evolution_queue.clear()
	state.evolution = null
	dragon.form = node.id
	_check_screen(DragonScreen.new(), args)
	# Bậc hai: chọn được, rồi đã xong.
	state.second_forms_enabled = true
	_check_screen(DragonScreen.new(), args)
	dragon.form = EvolutionRules.following(node.id).id
	_check_screen(DragonScreen.new(), args)
	# Bậc ba: thiếu huyết thống và Vảy cổ, rồi đủ, rồi đã xong. Có quà cho hình mới.
	state.form_gifts_enabled = true
	state.third_forms_enabled = true
	_check_screen(DragonScreen.new(), args)
	state.heirs[dragon.id] = true
	state.inventory["ITM_008"] = 1
	_check_screen(DragonScreen.new(), args)
	dragon.form = EvolutionRules.following(dragon.form).id
	_check_screen(DragonScreen.new(), args)
	# Đổi nhánh và thêm lượt: còn lượt, hết lượt, đang chờ đổi lại, đang đổi và đã đổi xong.
	state.branches_enabled = true
	_check_screen(DragonScreen.new(), args)
	dragon.extra_tries = 3
	dragon.next_switch_at = Session.server_now() + 86400
	_check_screen(DragonScreen.new(), args)
	for viewed: bool in [false, true]:
		if viewed:
			dragon.next_switch_at = 0
		var screen: DragonScreen = DragonScreen.new()
		screen.args = args
		_host.add_child(screen)
		screen._evolve._show_switch(true)
		_check_window(screen, "Switching branch, ready %s, %s" % [viewed, I18n.locale])
		screen.free()
	state.evolution = EvolutionRules.Running.new()
	state.evolution.dragon = dragon.id
	state.evolution.node = EvolutionRules.other_branch(dragon).id
	for left: int in [3600, 0]:
		state.evolution.end_at = Session.server_now() + left
		_check_screen(DragonScreen.new(), args)
	state.evolution = null
	dragon.extra_tries = 0
	state.branches_enabled = false
	state.form_gifts_enabled = false
	state.third_forms_enabled = false
	state.second_forms_enabled = false
	dragon.form = ""
	state.evolution_enabled = false


## Chỗ làm cho một con rồng khi nó khỏe, rồi khi nó đói.
func _check_job_sites() -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.dragon("DRG_A4")
	var kept: Array = [dragon.task, dragon.satiety, dragon.energy, state.account.tutorial_done]
	dragon.task = null
	dragon.energy = 100
	state.account.tutorial_done = true
	for satiety: int in [100, 5]:
		dragon.satiety = satiety
		_check_screen(JobSitesScreen.new(), {"id": dragon.id})
	dragon.task = kept[0]
	dragon.satiety = kept[1]
	dragon.energy = kept[2]
	state.account.tutorial_done = kept[3]


## Hộp tìm và lọc, rồi danh sách khi không con nào khớp.
func _check_filter() -> void:
	var list: DragonListScreen = DragonListScreen.new()
	_host.add_child(list)
	list.open_dialog(list._draw_filter)
	_check_window(list, "herd filter")
	check(list._dialog.get_child(1).get_combined_minimum_size().x <= 1240.0, "the filter box is too wide")
	DragonListScreen._filter.query = "zzz"
	list.close_dialog()
	_check_window(list, "herd without a match")
	list._clear_filter()
	equal(DragonListScreen._filter.count(), 0)
	list.free()


func _check_every_screen() -> void:
	for locale: String in I18n.LOCALES:
		I18n.set_language(locale)
		for screen: GameWindow in [BuildScreen.new(), PveScreen.new(), PvePrepScreen.new(), PveHistoryScreen.new(), SettingsScreen.new(),
				BagScreen.new(), CodexScreen.new(), HatchScreen.new(), BreedScreen.new(), CraftScreen.new(), MailScreen.new(), DragonListScreen.new(), LeaderScreen.new()] as Array[GameWindow]:
			_check_screen(screen, {})
		_check_evolution()
		_check_filter()
		_check_job_sites()
		for tab: String in QuestScreen.TABS:
			var quests: QuestScreen = QuestScreen.new()
			quests._tab = tab
			_check_screen(quests, {})
		for tab: String in DragonScreen.TABS:
			_check_screen(DragonScreen.new(), {"id": "DRG_A4", "tab": tab, "scroll": "ITM_030"})
		var leader: LeaderScreen = LeaderScreen.new()
		leader._tab = "achievements"
		_check_screen(leader, {})
		_check_titles()
		var family: DragonScreen = DragonScreen.new()
		family.args = {"id": "DRG_A5", "tab": "genes"}
		_host.add_child(family)
		family.open_dialog(family._draw_tree.bind("DRG_A5"))
		_check_window(family, "family tree")
		for text: String in _texts(family._dialog):
			check(not _known.has(text) and not text.contains("{"), "family tree shows a raw key: " + text)
		check(family._dialog.get_child(1).get_combined_minimum_size().x <= 1240.0, "the family tree is too wide")
		family.free()


## Mọi nơi trên bản đồ ở ba tình trạng: chưa tới, đã tới, và có đoàn đang đi.
func test_the_world_map_explains_every_place() -> void:
	_open_host()
	Session.state.world.enabled = true
	Session.state.world.discovered[WorldCatalog.HOME] = true
	I18n.stretch = 0.4
	for locale: String in I18n.LOCALES:
		I18n.set_language(locale)
		for known: bool in [false, true] as Array[bool]:
			if known:
				for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
					Session.state.world.discovered[poi.id] = true
			for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
				_check_screen(WorldScreen.new(), {"poi": poi.id})
				if not ExpeditionRules.job_at(poi, Session.state).is_empty():
					_check_screen(ExpeditionScreen.new(), {"poi": poi.id})
	var now: int = Session.server_now()
	for at: int in [0, 10, 20, 30] as Array[int]:
		var flight: WorldState.Flight = WorldState.Flight.new()
		flight.id = str(at)
		flight.poi_id = "POI_001"
		flight.resource = "food"
		flight.cargo = 100
		flight.rate_tenths = 36000
		flight.dragon_ids = [Session.state.dragons[0].id]
		flight.path = [WorldCatalog.HOME, "POI_001"]
		flight.start_at = now - at - 5
		flight.arrive_at = flight.start_at + 10
		flight.return_at = flight.start_at + 20
		flight.home_at = flight.start_at + 3000
		Session.state.world.missions.append(flight)
	Session.state.world.last_return = Session.state.world.missions[0]
	_check_screen(WorldScreen.new(), {})
	Session.state.world.missions.clear()
	I18n.stretch = 0.0
	_close_host()


func test_a_reward_tile_tells_its_name() -> void:
	_open_host()
	var reward: Reward = Reward.new()
	reward.kind = Reward.Kind.ITEM
	reward.id = "ITM_003"
	reward.qty = 2
	var tile: Button = UiKit.reward_tile(reward)
	_host.add_child(tile)
	tile.pressed.emit()
	check(_texts(tile).has(I18n.name_of(Catalog.p1().item_name("ITM_003")) + " ×2"), "tapping shows the item name")
	check(tile.custom_minimum_size.x >= 64.0, "the tile is large enough to tap")
	_close_host()


func test_every_choice_can_be_picked() -> void:
	_open_host()
	var bag: BagScreen = BagScreen.new()
	_host.add_child(bag)
	for tab: String in BagRules.TABS:
		bag._set_tab(tab)
		_check_window(bag, "bag " + tab)
	bag._set_tab("all")
	for id: String in Session.state.inventory:
		bag._pick(id)
		_check_window(bag, "bag " + id)
	bag._show_scrolls(true)
	_check_window(bag, "scrolls")
	for query: String in ["a", "zzz"]:
		bag._search(query)
		_check_window(bag, "search " + query)
	bag.open_dialog(bag._draw_search)
	_check_window(bag, "search dialog")
	bag.close_dialog()
	bag._search("")
	bag._open_speedup(Catalog.p1().item("ITM_003"))
	_check_window(bag, "speedup")
	check(bag.close_dialog(), "the dialog closes first")
	check(not bag.close_dialog(), "then the screen")
	var codex: CodexScreen = CodexScreen.new()
	_host.add_child(codex)
	for species: Catalog.Species in Catalog.p1().species_list:
		codex._pick(species.id)
		_check_window(codex, "codex " + species.id)
		var raised: bool = CodexRules.status(species.id, Session.state) in [CodexRules.Status.OWNED, CodexRules.Status.OWNED_BEFORE]
		equal(codex.find_children("*", "DragonStage", true, false).size(), 1 if raised else 0, "only species you have raised stand in 3D")
	Session.state.evolution_enabled = true
	Session.state.codex_forms["EVO_001"] = true
	codex._set_tab("forms")
	for node: Catalog.Evolution in Catalog.p1().evolutions.slice(0, 6):
		codex._pick_form(node.id)
		_check_window(codex, "codex form " + node.id)
	Session.state.codex_forms.clear()
	Session.state.evolution_enabled = false
	var profile: DragonScreen = DragonScreen.new()
	profile.args = {"id": "DRG_A4", "tab": "gear"}
	_host.add_child(profile)
	for slot: String in GearRules.SLOTS:
		profile._gear._pick_slot(slot)
		for item: GearState in GearRules.items_for(Session.state, "DRG_A4", slot):
			profile._gear._pick(item.id)
			_check_window(profile, "gear " + item.id)
			profile.open_dialog(profile._gear._draw_enhance.bind(item.id))
			_check_window(profile, "enhance " + item.id)
			profile.close_dialog()
	var breed: BreedScreen = BreedScreen.new()
	breed.args = {"id": "DRG_A4"}
	_host.add_child(breed)
	breed._pick("DRG_A6")
	_check_window(breed, "forecast")
	Session.state.genome_enabled = true
	Session.state.research.levels["TEC_036"] = 1
	for id: String in ["DRG_A4", "DRG_A6"]:
		for gene: String in GeneRules.potentials():
			Session.state.dragon(id).known_genes[gene] = "5"
		Session.state.dragon(id).known_genes["base_color"] = "palette_a+palette_b"
	Session.state.third_forms_enabled = true
	breed.render()
	check(_texts(breed).has("3–7") and _texts(breed).has(I18n.t("ui.breed.child_looks")), "the forecast shows ranges and looks")
	_check_window(breed, "gene forecast")
	# Hai khả năng nằm trên một dòng là dòng dài nhất.
	Session.state.dragon("DRG_A4").known_genes["base_color"] = "palette_a+palette_a"
	var scale: float = Settings.text_scale
	for language: String in ["en", "vi"]:
		I18n.set_language(language)
		Settings.set_text_scale(1.5)
		breed.render()
		_check_window(breed, "gene forecast in large " + language)
	Settings.set_text_scale(scale)
	breed._ask()
	_check_window(breed, "breed dialog")
	_close_host()


func _check_titles() -> void:
	var state: IslandState = Session.state
	state.achievements_enabled = true
	state.account.titles_owned.clear()
	state.quests.lifetime["build_steps"] = 17
	for tab: String in ["profile", "achievements", "titles"]:
		var leader: LeaderScreen = LeaderScreen.new()
		_check_screen(leader, {"tab": tab})
	for id: String in ["ACH_031", "ACH_032"]:
		state.account.titles_owned[id] = true
	state.account.equipped_title = "ACH_032"
	_check_screen(LeaderScreen.new(), {"tab": "titles"})
	state.account.titles_owned.clear()
	state.account.equipped_title = ""
	state.achievements_enabled = false


func test_layout_puts_the_useful_first() -> void:
	_open_host()
	var state: IslandState = Session.state
	var ready: Array[bool] = []
	for recipe: Catalog.Recipe in CraftRules.ordered(state):
		ready.append(CraftRules.block(recipe, state).is_empty())
	var open: Array[Catalog.Recipe] = Catalog.p1().recipes.filter(func(recipe: Catalog.Recipe) -> bool: return not recipe.forge)
	check(ready.size() == open.size(), "every recipe is listed once")
	state.forge_enabled = true
	check(CraftRules.ordered(state).size() == Catalog.p1().recipes.size(), "P2 recipes only when the server opens them")
	state.forge_enabled = false
	check(ready.has(true) and ready.has(false) and ready.rfind(true) < ready.find(false), "craftable recipes come first")
	var craft: CraftScreen = CraftScreen.new()
	_host.add_child(craft)
	check(craft._picked == CraftRules.ordered(state)[0].id, "the first craftable recipe is picked")
	check(craft._purse.visible and _texts(craft._purse).has(I18n.compact(state.balance("gold"))), "the title bar shows the gold it spends")
	var mail: MailScreen = MailScreen.new()
	_host.add_child(mail)
	check(not mail._purse.visible, "a screen that spends nothing shows no purse")
	_close_host()


func test_an_unknown_species_stays_secret() -> void:
	_open_host()
	var codex: CodexScreen = CodexScreen.new()
	_host.add_child(codex)
	codex._pick("DRG_030")
	var texts: PackedStringArray = _texts(codex)
	Session.state.evolution_enabled = true
	codex._set_tab("forms")
	texts.append_array(_texts(codex))
	Session.state.evolution_enabled = false
	for species: Catalog.Species in Catalog.p1().species_list:
		if CodexRules.status(species.id, Session.state) == CodexRules.Status.UNKNOWN:
			for text: String in texts:
				check(not text.contains(species.name.vi), species.id + " leaked")
	_close_host()


func test_family_tree_opens_relatives_still_owned() -> void:
	_open_host()
	var picked: PackedStringArray = []
	var tree: FamilyTree = FamilyTree.new(Session.state, "DRG_A5", func(id: String) -> void: picked.append(id))
	_host.add_child(tree)
	var parents: PackedStringArray = Lineage.known_parents(Session.state, "DRG_A5")
	equal(parents.size(), 2)
	check(tree._links.size() >= 2, "every parent is linked to the child")
	var owned: PackedStringArray = []
	for id: String in parents:
		for relative: String in [id] + Array(Lineage.known_parents(Session.state, id)):
			if Session.state.any_dragon(relative) != null:
				owned.append(relative)
	for button: Button in _buttons(tree):
		button.pressed.emit()
	equal(picked.size(), owned.size(), "only owned relatives can be opened")
	tree.free()
	# Một ông bà còn biết đời trước thì đi ngược lên được.
	var elder: String = Array(Lineage.known_parents(Session.state, parents[0]) + Lineage.known_parents(Session.state, parents[1])).front() if not owned.is_empty() else ""
	if elder.is_empty():
		elder = "DRG_OLD"
		var parent: LineageNode = LineageNode.new()
		parent.parent_ids = [elder]
		Session.state.lineage[parents[0]] = parent
		if Session.state.any_dragon(parents[0]) != null:
			Session.state.any_dragon(parents[0]).parent_ids = []
	var ancestor: LineageNode = LineageNode.new()
	ancestor.parent_ids = ["DRG_FIRST", ""]
	Session.state.lineage[elder] = ancestor
	if Session.state.any_dragon(elder) != null:
		Session.state.any_dragon(elder).parent_ids = []
	var climbed: PackedStringArray = []
	tree = FamilyTree.new(Session.state, "DRG_A5", Callable(), func(id: String) -> void: climbed.append(id))
	_host.add_child(tree)
	for button: Button in _buttons(tree):
		button.pressed.emit()
	equal(Array(climbed), [elder], "one way further up")
	_close_host()


func test_hatch_reveal_ends_with_two_buttons() -> void:
	_open_host()
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.new_dragon = Session.state.dragons[0]
	receipt.codex_first = true
	var reveal: HatchReveal = HatchReveal.new(receipt)
	_host.add_child(reveal)
	if not Settings.reduced_motion:
		check(reveal._portrait.material != null, "a new species starts as a shadow")
		check(reveal.on_back(), "back skips to the end first")
	reveal._settle()
	equal(reveal._portrait.material, null, "and ends in its real colours")
	equal(_buttons(reveal).size(), 2)
	check(not reveal.on_back(), "then back leaves")
	_close_host()


func test_only_a_new_species_gets_a_debut_and_the_island_rests_behind_it() -> void:
	_open_host()
	for first: bool in [true, false]:
		var receipt: CommandReceipt = CommandReceipt.new()
		receipt.new_dragon = Session.state.dragons[0]
		receipt.codex_first = first
		var reveal: HatchReveal = HatchReveal.new(receipt)
		_host.add_child(reveal)
		equal(reveal._debut != null, first, "debut")
		equal(StillIsland.hides_island(reveal), first, "island rests")
		reveal._skip_ahead()
		if first:
			check(reveal._debut.clock >= Debut.CALM, "skipping lands on the finished scene")
			check(not reveal._egg.visible and not reveal._banner.visible, "the card takes over from the name")
		reveal.free()
	_close_host()


func test_every_element_has_its_own_debut() -> void:
	var shapes: Dictionary[Debut.Shape, bool] = {}
	for element: String in Palette.ELEMENTS:
		check(Debut.LOOKS.has(element), "no debut for " + element)
		shapes[Debut.LOOKS[element].shape] = true
		check(Debut.mesh_of(Debut.LOOKS[element].shape).get_surface_count() == 1, "no shape for " + element)
	equal(shapes.size(), Palette.ELEMENTS.size(), "one shape each")


func test_a_bred_hatchling_names_its_parents() -> void:
	_open_host()
	var child: DragonState = DragonState.new()
	child.species_id = "DRG_001"
	equal(HatchReveal.birth_lines(child, Session.state).size(), 0, "a wild one has no story")
	var elder: DragonState = Session.state.dragons[0]
	child.parent_ids = [elder.id, elder.id]
	var name: String = elder.display_name(I18n.locale)
	equal(HatchReveal.birth_lines(child, Session.state), PackedStringArray([I18n.t("ui.reveal.parents", {"a": name, "b": name})]))
	child.parent_ids = [elder.id, "gone"]
	equal(HatchReveal.birth_lines(child, Session.state).size(), 0, "a parent has left the island")
	_close_host()
	check(not AudioManager._wanted.has(AudioManager.Cue.HATCH), "no hatch effect left for the next test or shutdown")


func _open_host() -> void:
	for key: String in (load("res://data/strings.json") as JSON).data:
		_known[key] = true
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(FIXTURE), 0).state
	state.quests.daily[DragonScreen.VISIT] = 1
	for species: String in ["DRG_004", ""]:
		var egg: EggState = EggState.new()
		egg.id = "EGG_" + species
		egg.species_id = species
		egg.source = "quest"
		state.eggs.append(egg)
	for kind: JobState.Kind in [JobState.Kind.INCUBATE, JobState.Kind.BREED, JobState.Kind.UPGRADE] as Array[JobState.Kind]:
		var job: JobState = JobState.new()
		job.id = "JOB_%d" % kind
		job.kind = kind
		job.end_at = Session.server_now() + 5000
		state.jobs.append(job)
	for reason: String in ["", "egg_storage_full", "other"]:
		var mail: MailState = MailState.new()
		mail.id = "M_" + reason
		mail.kind = "reward"
		mail.title = Text2.new("Quà", "Gift")
		mail.waiting_reason = reason
		mail.rewards.append(Reward.new())
		mail.rewards[0].id = "gold"
		state.mail.append(mail)
	Session.state = state
	_host = Control.new()
	_host.size = Vector2(1280, 720)
	Session.add_child(_host)


func _close_host() -> void:
	_host.free()
	AudioManager.stop_effects()
	Session.state = null
	I18n.set_language("vi")


func _check_screen(screen: GameWindow, args: Dictionary) -> void:
	screen.args = args
	_host.add_child(screen)
	_check_window(screen, "%s %s %s" % [(screen.get_script() as GDScript).get_global_name(), args, I18n.locale])
	screen.free()


func _check_window(screen: GameWindow, title: String) -> void:
	check(screen.body.get_child_count() > 0, title + " is empty")
	for text: String in _texts(screen):
		check(not _known.has(text) and not text.contains("{"), "%s shows a raw key or parameter: %s" % [title, text])
	var window: Control = screen._window
	check(window.get_combined_minimum_size().x <= WIDTH, "%s is %d wide" % [title, window.get_combined_minimum_size().x])
	var primary: int = 0
	for button: Button in _buttons(screen.body):
		if button.theme_type_variation == "PrimaryButton":
			primary += 1
	check(primary <= 1, title + " has more than one primary button")


static func _texts(root: Node) -> PackedStringArray:
	var out: PackedStringArray = []
	if root is Label:
		out.append((root as Label).text)
	elif root is Button:
		out.append((root as Button).text)
	for child: Node in root.get_children():
		out.append_array(_texts(child))
	return out


static func _buttons(root: Node) -> Array[Button]:
	var out: Array[Button] = []
	if root is Button:
		out.append(root as Button)
	for child: Node in root.get_children():
		out.append_array(_buttons(child))
	return out


## Cỡ chữ lớn: màn cuộn được khi nội dung cao hơn khung; ở cỡ thường thì không, để chỗ tràn vẫn lộ ra khi kiểm.
func test_large_text_scrolls() -> void:
	var tall: VBoxContainer = UiKit.column()
	var row: Button = UiKit.button("x", func() -> void: pass)
	tall.add_child(row)
	var map: Control = Control.new()
	map.add_to_group(UiKit.KEEPS_DRAGS)
	tall.add_child(map)
	var fit: FitScroll = FitScroll.new(tall)
	fit.refresh()
	equal(fit.vertical_scroll_mode, ScrollContainer.SCROLL_MODE_DISABLED, "normal text keeps the layout")
	equal(UiKit.columns(4), 4, "normal text keeps the columns")
	Settings.set_text_scale(1.5)
	fit.refresh()
	equal(fit.vertical_scroll_mode, ScrollContainer.SCROLL_MODE_AUTO, "large text can scroll")
	equal(row.mouse_filter, Control.MOUSE_FILTER_PASS, "a drag that starts on a button scrolls")
	equal(map.mouse_filter, Control.MOUSE_FILTER_STOP, "a drawing keeps its own drags")
	equal(UiKit.columns(4), 3, "large text has fewer columns")
	equal(UiKit.columns(2), 1, "two columns become one")
	Settings.set_text_scale(1.0)
	fit.free()

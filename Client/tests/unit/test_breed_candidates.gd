extends TestCase


static func _adult(species: String) -> DragonState:
	var dragon := DragonState.new()
	dragon.id = "test-" + species
	dragon.species_id = species
	dragon.element = Catalog.p1().species(species).element
	dragon.age = DragonState.Age.ADULT
	dragon.health = 100
	dragon.satiety = 100
	dragon.energy = 100
	return dragon


func test_filter_counts_visible_candidates_instead_of_the_whole_herd() -> void:
	var previous: IslandState = Session.state
	var state: IslandState = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state
	Session.state = state
	state.genome_enabled = false
	state.account.tutorial_done = true
	var first: DragonState = _adult("DRG_001")
	state.dragons = [first, _adult("DRG_006")]
	var screen := BreedScreen.new()
	Session.add_child(screen)
	screen.open_dialog(screen._draw_filter)
	_expect_count(screen, 2, "no parent selected")
	screen._pick(first.id)
	_expect_count(screen, 0, "selected parent and incompatible family are both hidden")
	screen._families.append("FAM_001")
	screen.render()
	_expect_count(screen, 0, "filter matches only the selected parent")
	var resting: DragonState = _adult("DRG_002")
	resting.breed_ready_at = Session.server_now() + 600
	state.dragons.append(resting)
	screen.render()
	_expect_count(screen, 1, "resting dragon is visible with its reason after sync")
	screen._unpick(0)
	_expect_count(screen, 2, "both matching dragons are visible again")
	screen._clear_filter()
	_expect_count(screen, 3, "clearing the filter shows the full herd")
	screen.free()
	Session.state = previous


func _expect_count(screen: BreedScreen, count: int, reason: String) -> void:
	for button: Button in screen._dialog.find_children("*", "Button", true, false):
		if button.theme_type_variation == "PrimaryButton":
			equal(button.text, I18n.t("ui.dlist.show", {"n": str(count)}), reason)
			return
	check(false, "missing filter result button")

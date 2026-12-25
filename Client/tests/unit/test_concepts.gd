extends TestCase


func test_each_concept_has_a_place_and_words() -> void:
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	var young: DragonState = DragonState.new()
	young.id = "a"
	young.age = DragonState.Age.BABY
	var other: DragonState = DragonState.new()
	other.id = "b"
	state.dragons = [young, other]
	var met: Array[String] = []
	for place: String in ["pve_prep", "breed", "dragons"]:
		met.append_array(ConceptRules.around(place, "", null, state))
	for tab: String in ["overview", "skills", "genes", "evo"]:
		met.append_array(ConceptRules.around("dragon", tab, young, state))
	for concept: String in ConceptRules.ALL:
		check(met.has(concept), concept + " is never explained")
		check(I18n.has_key("ui.concept.%s.name" % concept) and I18n.has_key("ui.concept.%s.text" % concept), concept)


func test_silent_until_the_tutorial_is_done() -> void:
	var state: IslandState = IslandState.new()
	equal(ConceptRules.around("pve_prep", "", null, state).size(), 0)
	state.account.tutorial_done = true
	equal(ConceptRules.around("dragons", "", null, state).size(), 0, "one dragon has nothing to compare with")
	equal(ConceptRules.around("mail", "", null, state).size(), 0)

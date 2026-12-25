extends TestCase
## Dấu trên đầu rồng: ai có, và có dấu nào.


func _dragon(id: String, satiety: int, energy: int = 100, health: int = 100) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = id
	dragon.species_id = "DRG_001"
	dragon.satiety = satiety
	dragon.energy = energy
	dragon.health = health
	return dragon


func test_a_healthy_dragon_has_none() -> void:
	equal(MoodRules.sign_of(_dragon("a", 25, 20, PveRules.MIN_HEALTH), false), "")
	equal(MoodRules.sign_of(_dragon("a", 24, 5, 5), true), "hungry", "one sign each, hunger first")
	equal(MoodRules.sign_of(_dragon("a", 80, 19, 5), false), "tired")
	equal(MoodRules.sign_of(_dragon("a", 80, 80, PveRules.MIN_HEALTH - 1), false), "sick")
	equal(MoodRules.sign_of(_dragon("a", 80), true), "evolved")
	for id: String in ["hungry", "tired", "sick", "evolved"]:
		check(Art.sign_of(id) != null, "a picture for " + id)


func test_a_neglected_herd_shows_the_most_urgent_ones() -> void:
	var state: IslandState = IslandState.new()
	for i: int in 10:
		state.dragons.append(_dragon("tired%d" % i, 80, 5))
	for i: int in 10:
		state.dragons.append(_dragon("hungry%d" % i, 5))
	var shown: Dictionary[String, String] = DragonSigns.wanted(state, 0)
	equal(shown.size(), DragonSigns.MOST)
	equal(shown.values().count("hungry"), 10, "every hungry one is there")

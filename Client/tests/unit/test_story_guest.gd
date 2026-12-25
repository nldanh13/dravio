extends TestCase
## Nhân vật cốt truyện đứng trên đảo.


func _island(claimed: int) -> IslandState:
	var state: IslandState = IslandState.new()
	state.story_enabled = true
	state.account.tutorial_done = true
	var hall: BuildingState = BuildingState.new()
	hall.id = "hall"
	hall.type_id = IslandState.HQ
	hall.x = 30
	hall.y = 30
	state.buildings.append(hall)
	var left: int = claimed
	for chapter: StoryCatalog.Chapter in StoryCatalog.load_once().chapters:
		for quest: StoryCatalog.Quest in chapter.quests:
			if left > 0:
				state.quests.claimed[quest.id] = 1
				left -= 1
	return state


func test_each_chapter_brings_its_own_person() -> void:
	equal(StoryGuest.chapter_of(_island(0)), "CHP_001")
	equal(StoryGuest.chapter_of(_island(5)), "CHP_002")
	equal(StoryGuest.chapter_of(_island(19)), "CHP_004")
	equal(StoryGuest.chapter_of(_island(20)), "", "the last chapter is only a voice")
	equal(StoryGuest.chapter_of(_island(25)), "", "the story is over")
	var shut: IslandState = _island(0)
	shut.story_enabled = false
	equal(StoryGuest.chapter_of(shut), "", "the server has no story")


func test_the_guest_waits_on_free_ground_and_leaves_with_the_chapter() -> void:
	var state: IslandState = _island(0)
	var paths: IslandPaths = IslandPaths.new()
	paths.refresh(state)
	var dragons: Dictionary[String, DragonView] = {}
	var people: IslandPeople = IslandPeople.new(paths, dragons)
	var guest: StoryGuest = StoryGuest.new(paths, people)
	Session.add_child(people)
	Session.add_child(guest)
	guest.refresh(state, true)
	check(guest.person != null and paths.is_free(IslandPaths.cell_of(guest.person.position)), "someone stands on free ground")
	check(people.everyone().has(guest.person), "the island counts them")
	equal(guest._mark, null, "nothing to claim yet")
	var first: StoryCatalog.Quest = StoryCatalog.load_once().chapters[0].quests[0]
	state.quests.lifetime[first.event] = first.threshold
	guest.refresh(state, false)
	check(guest._mark != null, "a reward waits")
	guest.refresh(_island(20), false)
	equal(guest.person, null, "they went home")
	equal(people.guest, null)
	check(guest._mark == null, "and took the mark along")
	guest.free()
	people.free()

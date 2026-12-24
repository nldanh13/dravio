extends TestCase

const DAY: int = 86400


func test_the_calendar_matches_the_server() -> void:
	# Thứ Hai 25/01/2027, tuần đầu của mùa Xuân Rồng.
	var first: int = FestivalRules.week_at(1800835200)
	equal(FestivalRules.start_of(first), 1800835200, "a Monday, UTC")
	equal(range(-1, 5).map(func(i: int) -> String: return FestivalRules.event_of(first + i)),
		["EVT_SEASON_FAIR", "EVT_BUILD_FESTIVAL", "EVT_NURTURE_SEASON", "EVT_FAMILY_TRIAL", "EVT_SEASON_FAIR", "EVT_BUILD_FESTIVAL"], "they take turns")
	equal([-5, -1, 0, 3, 4, 51, 52].map(func(i: int) -> int: return FestivalRules.season_of(first + i)), [12, 13, 1, 1, 2, 13, 1], "thirteen seasons a year")
	equal(FestivalRules.name_of(first - 5), I18n.t("ui.fest.name.festival.4"), "a returning festival renames the fair")
	equal(FestivalRules.name_of(first - 1), I18n.t("ui.fest.name.EVT_SEASON_FAIR"), "an ordinary season does not")
	equal(FestivalRules.weekday(1800835200 + 6 * DAY + 100), 6, "Sunday closes the week")


func test_days_reach_the_milestones_once() -> void:
	var state: IslandState = IslandState.new()
	var book: FestivalRules.Book = state.festival
	book.week = FestivalRules.week_at(1800835200)
	book.enabled = true
	book.days = 0b1010101
	equal(FestivalRules.waiting_count(state), 0, "after the tutorial")
	state.account.tutorial_done = true
	equal(FestivalRules.marked_count(book), 4, "four days")
	equal(FestivalRules.waiting_count(state), 2, "two rewards")
	book.claimed = 1
	check(not FestivalRules.can_claim(book, 0) and FestivalRules.can_claim(book, 1) and not FestivalRules.can_claim(book, 2), "each once")
	book.enabled = false
	equal(FestivalRules.waiting_count(state), 0, "the server closed it")


func test_every_cosmetic_has_a_name_and_a_picture() -> void:
	var all: PackedStringArray = ["badge.brick", "badge.builder", "badge.warm", "badge.guest", "badge.stall"]
	for season: int in range(1, 14):
		check(Art.season(season) != null, "season %d" % season)
		for kind: String in ["badge.nest", "badge.knower", "frame.scaffold", "frame.season", "card.season"]:
			all.append("%s.%d" % [kind, season])
	for festival: int in range(1, 5):
		all.append("badge.festival.%d" % festival)
	for family: Catalog.Family in Catalog.p1().families:
		all.append("badge.family." + family.id)
	var names: Dictionary[String, bool] = {}
	for id: String in all:
		var name: String = FestivalRules.cosmetic_name(id)
		check(not name.contains("ui.") and not name.contains("{"), id + " is called " + name)
		names[name] = true
		var picture: Control = Showcase.picture(id, 90)
		check(picture is Showcase or (picture as TextureRect).texture != null, "a picture of " + id)
		picture.free()
	equal(names.size(), all.size(), "no two share a name")
	equal(Palette.SEASONS.size(), 13, "a colour each")

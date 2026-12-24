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
	var now: int = 1800835200 + 6 * DAY
	var state: IslandState = IslandState.new()
	var book: FestivalRules.Book = state.festival
	book.week = FestivalRules.week_at(now)
	book.enabled = true
	book.days = 0b1010101
	book.rewards = ["badge.brick", "frame.scaffold.1", "badge.builder"]
	equal(FestivalRules.waiting_count(state, now), 0, "after the tutorial")
	state.account.tutorial_done = true
	var track: FestivalRules.Track = FestivalRules.tracks(state, now)[0]
	equal(track.marked(), 4, "four days")
	equal(FestivalRules.waiting_count(state, now), 2, "two rewards")
	book.claimed = 1
	track = FestivalRules.tracks(state, now)[0]
	check(not track.can_claim(0) and track.can_claim(1) and not track.can_claim(2), "each once")
	book.enabled = false
	equal(FestivalRules.waiting_count(state, now), 0, "the server closed it")


func test_holidays_match_the_server() -> void:
	var day: Callable = func(date: String) -> int: return Time.get_unix_time_from_datetime_string(date) / DAY
	for row: Array in [["christmas.2026", "2026-12-21", 9, 4], ["new_year.2027", "2026-12-30", 5, 2], ["tet.2027", "2027-02-03", 8, 3], ["valentine.2027", "2027-02-12", 5, 2],
			["mid_autumn.2027", "2027-09-12", 7, 3], ["halloween.2027", "2027-10-26", 9, 4]] as Array[Array]:
		var first: int = day.call(row[1])
		var found: Array[FestivalRules.Holiday] = FestivalRules.holidays_between(first, first + 1)
		equal([found[0].id, found[0].first, found[0].length, found[0].need], [row[0], first, row[2], row[3]], row[0])
	equal(FestivalRules.holidays_between(day.call("2026-12-20"), day.call("2026-12-21")).size(), 0, "an ordinary day")
	var state: IslandState = IslandState.new()
	state.account.tutorial_done = true
	state.festival.enabled = true
	state.festival.week = FestivalRules.week_at(day.call("2026-12-25") * DAY)
	state.festival.holiday = "christmas.2026"
	state.festival.holiday_days = 0b11110
	state.festival.return_day = day.call("2026-12-20")
	state.festival.return_days = 0b1
	state.festival.return_rewards = ["badge.return", "card.season.11", "frame.season.11"]
	var now: int = day.call("2026-12-25") * DAY
	equal(FestivalRules.tracks(state, now).map(func(track: FestivalRules.Track) -> String: return track.id), ["week", "holiday", "return"], "side by side")
	equal(FestivalRules.waiting_count(state, now), 2, "the holiday and the first day back")
	equal(FestivalRules.tracks(state, now + 2 * DAY).size(), 2, "the week after coming back is over")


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
	for feast: Dictionary in Catalog.p1().festivals["holidays"]:
		check(Art.holiday(feast["id"]) != null and Palette.HOLIDAYS.has(feast["id"]), "holiday " + str(feast["id"]))
		all.append(("outfit.holiday." if feast["id"] in ["tet", "halloween", "christmas"] else "frame.holiday.") + str(feast["id"]))
		if feast["id"] not in ["new_year", "tet"]:
			all.append("badge.holiday." + str(feast["id"]))
	all.append_array(["badge.holiday.new_year.2027", "badge.holiday.new_year.2028", "badge.return", "badge.old_friend", "outfit.season.1", "outfit.season.12"])
	for animal: int in 12:
		all.append("badge.holiday.tet.%d" % animal)
	var names: Dictionary[String, bool] = {}
	for id: String in all:
		var name: String = FestivalRules.cosmetic_name(id)
		check(not name.contains("ui.") and not name.contains("{"), id + " is called " + name)
		names[name] = true
		var picture: Control = Showcase.picture(id, 90)
		check(picture is Showcase or (picture as TextureRect).texture != null, "a picture of " + id)
		check(FestivalRules.slot_of(id) != "outfit" or (picture.get_child(0) as TextureRect).texture != null, "an outfit for " + id)
		picture.free()
	equal(names.size(), all.size(), "no two share a name")
	equal(Palette.SEASONS.size(), 13, "a colour each")

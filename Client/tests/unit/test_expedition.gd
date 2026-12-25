extends TestCase

const NOW: int = 1_000_000


func test_every_place_has_a_name_and_a_way_there() -> void:
	var catalog: WorldCatalog = WorldCatalog.p2()
	equal(catalog.pois.size(), 24)
	equal(catalog.routes.size(), 26)
	for poi: WorldCatalog.Poi in catalog.pois:
		check(I18n.has_key("ui.world.name." + poi.id), poi.id)
		check(I18n.has_key("ui.world.kind." + poi.type), poi.type)
		check(I18n.has_key("ui.world.area.%d" % poi.area()), "area of " + poi.id)
		var path: PackedStringArray = catalog.path_to(poi.id)
		check(not path.is_empty() and path[0] == WorldCatalog.HOME and path[-1] == poi.id, "route to " + poi.id)
		check(Rect2(Vector2.ZERO, WorldMap.sheet_size()).grow(-60).has_point(WorldMap.place(poi.cell)), poi.id + " is on the map")
	equal(catalog.path_to("POI_005"), PackedStringArray(["POI_019", "POI_004", "POI_020", "POI_005"]))
	equal(ExpeditionRules.travel_seconds(catalog.poi("POI_001"), IslandState.new()), 240, "2 tiles at 30 tiles an hour")
	for id: String in ExpeditionRules.GUARDS:
		check(catalog.poi(id) != null and PveCatalog.p1().stage(ExpeditionRules.GUARDS[id]) != null, id)


func test_no_two_markers_share_a_touch_area() -> void:
	var pois: Array[WorldCatalog.Poi] = WorldCatalog.p2().pois
	for i: int in pois.size():
		for j: int in range(i + 1, pois.size()):
			var gap: Vector2 = (WorldMap.place(pois[i].cell) - WorldMap.place(pois[j].cell)).abs()
			check(maxf(gap.x, gap.y) >= WorldMarker.SIDE, "%s and %s" % [pois[i].id, pois[j].id])


func test_the_job_follows_what_is_known() -> void:
	var state: IslandState = _state()
	var berries: WorldCatalog.Poi = WorldCatalog.p2().poi("POI_001")
	var isle: WorldCatalog.Poi = WorldCatalog.p2().poi("POI_020")
	equal(ExpeditionRules.job_at(berries, state), ExpeditionRules.SCOUT)
	equal(ExpeditionRules.name_of(berries, state), I18n.t("ui.world.unknown"), "an unknown place keeps its name")
	state.world.discovered["POI_001"] = true
	state.world.discovered["POI_020"] = true
	equal(ExpeditionRules.job_at(berries, state), ExpeditionRules.GATHER)
	equal(ExpeditionRules.job_at(isle, state), ExpeditionRules.COMBAT)
	equal(ExpeditionRules.job_at(WorldCatalog.p2().poi("POI_005"), state), "", "HQ 4 is needed")
	check(ExpeditionRules.block(WorldCatalog.p2().poi("POI_005"), state, NOW).contains("4"), "says which level")
	equal(ExpeditionRules.suggested_place(state, NOW), "POI_001", "a known site comes before scouting")
	state.world.enabled = false
	check(not ExpeditionRules.is_waiting(state, NOW), "nothing is offered while the server keeps it closed")


func test_another_site_of_the_same_kind() -> void:
	var state: IslandState = _state()
	state.account.hq_level = 5
	check(ExpeditionRules.site_for("food", state, NOW) == null, "unknown places are not promised")
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		state.world.discovered[poi.id] = true
	equal(ExpeditionRules.site_for("food", state, NOW).id, "POI_001")
	var other: WorldCatalog.Poi = ExpeditionRules.site_for("food", state, NOW, "POI_001")
	check(other == null or other.resource == "food" and other.id != "POI_001", "never the same place")


func test_far_sites_need_prospecting() -> void:
	var state: IslandState = _state()
	state.account.hq_level = 10
	var crystal: WorldCatalog.Poi = WorldCatalog.p2().poi("POI_009")
	equal(ExpeditionRules.job_at(crystal, state), ExpeditionRules.SCOUT, "anyone may look")
	state.world.discovered["POI_009"] = true
	equal(ExpeditionRules.job_at(crystal, state), "")
	check(ExpeditionRules.block(crystal, state, NOW).contains(ResearchRules.name_of("TEC_011")), "says which research")
	state.research.levels["TEC_011"] = 1
	equal([ExpeditionRules.job_at(crystal, state), ExpeditionRules.block(crystal, state, NOW)], [ExpeditionRules.GATHER, ""])
	var slow: int = ExpeditionRules.travel_seconds(crystal, state)
	state.research.levels["TEC_020"] = 3
	equal(ExpeditionRules.travel_seconds(crystal, state), ceili(WorldCatalog.p2().length(WorldCatalog.p2().path_to("POI_009")) * 12000.0 / 115), "15% faster")
	check(ExpeditionRules.travel_seconds(crystal, state) < slow, "faster")
	equal(ResearchRules.effect_text(ExpeditionRules.SCAN, 2), I18n.t("ui.research.tiles", {"n": "2"}))


func test_teams_out_block_only_their_own_kind() -> void:
	var state: IslandState = _state()
	state.world.discovered["POI_001"] = true
	state.world.discovered["POI_003"] = true
	state.world.missions.append(_flight("POI_001", "food"))
	equal(ExpeditionRules.block(WorldCatalog.p2().poi("POI_001"), state, NOW), I18n.t("ui.world.busy_here"))
	equal(ExpeditionRules.block(WorldCatalog.p2().poi("POI_003"), state, NOW), I18n.t("ui.world.slots_full", {"n": "1", "m": "1"}))
	equal(ExpeditionRules.block(WorldCatalog.p2().poi("POI_002"), state, NOW), "", "scouting does not use a gathering slot")
	state.world.missions.append(_flight("POI_002", ""))
	equal(ExpeditionRules.block(WorldCatalog.p2().poi("POI_004"), state, NOW), I18n.t("ui.world.busy_scout"))
	state.account.hq_level = 8
	equal(ExpeditionRules.slots(state), 2)


func test_the_team_is_made_of_dragons_that_can_go() -> void:
	var state: IslandState = _state()
	equal(ExpeditionRules.suggested(ExpeditionRules.GATHER, state, NOW), PackedStringArray(["strong", "weak"]))
	equal(ExpeditionRules.suggested(ExpeditionRules.SCOUT, state, NOW), PackedStringArray(["weak"]))
	state.dragon("weak").energy = 39
	check(ExpeditionRules.dragon_block(state.dragon("weak"), NOW).contains("40"), "says how much energy is needed")
	equal(ExpeditionRules.suggested(ExpeditionRules.SCOUT, state, NOW), PackedStringArray(["strong"]))
	var task: DragonState.Task = DragonState.Task.new()
	task.kind = "expedition"
	task.end_at = NOW + 60
	state.dragon("strong").task = task
	equal(PveRules.blocked_key(state.dragon("strong"), NOW), "ui.prep.reason.away")
	check(ExpeditionRules.suggested(ExpeditionRules.GATHER, state, NOW).is_empty(), "nobody left")


func test_a_flight_moves_like_the_server_says() -> void:
	var flight: WorldState.Flight = _flight("POI_001", "food")
	equal(flight.phase(NOW), "outbound")
	equal(flight.progress(NOW + 120), 0.5)
	equal(flight.phase(NOW + 240), "working")
	equal(flight.gathered(NOW + 240 + 1800), 50)
	equal(flight.phase(NOW + 3840), "returning")
	equal(flight.progress(NOW + 3840 + 120), 0.5)
	equal(flight.phase(NOW + 4080), "completed")
	# Gọi về lúc mới đi nửa đường: quay đầu tại chỗ, không nhảy tới nơi.
	flight.return_at = NOW + 120
	flight.home_at = NOW + 240
	equal(flight.progress(NOW + 120), 0.5)
	equal(WorldMap.along(flight.path, 0.0), WorldMap.place(WorldCatalog.p2().poi(WorldCatalog.HOME).cell))
	equal(WorldMap.along(flight.path, 1.0), WorldMap.place(WorldCatalog.p2().poi("POI_001").cell))


func test_stock_counts_teams_and_refills() -> void:
	var state: IslandState = _state()
	var berries: WorldCatalog.Poi = WorldCatalog.p2().poi("POI_001")
	equal(state.world.stock(berries, NOW), 1200)
	state.world.missions.append(_flight("POI_001", "food"))
	equal(state.world.stock(berries, NOW + 240 + 1800), 1150)
	state.world.missions.clear()
	state.world.remaining["POI_001"] = 0
	state.world.respawn_at["POI_001"] = NOW + 100
	equal(state.world.stock(berries, NOW), 0)
	equal(state.world.refill_at("POI_001", NOW), NOW + 100)
	equal(state.world.stock(berries, NOW + 100), 1200, "full again")


func test_a_first_landing_says_what_was_found() -> void:
	var flight: WorldState.Flight = _flight("POI_021", "")
	flight.arrived = true
	check(not ExpeditionRules.result_text(flight, _state()).contains("+"), "no gift, no number")
	flight.gift_id = "gold"
	flight.gift = 1000
	check(ExpeditionRules.result_text(flight, _state()).contains(I18n.number(1000)), "the return says what was found")


func test_ruin_tiers_open_with_research_and_pay_once() -> void:
	var state: IslandState = _state()
	var gate: WorldCatalog.Poi = WorldCatalog.p2().poi("POI_021")
	equal(ExpeditionRules.ruins_at(gate).size(), 3)
	check(ExpeditionRules.ruins_at(WorldCatalog.p2().poi("POI_020")).is_empty(), "only the ruin has tiers")
	equal(ExpeditionRules.next_tier(gate, state), 1)
	equal(ExpeditionRules.stage_at(gate, 1), "PVE_013")
	for ruin: WorldCatalog.Ruin in ExpeditionRules.ruins_at(gate):
		check(PveCatalog.p1().stage(ruin.stage_id) != null and ruin.gold > 0, ruin.stage_id)
		check(ResearchCatalog.p2().tech(ruin.tech_id).playable, ruin.tech_id)
		check(not ExpeditionRules.is_ruin_open(ruin, state), "closed before its research")
	state.research.levels["TEC_021"] = 1
	equal(ExpeditionRules.next_tier(gate, state), 2)
	state.world.cleared["PVE_015"] = true
	equal(ExpeditionRules.next_tier(gate, state), 1, "nothing left to win")
	check(ExpeditionRules.preview_payload(gate, ["a"], ExpeditionRules.COMBAT, 2).ends_with("&tier=2"), "asks for the tier")
	check(not ExpeditionRules.preview_payload(gate, ["a"], ExpeditionRules.COMBAT).contains("tier"), "plain practice")


## Đi 4 phút, làm 1 giờ, về 4 phút.
static func _flight(poi_id: String, resource: String) -> WorldState.Flight:
	var flight: WorldState.Flight = WorldState.Flight.new()
	flight.id = "flight_" + poi_id
	flight.poi_id = poi_id
	flight.resource = resource
	flight.dragon_ids = ["strong"]
	flight.path = [WorldCatalog.HOME, poi_id]
	flight.start_at = NOW
	flight.arrive_at = NOW + 240
	flight.return_at = NOW + 3840
	flight.home_at = NOW + 4080
	flight.rate_tenths = 1000
	flight.cargo = 100
	return flight


func test_legs_add_up_to_the_whole_flight() -> void:
	var path: PackedStringArray = WorldCatalog.p2().path_to("POI_005")
	var legs: Array[ExpeditionRules.Leg] = ExpeditionRules.legs(path, 1104)
	equal(legs.size(), path.size() - 1)
	equal(legs[0].from, WorldCatalog.HOME)
	equal(legs[-1].to, "POI_005")
	var sum: int = 0
	for leg: ExpeditionRules.Leg in legs:
		sum += leg.seconds
		check(leg.tiles > 0.0 and leg.sea, "three flights over the sea (S72 §14.5)")
	equal(sum, 1104, "no second is lost to rounding")
	check(not WorldCatalog.p2().is_sea("POI_005", "POI_007"), "one long island")


static func _state() -> IslandState:
	var state: IslandState = IslandState.new()
	state.account.hq_level = 3
	state.account.tutorial_done = true
	state.world.enabled = true
	state.world.discovered[WorldCatalog.HOME] = true
	for id: String in ["weak", "strong"] as Array[String]:
		var dragon: DragonState = DragonState.new()
		dragon.id = id
		dragon.level = 9 if id == "strong" else 2
		dragon.age = DragonState.Age.ADULT
		dragon.energy = 100
		dragon.health = 100
		state.dragons.append(dragon)
	return state

extends TestCase


func test_the_day_wraps_without_a_jump() -> void:
	equal(SkyRules.MINUTES.size(), SkyRules.SUN.size())
	equal(SkyRules.MINUTES.size(), SkyRules.AMBIENT.size())
	equal(SkyRules.MINUTES.size(), SkyRules.SEA.size())
	equal(SkyRules.MINUTES.size(), SkyRules.LAMPS.size())
	var before: SkyRules.Look = SkyRules.look(0)
	for now: int in range(2, MoodRules.DAY + 2, 2):
		var look: SkyRules.Look = SkyRules.look(now)
		check(absf(look.sun.r - before.sun.r) < 0.01 and absf(look.sea.b - before.sea.b) < 0.01 and absf(look.lamps - before.lamps) < 0.01, "jump at %d" % now)
		before = look


func test_noon_is_the_scene_as_drawn_and_night_has_lamps() -> void:
	var noon: SkyRules.Look = SkyRules.look(40 * 60)
	check(noon.sun == Color.WHITE and noon.ambient == Color.WHITE and noon.sea == Color.WHITE and noon.lamps == 0.0, "noon")
	var night: SkyRules.Look = SkyRules.look(95 * 60)
	equal(night.lamps, 1.0)
	check(MoodRules.is_night(95 * 60) and night.ambient.get_luminance() > 0.4, "blue, not black")


func test_phases_match_the_server() -> void:
	var from: Dictionary[int, SkyRules.Phase] = {0: SkyRules.Phase.DAY, 74: SkyRules.Phase.DAY, 75: SkyRules.Phase.DUSK, 85: SkyRules.Phase.NIGHT, 109: SkyRules.Phase.NIGHT, 110: SkyRules.Phase.DAWN, 120: SkyRules.Phase.DAY}
	for minute: int in from:
		equal(SkyRules.phase(minute * 60), from[minute], str(minute))


func test_only_lanterns_glow() -> void:
	var lit: int = 0
	for kind: Catalog.DecorKind in Catalog.p1().decorations:
		lit += 1 if DecorModel.is_lantern(kind.id) else 0
	equal(lit, DecorRules.SETS.size())

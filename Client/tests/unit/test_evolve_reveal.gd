extends TestCase
## Thẻ trước và sau chỉ nêu những con số đã thật sự đổi.


func test_changes_list_only_what_moved() -> void:
	var node: Catalog.Evolution = EvolutionRules.branches("DRG_001")[0]
	var before: DragonState = _dragon("")
	var after: DragonState = _dragon(node.id)
	equal(EvolveReveal.changes(before, after).size(), 1, "without stats only the level cap is known")
	before.stats = _stats(100)
	after.stats = _stats(100)
	equal(EvolveReveal.changes(before, after).size(), 1, "a stat that did not move is not listed")
	after.stats = _stats(120)
	var lines: Array[PackedStringArray] = EvolveReveal.changes(before, after)
	equal(lines.size(), node.gains.size() + 1, "every raised stat and the level cap")
	equal(lines[0][1], "100 → 120")


func test_level_cap_line_matches_the_rules() -> void:
	var node: Catalog.Evolution = EvolutionRules.branches("DRG_001")[0]
	var before: DragonState = _dragon("")
	var last: PackedStringArray = EvolveReveal.changes(before, _dragon(node.id))[-1]
	var cap: int = EvolutionRules.level_cap(before)
	equal(last[1], "%d → %d" % [cap, cap + EvolutionRules.cap_bonus()])


func test_tapping_the_cocoon_skips_past_the_hidden_comparison() -> void:
	var previous := Settings.reduced_motion
	var paused := AudioManager._paused
	AudioManager.notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	Settings.reduced_motion = false
	var host := SubViewport.new()
	host.size = Vector2i(1280, 720)
	Settings.add_child(host)
	var reveal := EvolveReveal.new()
	reveal.args = {"before": _dragon(""), "after": _dragon(EvolutionRules.branches("DRG_001")[0].id)}
	host.add_child(reveal)
	# Thẻ so sánh trong suốt nằm trên nửa phải của kén.
	reveal._info.get_parent().notification(Container.NOTIFICATION_SORT_CHILDREN)
	reveal._info.notification(Container.NOTIFICATION_SORT_CHILDREN)
	var point := reveal._stage.get_global_rect().get_center() + Vector2(100, 0)
	var panel: PanelContainer = reveal._info.get_child(1)
	check(panel.get_global_rect().has_point(point) and reveal._info.modulate.a == 0.0, "hidden panel overlaps the cocoon")
	for down: bool in [true, false]:
		var tap := InputEventMouseButton.new()
		tap.position = point
		tap.button_index = MOUSE_BUTTON_LEFT
		tap.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
		tap.pressed = down
		host.push_input(tap, true)
	check(reveal._changed and not reveal._tween.is_running(), "tap reveals the new form")
	check(not reveal._skip.visible and reveal._info.modulate.a == 1.0, "show the comparison")
	for button: Button in reveal._info.get_child(-1).get_children():
		check(button.can_process() and button.get_mouse_filter_with_override() != Control.MOUSE_FILTER_IGNORE, "restore both actions")
	host.free()
	Settings.reduced_motion = previous
	if not paused:
		AudioManager.notification(Node.NOTIFICATION_APPLICATION_RESUMED)


static func _dragon(form: String) -> DragonState:
	var dragon: DragonState = DragonState.new()
	dragon.id = "D1"
	dragon.species_id = "DRG_001"
	dragon.rarity = "Common"
	dragon.form = form
	return dragon


static func _stats(value: int) -> DragonState.Stats:
	var stats: DragonState.Stats = DragonState.Stats.new()
	stats.hp = value
	stats.atk = value
	stats.def = value
	return stats

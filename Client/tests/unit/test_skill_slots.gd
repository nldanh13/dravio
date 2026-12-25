extends TestCase


func test_slot_actions_recheck_the_dragon_after_sync() -> void:
	var previous: IslandState = Session.state
	var state := IslandState.new()
	Session.state = state
	var dragon := DragonState.new()
	dragon.id = "one"
	dragon.level = 1
	var skill := DragonState.Skill.new()
	skill.id = "SKL_001"
	skill.slot = 1
	dragon.skills.append(skill)
	state.dragons.append(dragon)
	var window := DragonScreen.new()
	window.args = {"id": dragon.id}
	var tab := DragonSkillsTab.new(window, "")
	tab._picked = skill.id
	var drag: Dictionary = {"skill": skill.id, "dragon": dragon.id, "from": skill.slot}
	var empty: Button = tab._slot(dragon, 2, skill)
	check(not empty.disabled, "free dragon can move a skill into the second slot")
	check(tab._can_land(Vector2.ZERO, drag), "allow the original drag")
	check(not tab._can_land(Vector2.ZERO, {"skill": skill.id}), "a drag needs its source")
	var rejected: Array[String] = []
	var observe := func(reason: String) -> void: rejected.append(reason)
	Session.command_rejected.connect(observe)
	dragon.task = DragonState.Task.new()
	dragon.task.kind = "battle_reserved"
	empty.pressed.emit()
	empty.free()
	empty = tab._slot(dragon, 2, skill)
	check(empty.disabled, "empty slot is locked during battle preparation")
	empty.free()
	var occupied: Button = tab._slot(dragon, 1, skill)
	check(not occupied.disabled, "the equipped skill can still be inspected")
	occupied.free()
	var dialog := VBoxContainer.new()
	tab._draw_slot_dialog(dialog, dragon.id)
	var can_cancel: bool = false
	for button: Button in dialog.find_children("*", "Button", true, false):
		if button.text == I18n.t("ui.btn.cancel"):
			can_cancel = not button.disabled
		else:
			check(button.disabled, "no slot change from an open dialog")
	check(can_cancel, "the player can still close the dialog")
	dialog.free()
	check(not tab._can_land(Vector2.ZERO, drag), "busy after drag started")
	tab._drop_out(Vector2.ZERO, drag)
	dragon.task = null
	check(tab._can_land(Vector2.ZERO, drag), "can drag again after returning to the island")
	skill.slot = 2
	check(not tab._can_land(Vector2.ZERO, drag), "slot changed during drag")
	tab._drop_out(Vector2.ZERO, drag)
	skill.slot = 1
	var other: Dictionary = drag.duplicate()
	other["dragon"] = "two"
	check(not tab._can_land(Vector2.ZERO, other), "a different dragon cannot receive the drop")
	tab._land_on(Vector2.ZERO, other, 2)
	state.dragons.clear()
	check(not tab._can_land(Vector2.ZERO, drag), "dragon left the active herd")
	tab._land_on(Vector2.ZERO, drag, 2)
	equal(rejected.size(), 0, "stale actions never call Session.send")
	Session.command_rejected.disconnect(observe)
	window.free()
	Session.state = previous

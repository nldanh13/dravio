extends TestCase
## Vòng nút gợi ý trên đầu con rồng vừa chạm.

const PranksTest := preload("res://tests/unit/test_dragon_pranks.gd")


func _menu(scene: PranksTest.Scene, card: BottomCard) -> DragonMenu:
	scene.host.add_child(card)
	card.show()
	var menu := DragonMenu.new(scene.camera, scene.pranks, card)
	scene.host.add_child(menu)
	return menu


func test_only_offers_what_the_dragon_can_do_now() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := PranksTest.Scene.new()
	var one := scene.add("DRG_006", Vector3.ZERO)
	equal(scene.pranks.offers(one), PackedStringArray(["stroke", "show_off", "bathe"]), "nobody near to tease")
	var other := scene.add("DRG_001", Vector3(2.6, 0, 0))
	equal(scene.pranks.offers(one), PackedStringArray(["stroke", "show_off", "tease", "bathe"]), "a friend is near")
	one.mood = MoodRules.Mood.ASLEEP
	equal(scene.pranks.offers(one), PackedStringArray(["stroke"]), "asleep: only a gentle stroke")
	one.mood = MoodRules.Mood.FREE
	scene.pranks.start(other, one)
	check(scene.pranks.offers(one).is_empty(), "busy in a prank")
	scene.pranks._stop()
	Settings.reduced_motion = true
	equal(scene.pranks.offers(one), PackedStringArray(["stroke"]), "reduced motion")
	scene.host.free()
	Settings.reduced_motion = before


func test_buttons_follow_the_dragon_and_close_with_the_card() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := PranksTest.Scene.new()
	var one := scene.add("DRG_006", Vector3.ZERO)
	scene.add("DRG_001", Vector3(2.6, 0, 0))
	var card := BottomCard.new()
	var menu := _menu(scene, card)
	menu.open(one)
	check(menu.visible, "opens")
	equal(menu.get_child_count(), 4, "one button for each trick")
	for node: Node in menu.get_children():
		var button := node as Button
		check(button != null and not button.accessibility_name.is_empty(), "%s can be read aloud" % node.name)
	var spot := (menu.get_child(0) as Control).position
	one.position.x += 1.0
	menu._follow()
	check((menu.get_child(0) as Control).position != spot, "follows the dragon")
	card.hide()
	menu._process(0.1)
	check(not menu.visible, "closes with the card")
	card.show()
	menu.open(one)
	scene.herd.erase(one.dragon_id)
	one.free()
	menu._process(0.1)
	check(not menu.visible, "closes when the dragon leaves")
	scene.host.free()
	Settings.reduced_motion = before


func test_each_button_does_its_trick() -> void:
	var before := Settings.reduced_motion
	Settings.reduced_motion = false
	var scene := PranksTest.Scene.new()
	var one := scene.add("DRG_006", Vector3.ZERO)
	var friend := scene.add("DRG_001", Vector3(2.6, 0, 0))
	var card := BottomCard.new()
	var menu := _menu(scene, card)
	menu.open(one)
	(menu.get_node("stroke") as Button).pressed.emit()
	check(one.clips().current_animation in ["happy", "stretch"] and card.visible, "enjoys it, card stays")
	(menu.get_node("show_off") as Button).pressed.emit()
	equal(one.clips().current_animation, "breathe", "shows its breath")
	friend._gesture_ends = 0
	(menu.get_node("tease") as Button).pressed.emit()
	check(not card.visible, "card makes room")
	check(scene.pranks.is_busy() or one._is_walking(), "sneaks up or starts at once")
	scene.pranks._stop()
	one._halt()
	one._walk = null
	scene.pranks.ask(one, "bathe")
	check(one.held and scene.pranks.is_busy(), "off to the sea")
	var swam: Array[bool] = [false]
	scene.finish(func() -> void:
		var dip := DragonDip.of(one)
		swam[0] = swam[0] or dip != null and dip.phase == DragonDip.Phase.SWIM)
	check(swam[0] and not one.held, "swims and comes back")
	scene.host.free()
	Settings.reduced_motion = before

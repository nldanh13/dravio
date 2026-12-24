extends "res://tests/ui_walk.gd"
## Trên đảo P1 mới, hồ sơ rồng phải dùng được cả khi tab tiến hóa bị ẩn.


func _profile() -> void:
	Router.open("dragons")
	await _wait(0.2)
	await _press_named(Session.state.dragons[0].display_name(I18n.locale))
	await _until(func() -> bool: return Router.current() == "dragon" and Session.state.quests.daily.has(DragonScreen.VISIT), "Dragon profile did not record a visit")
	await _shot("screen_dragon")
	var evolution: String = I18n.t("ui.dprof.tab.evo")
	if _find(func(node: Node) -> bool: return node is Button and node.text == evolution and node.is_visible_in_tree()) != null:
		_fail("Evolution tab visible on a new P1 island")
	for tab: String in ["overview", "skills", "gear", "genes"]:
		await _press(I18n.t("ui.dprof.tab." + tab))
		await _wait(0.1)
	if not _has_heading("ui.gene.elements"):
		_fail("Missing elements section on the Genes tab")
	if _has_heading("ui.gene.personality"):
		_fail("Personality section visible on a new P1 island")
	Router.back()
	if Router.current() != "dragons":
		_fail("Back did not return to the dragon list")
	Router.back()


func _has_heading(key: String) -> bool:
	var heading: String = I18n.t(key)
	return _find(func(node: Node) -> bool: return node is Label and node.text == heading and node.is_visible_in_tree()) != null

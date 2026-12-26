extends TestCase


func test_filters_keep_the_detail_and_selected_cell_in_sync() -> void:
	var previous: IslandState = Session.state
	var state := IslandState.new()
	var owned := DragonState.new()
	owned.id = "wood"
	owned.species_id = "DRG_001"
	state.dragons.append(owned)
	state.codex_seen["DRG_006"] = true
	Session.state = state
	var book := CodexScreen.new()
	Session.add_child(book)
	_selection(book, "DRG_001", true, "first render")
	book._next_element() # Mộc
	book._next_element() # Lửa
	_selection(book, "DRG_006", false, "only a seen species matches")
	book._next_family() # Lâm long không có loài Lửa đã gặp.
	_selection(book, "", false, "no matches")
	book._next_element() # Bỏ lọc nguyên tố.
	_selection(book, "DRG_001", true, "family only")
	book._pick("DRG_003")
	_selection(book, "DRG_003", false, "unknown shadow")
	book._next_rarity() # Loài chưa gặp không khớp độ hiếm.
	_selection(book, "DRG_001", true, "rarity removes the shadow")
	book._next_rarity()
	book._pick("DRG_002")
	book.render()
	_selection(book, "DRG_002", false, "keep an explicit choice on refresh")
	book._next_family()
	_selection(book, "DRG_006", false, "switch to another family")
	book.free()
	Session.state = previous


func _selection(book: CodexScreen, id: String, can_view: bool, step: String) -> void:
	var marked: PackedStringArray = []
	var view: bool = false
	for button: Button in book.body.find_children("*", "Button", true, false):
		if button.theme_type_variation == "CellButton" and button.button_pressed:
			marked.append(button.accessibility_name)
		if button.text == I18n.t("ui.codex.view_dragons"):
			view = true
	equal(book._picked, id, step + " detail")
	equal(view, can_view, step + " view dragons")
	if id.is_empty():
		check(marked.is_empty(), step + " no selection")
		equal(book.body.find_children("*", "ScrollContainer", true, false).size(), 1, step + " only the list remains")
	else:
		var species: Catalog.Species = Catalog.p1().species(id)
		var name: String = CodexScreen._name(species, CodexRules.status(id, Session.state))
		equal(marked, PackedStringArray([name]), step + " selected cell")

class_name BuildScreen
extends GameWindow

signal chosen(def: Catalog.Building)
signal roads_wanted


func _init() -> void:
	super("ui.catalog.title")


func _chip_text() -> String:
	return I18n.t("ui.catalog.builders", {"free": str(Session.state.free_builders()), "total": str(Session.state.account.builders_owned)})


func _spends() -> Array[String]:
	return ["gold", "wood", "stone"]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var grid: GridContainer = GridContainer.new()
	grid.columns = 3
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	# Xây được lên trước, rồi thiếu điều kiện tạm thời, cuối cùng là khóa hoặc đủ số.
	var groups: Array[Array] = [[], [], []]
	for def: Catalog.Building in Catalog.p1().buildings:
		if def.prebuilt or not BuildRules.is_open(def, state):
			continue
		var error: String = BuildRules.build_error(def, state)
		groups[0 if error.is_empty() else 2 if error == "HQ_LOCKED" or error == "MAX_OWNED" else 1].append(_card(def, error, state))
	if RoadRules.is_open(state):
		groups[1].append(_road_card(state))
	for group: Array in groups:
		for card: Control in group:
			grid.add_child(card)
	body.add_child(keep_scroll("buildings", grid))


func _card(def: Catalog.Building, error: String, state: IslandState) -> Control:
	var owned: int = state.count_of_type(def.id)
	var locked: bool = error == "HQ_LOCKED" or error == "MAX_OWNED"
	var content: HBoxContainer = UiKit.row(12)
	var art: TextureRect = UiKit.image(Art.building(def.id), 112)
	art.modulate = Color(0.75, 0.72, 0.68, 0.8) if locked else Color.WHITE
	content.add_child(art)
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	var title: Label = UiKit.label(I18n.name_of(def.name), "HeadingLabel")
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	title.custom_minimum_size.x = 150
	info.add_child(title)
	var action: Button = UiKit.button(I18n.t("ui.catalog.build"), chosen.emit.bind(def))
	action.disabled = not error.is_empty()
	match error:
		"MAX_OWNED":
			info.add_child(UiKit.label(I18n.t("ui.catalog.built", {"a": str(owned), "b": str(def.max_instances)}), "SoftLabel"))
			action.text = I18n.t("ui.catalog.full")
		"HQ_LOCKED":
			var need: int = def.unlock_hq if owned == 0 else def.second_hq
			action.text = I18n.t("ui.catalog.locked", {"n": str(need)})
		_:
			var cost: Dictionary[String, int] = def.build_cost(owned)
			info.add_child(UiKit.label(I18n.t("ui.catalog.free"), "NumberLabel") if cost.is_empty() else UiKit.amounts(cost, state))
			if error == "NO_BUILDER":
				info.add_child(UiKit.paragraph(I18n.error_text(error), "ErrorLabel"))
	return _finish(content, info, action)


## Đường lát theo ô nên mở chế độ vẽ thay vì đặt một vật (S24 §1.2).
func _road_card(state: IslandState) -> Control:
	var era: int = ResearchRules.era(state)
	var content: HBoxContainer = UiKit.row(12)
	content.add_child(Glyph.new("road", Color("ad976f"), 112))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.label(RoadRules.name_of(era), "HeadingLabel"))
	var cost: HBoxContainer = UiKit.amounts({"gold": Catalog.p1().road_prices[era - 1]}, state)
	cost.add_child(UiKit.label(I18n.t("ui.road.each"), "SoftLabel"))
	info.add_child(cost)
	return _finish(content, info, UiKit.button(I18n.t("ui.road.lay"), roads_wanted.emit))


func _finish(content: HBoxContainer, info: VBoxContainer, action: Button) -> Control:
	info.add_child(UiKit.flexible(action))
	content.add_child(info)
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	card.custom_minimum_size.y = 172
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card

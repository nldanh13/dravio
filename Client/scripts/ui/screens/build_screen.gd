class_name BuildScreen
extends GameWindow

signal chosen(def: Catalog.Building)


func _init() -> void:
	super("ui.catalog.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	body.add_child(UiKit.label(I18n.t("ui.catalog.builders", {"free": str(state.free_builders()), "total": str(state.account.builders_owned)}), "SoftLabel"))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 3
	# Xây được lên trước, rồi thiếu điều kiện tạm thời, cuối cùng là khóa hoặc đủ số.
	var groups: Array[Array] = [[], [], []]
	for def: Catalog.Building in Catalog.p1().buildings:
		if def.prebuilt:
			continue
		var error: String = BuildRules.build_error(def, state)
		groups[0 if error.is_empty() else 2 if error == "HQ_LOCKED" or error == "MAX_OWNED" else 1].append(_card(def, error, state))
	for group: Array in groups:
		for card: Control in group:
			grid.add_child(card)
	body.add_child(UiKit.scroll(grid))


func _card(def: Catalog.Building, error: String, state: IslandState) -> Control:
	var owned: int = state.count_of_type(def.id)
	var content: HBoxContainer = UiKit.row(14)
	content.add_child(UiKit.image(Art.building(def.id), 120))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.label(I18n.name_of(def.name), "HeadingLabel"))
	var action: Button = UiKit.button(I18n.t("ui.catalog.build"), chosen.emit.bind(def))
	action.disabled = not error.is_empty()
	match error:
		"MAX_OWNED":
			info.add_child(UiKit.label(I18n.t("ui.catalog.built", {"a": str(owned), "b": str(def.max_instances)}), "SoftLabel"))
			action.text = I18n.t("ui.catalog.full")
		"HQ_LOCKED":
			var need: int = def.unlock_hq if owned == 0 else def.second_hq
			info.add_child(UiKit.label(I18n.t("ui.reason.hq", {"n": str(need)}), "SoftLabel"))
			action.text = I18n.t("ui.catalog.locked", {"n": str(need)})
		_:
			var cost: Dictionary[String, int] = def.build_cost(owned)
			info.add_child(UiKit.label(I18n.t("ui.catalog.free"), "NumberLabel") if cost.is_empty() else UiKit.amounts(cost, state))
			if error == "NO_BUILDER":
				info.add_child(UiKit.label(I18n.error_text(error), "ErrorLabel"))
	info.add_child(action)
	content.add_child(info)
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card

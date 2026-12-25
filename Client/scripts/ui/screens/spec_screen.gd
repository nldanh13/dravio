class_name SpecScreen
extends GameWindow
## Hai chuyên môn của một công trình cạnh nhau; chạm để xem giá, một nút để chọn hoặc đổi (S23 §7).

var _picked: String = ""


func _init() -> void:
	super("ui.spec.title")


func _building() -> BuildingState:
	return Session.state.building(str(args.get("id", "")))


func _title_text() -> String:
	var building: BuildingState = _building()
	return I18n.t("ui.spec.title") if building == null else "%s · %s" % [I18n.t("ui.spec.title"), I18n.name_of(Catalog.p1().building(building.type_id).name)]


func _spends() -> Array[String]:
	var building: BuildingState = _building()
	var out: Array[String] = []
	if building != null:
		out.assign(SpecRules.price(building, Session.state).keys())
	return out


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var building: BuildingState = _building()
	if building == null or not SpecRules.is_open(building, state):
		body.add_child(UiKit.empty(Glyph.new("clock", Palette.PLANK, 110), I18n.t("error.FEATURE_LOCKED")))
		return
	var item: BuildingSpec = state.specs.get(building.id)
	var choices: Array[ResearchCatalog.Specialization] = SpecRules.options(building.type_id)
	if _picked.is_empty() or item != null and _picked == item.id:
		_picked = choices[1 if item != null and item.id == choices[0].id else 0].id
	var line: HBoxContainer = UiKit.row(16)
	line.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(line)
	for choice: ResearchCatalog.Specialization in choices:
		line.add_child(UiKit.share(_card(choice, building, item, state), 1))
	if item != null and not item.next_id.is_empty():
		_changing(item, building)
	else:
		_offer(building, item, state)


func _card(choice: ResearchCatalog.Specialization, building: BuildingState, item: BuildingSpec, state: IslandState) -> Control:
	var used: bool = item != null and item.id == choice.id
	var busy: bool = item != null and not item.next_id.is_empty()
	var content: VBoxContainer = UiKit.column(8)
	content.alignment = BoxContainer.ALIGNMENT_CENTER
	var icon: Control = _icon(choice.effect, building)
	icon.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	content.add_child(icon)
	var head: HBoxContainer = UiKit.row(8)
	head.alignment = BoxContainer.ALIGNMENT_CENTER
	if used:
		head.add_child(Glyph.new("check", Palette.MOSS, 34))
	head.add_child(UiKit.label(SpecRules.name_of(choice.id), "HeadingLabel"))
	content.add_child(head)
	content.add_child(UiKit.centred(SpecRules.effect_text(choice, SpecRules.tier(state)), "NumberLabel"))
	var outcome: String = I18n.t("ui.spec.used") if used else SpecRules.outcome(building, choice, state)
	if not outcome.is_empty():
		content.add_child(UiKit.centred(outcome, "SoftLabel"))
	if SpecRules.tier(state) == 0:
		content.add_child(UiKit.centred(I18n.t("ui.spec.later", {"n": str(SpecRules.second_tier_hq()), "effect": SpecRules.effect_text(choice, 1)}), "SoftLabel"))
	var cell: Button = UiKit.cell(content, _pick.bind(choice.id), choice.id == _picked and not busy, 16)
	cell.disabled = used or busy
	cell.accessibility_name = SpecRules.name_of(choice.id)
	return cell


static func _icon(effect: String, building: BuildingState) -> Control:
	match effect:
		"production_pct": return UiKit.image(Art.resource_icon(Catalog.p1().building(building.type_id).produces), 84)
		"buffer_hours": return UiKit.image(Art.building("BLD_008"), 96)
		"egg_storage_add": return Glyph.new("egg", Palette.PLANK, 84)
		_: return Glyph.new("clock", Palette.PLANK, 84)


func _pick(id: String) -> void:
	_picked = id
	render()


## Giá, thời gian và nút, ngay dưới hai thẻ.
func _offer(building: BuildingState, item: BuildingSpec, state: IslandState) -> void:
	var first: bool = item == null
	var hours: String = I18n.t("ui.spec.hours", {"n": str(SpecRules.change_seconds(state) / 3600)})
	if first:
		body.add_child(UiKit.centred(I18n.t("ui.spec.first", {"p": str(ResearchCatalog.p2().change_cost_percent), "t": hours}), "SoftLabel"))
	else:
		var cost: HBoxContainer = UiKit.amounts(SpecRules.price(building, state), state)
		cost.alignment = BoxContainer.ALIGNMENT_CENTER
		cost.add_child(UiKit.label(I18n.t("ui.bld.time", {"t": hours}), "SoftLabel"))
		body.add_child(cost)
		body.add_child(UiKit.centred(I18n.t("ui.spec.keeps", {"name": SpecRules.name_of(item.id)}), "SoftLabel"))
	var ok: Button = UiKit.button(I18n.t("ui.spec.choose" if first else "ui.spec.change", {"name": SpecRules.name_of(_picked)}), _ask.bind(building.id), "PrimaryButton")
	ok.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	ok.disabled = not SpecRules.can_pay(building, state)
	body.add_child(ok)


func _ask(building_id: String) -> void:
	var picked: String = _picked
	confirm(I18n.t("ui.spec.ask", {"name": SpecRules.name_of(picked)}), func(column: VBoxContainer) -> void:
		var state: IslandState = Session.state
		var building: BuildingState = state.building(building_id)
		if building == null or SpecRules.current(building_id, state) == picked:
			close_dialog.call_deferred()
			return
		var hours: String = I18n.t("ui.spec.hours", {"n": str(SpecRules.change_seconds(state) / 3600)})
		if SpecRules.current(building_id, state).is_empty():
			column.add_child(UiKit.paragraph(I18n.t("ui.spec.first", {"p": str(ResearchCatalog.p2().change_cost_percent), "t": hours}), "SoftLabel"))
			return
		var cost: HBoxContainer = UiKit.amounts(SpecRules.price(building, state), state)
		cost.alignment = BoxContainer.ALIGNMENT_CENTER
		column.add_child(cost)
		column.add_child(UiKit.centred(I18n.t("ui.bld.time", {"t": hours}), "SoftLabel")), I18n.t("ui.spec.confirm"), func() -> bool:
		return Session.send(SpecRules.CHOOSE, building_id, "spec=" + picked))


func _changing(item: BuildingSpec, building: BuildingState) -> void:
	var span: int = maxi(1, item.end_at - item.start_at)
	body.add_child(UiKit.centred(I18n.t("ui.spec.changing", {"name": SpecRules.name_of(item.next_id), "old": SpecRules.name_of(item.id)}), "SoftLabel"))
	var bar: ProgressBar = UiKit.bar(0.0, " ")
	var caption: Label = bar.get_child(0)
	count_down(item.end_at, func(left: int) -> void:
		bar.value = 1.0 - float(left) / span
		caption.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
	body.add_child(bar)
	var stop: Button = UiKit.button(I18n.t("ui.spec.cancel"), _ask_cancel.bind(building.id))
	stop.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	body.add_child(stop)


func _ask_cancel(building_id: String) -> void:
	open_dialog(func(column: VBoxContainer) -> void:
		var item: BuildingSpec = Session.state.specs.get(building_id)
		if item == null or item.next_id.is_empty():
			close_dialog.call_deferred()
			return
		column.add_child(UiKit.centred(I18n.t("ui.spec.cancel_title"), "TitleLabel"))
		column.add_child(UiKit.centred(I18n.t("ui.bld.cancel.body"), "NumberLabel"))
		var half: Dictionary[String, int] = {}
		for resource: String in item.cost:
			half[resource] = item.cost[resource] / 2
		var back: HBoxContainer = UiKit.amounts(half)
		back.alignment = BoxContainer.ALIGNMENT_CENTER
		column.add_child(back)
		var line: HBoxContainer = UiKit.row(20)
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(UiKit.button(I18n.t("ui.spec.cancel"), func() -> void:
			if Session.send(SpecRules.CANCEL, building_id, ""):
				close_dialog()))
		line.add_child(UiKit.button(I18n.t("ui.btn.keep"), close_dialog, "PrimaryButton"))
		column.add_child(line))

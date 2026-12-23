class_name DragonListScreen
extends GameWindow


func _init() -> void:
	super("ui.dlist.title")


func _title_text() -> String:
	return I18n.t(title_key, {"n": str(Session.state.dragons.size()), "cap": str(Session.state.active_cap)})


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if state.dragons.is_empty():
		body.add_child(UiKit.label(I18n.t("ui.godot.empty_dragons"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
		return
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	for dragon: DragonState in state.dragons:
		grid.add_child(_card(dragon))
	body.add_child(UiKit.scroll(grid))


func _card(dragon: DragonState) -> Control:
	var content: HBoxContainer = UiKit.row(16)
	content.add_child(UiKit.image(Art.species(dragon.species_id), 120))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.label(dragon.display_name(I18n.locale), "HeadingLabel"))
	info.add_child(UiKit.label(BottomCard.dragon_line(dragon), "SoftLabel"))
	info.add_child(BottomCard.satiety_bar(dragon))
	content.add_child(info)
	var feed: Button = UiKit.button(I18n.t("ui.btn.feed" if dragon.satiety < 100 else "ui.reason.full"), Session.send.bind("UI_dragon_profile_feed", dragon.id, ""))
	feed.disabled = dragon.satiety >= 100
	feed.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	content.add_child(feed)
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card

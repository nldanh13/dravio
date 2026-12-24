class_name LayoutScreen
extends GameWindow
## Bố cục đảo (S20, D03.21–26): xem năm ô, lưu đảo hiện tại vào ô khác và đổi qua lại.

const COLUMNS: int = 2
const MAP_SIDE: float = 168.0


func _init() -> void:
	super("ui.layout.title")


func _chip_text() -> String:
	return I18n.t("ui.layout.using", {"n": str(Session.state.layout_active)})


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var wait: int = LayoutRules.ready_at(state, Session.server_now())
	var note: Label = UiKit.paragraph(I18n.t("ui.layout.note"), "SoftLabel")
	body.add_child(note)
	if wait > 0:
		count_down(wait, func(left: int) -> void:
			note.text = I18n.t("ui.layout.wait", {"t": I18n.countdown(left)}))
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(COLUMNS)
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	for slot: int in range(1, LayoutRules.count() + 1):
		grid.add_child(_card(slot, state, wait > 0))
	body.add_child(keep_scroll("layouts", grid))


func _card(slot: int, state: IslandState, waiting: bool) -> Control:
	var plan: LayoutRules.Plan = LayoutRules.plan(slot, state)
	var line: HBoxContainer = UiKit.row(14)
	line.add_child(LayoutMap.new(plan, state, MAP_SIDE))
	var info: VBoxContainer = UiKit.column(8)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.trimmed(UiKit.label(_name(slot), "HeadingLabel")))
	line.add_child(info)
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	if slot == state.layout_active:
		info.add_child(UiKit.paragraph(I18n.t("ui.layout.active"), "SoftLabel"))
		return card
	if not LayoutRules.is_unlocked(slot, state):
		info.add_child(UiKit.paragraph(I18n.t("ui.reason.hq", {"n": str(LayoutRules.unlock_hq(slot))}), "SoftLabel"))
		return card
	if plan == null:
		info.add_child(UiKit.paragraph(I18n.t("ui.layout.empty"), "SoftLabel"))
		info.add_child(UiKit.flexible(_named(UiKit.button(I18n.t("ui.layout.save"), Session.send.bind(LayoutRules.SAVE, str(slot), "")), slot)))
		return card
	var act: Button = UiKit.flexible(_named(UiKit.button(I18n.t("ui.layout.use"), _ask_use.bind(slot)), slot))
	act.disabled = waiting
	info.add_child(act)
	var change: HBoxContainer = UiKit.row(8)
	change.add_child(UiKit.flexible(_named(UiKit.button(I18n.t("ui.layout.edit"), Router.open.bind("layout_edit", {"slot": slot})), slot), 80))
	change.add_child(UiKit.flexible(_named(UiKit.button(I18n.t("ui.layout.replace"), _ask_replace.bind(slot)), slot), 100))
	info.add_child(change)
	return card


static func _name(slot: int) -> String:
	return I18n.t("ui.layout.name", {"n": str(slot)})


static func _named(button: Button, slot: int) -> Button:
	button.accessibility_name = "%s: %s" % [button.text, _name(slot)]
	return button


func _ask_use(slot: int) -> void:
	confirm(I18n.t("ui.layout.use_title", {"name": _name(slot)}), func(column: VBoxContainer) -> void:
		var newer: int = LayoutRules.newer(slot, Session.state)
		column.add_child(UiKit.centred(I18n.t("ui.layout.use_keep", {"name": _name(Session.state.layout_active)})))
		if newer > 0:
			column.add_child(UiKit.centred(I18n.t("ui.layout.use_newer", {"n": str(newer)})))
		column.add_child(UiKit.centred(I18n.t("ui.layout.use_blocked"), "SoftLabel")),
	I18n.t("ui.layout.use"), func() -> bool:
		if not Session.send(LayoutRules.ACTIVATE, str(slot), ""):
			return false
		Router.clear.call_deferred()
		return true)


func _ask_replace(slot: int) -> void:
	confirm(I18n.t("ui.layout.replace_title", {"name": _name(slot)}), func(column: VBoxContainer) -> void:
		column.add_child(UiKit.centred(I18n.t("ui.layout.replace_note"))),
	I18n.t("ui.layout.replace"), Session.send.bind(LayoutRules.SAVE, str(slot), ""))

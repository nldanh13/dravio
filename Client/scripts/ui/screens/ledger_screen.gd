class_name LedgerScreen
extends SmallWindow
## Số chính xác của từng tài nguyên, vì thanh trên đảo chỉ ghi số rút gọn.

## Người chơi muốn xem Kho trên đảo.
signal storage_wanted(building_id: String)

const STORAGE: String = "BLD_008"


func _init() -> void:
	super("ui.ledger.title")


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 12)
	for id: String in Hud.RESOURCES:
		if id == "crystal" and state.account.hq_level < Hud.CRYSTAL_HQ:
			continue
		var line: HBoxContainer = UiKit.row(12)
		line.add_child(UiKit.image(Art.resource_icon(id), 44))
		line.add_child(UiKit.caption(I18n.t("res." + id), UiKit.label(I18n.number(state.balance(id)), "HeadingLabel")))
		var card: PanelContainer = UiKit.panel("CardPanel", line)
		card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		grid.add_child(card)
	body.add_child(grid)
	var storage: BuildingState = state.building_of_type(STORAGE)
	if storage == null:
		return
	var foot: HBoxContainer = UiKit.row(16)
	foot.add_child(UiKit.paragraph(I18n.t("ui.ledger.protect_hint"), "SoftLabel", 200))
	foot.add_child(UiKit.button(I18n.t("ui.ledger.to_storage"), storage_wanted.emit.bind(storage.id)))
	body.add_child(foot)

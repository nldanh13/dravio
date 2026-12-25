class_name HerdShowScreen
extends GameWindow
## Chọn con nào hiện trên đảo ([HerdShow]). Chạm một ô để hiện hoặc ẩn; ô đang hiện có dấu ✓.

var _refused: bool = false


func _init() -> void:
	super("ui.show.title")


func _chip_text() -> String:
	return "%d/%d" % [HerdShow.shown(Session.state).size(), mini(HerdShow.most(), maxi(Session.state.active_cap, Session.state.dragons.size()))]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	body.add_child(UiKit.paragraph(I18n.t("ui.show.note"), "SoftLabel"))
	var shown: PackedStringArray = HerdShow.shown(state)
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(6)
	grid.add_theme_constant_override("h_separation", 10)
	grid.add_theme_constant_override("v_separation", 10)
	for dragon: DragonState in state.dragons:
		grid.add_child(_cell(dragon, shown.has(dragon.id)))
	body.add_child(keep_scroll("herd_show", grid))
	var line: HBoxContainer = UiKit.row(16)
	line.add_child(UiKit.paragraph(I18n.t("ui.show.full" if _refused else "ui.show.limit", {"n": str(HerdShow.most())}), "ErrorLabel" if _refused else "SoftLabel"))
	if not HerdShow.choice_of(state).is_empty():
		line.add_child(UiKit.button(I18n.t("ui.show.auto"), func() -> void:
			HerdShow.reset(Session.state)
			_refused = false
			render()))
	body.add_child(line)


func _cell(dragon: DragonState, on: bool) -> Control:
	var content: VBoxContainer = UiKit.column(4)
	var picture: Control = UiKit.dragon(dragon, 100)
	if on:
		var tick: Glyph = Glyph.new("check", Palette.MOSS, 36)
		tick.position = Vector2(-4, -4)
		picture.add_child(tick)
	else:
		picture.modulate.a = 0.55
	content.add_child(picture)
	content.add_child(UiKit.small_caption(dragon.display_name(I18n.locale)))
	if ExpeditionRules.is_away(dragon):
		content.add_child(UiKit.small_caption(I18n.t("ui.show.away")))
	var cell: Button = UiKit.cell(content, _flip.bind(dragon.id), on, 8)
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cell.accessibility_name = "%s, %s" % [dragon.display_name(I18n.locale), I18n.t("ui.show.on" if on else "ui.show.off")]
	return cell


func _flip(id: String) -> void:
	var state: IslandState = Session.state
	_refused = not HerdShow.shown(state).has(id) and HerdShow.is_full(state)
	if not _refused:
		HerdShow.toggle(state, id)
	render()

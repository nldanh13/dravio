class_name CodexScreen
extends GameWindow
## Sách rồng: loài xếp theo họ, chi tiết bên phải. Loài chưa gặp chỉ hiện bóng "???".

const COLUMNS: int = 5

var _picked: String = ""
## Rỗng là mọi họ, mọi nguyên tố.
var _family: String = ""
var _element: String = ""


func _init() -> void:
	super("ui.codex.title")


func _chip_text() -> String:
	return "%d/%d" % [CodexRules.opened_count(Session.state), Catalog.p1().species_list.size()]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(left, 64))
	var filters: HBoxContainer = UiKit.row()
	var every: String = I18n.t("ui.codex.filter.all")
	# Bộ lọc mang dáng tab, sáng lên khi đang lọc, để không lẫn với nút hành động.
	filters.add_child(UiKit.tab(I18n.t("ui.codex.filter.family", {"f": every if _family.is_empty() else I18n.name_of(Catalog.p1().family(_family).name)}), not _family.is_empty(), _next_family))
	filters.add_child(UiKit.tab(I18n.t("ui.codex.filter.element", {"e": every if _element.is_empty() else I18n.t("element." + _element)}), not _element.is_empty(), _next_element))
	left.add_child(filters)
	var list: VBoxContainer = UiKit.column()
	for family: Catalog.Family in Catalog.p1().families:
		if not _family.is_empty() and family.id != _family:
			continue
		var grid: GridContainer = GridContainer.new()
		grid.columns = COLUMNS
		var met: int = 0
		var total: int = 0
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 10)
		for species: Catalog.Species in Catalog.p1().species_list:
			if species.family != family.id:
				continue
			total += 1
			if CodexRules.status(species.id, state) >= CodexRules.Status.OWNED_BEFORE:
				met += 1
			if _matches(species, state):
				grid.add_child(_cell(species, state))
		if grid.get_child_count() == 0:
			grid.free()
			continue
		while grid.get_child_count() < COLUMNS:
			var blank: Control = UiKit.spacer()
			blank.size_flags_vertical = Control.SIZE_FILL
			grid.add_child(blank)
		list.add_child(UiKit.section(I18n.name_of(family.name), "%d/%d" % [met, total]))
		list.add_child(grid)
	if list.get_child_count() == 0:
		list.add_child(UiKit.label(I18n.t("ui.codex.empty"), "SoftLabel"))
	left.add_child(keep_scroll("species", list))
	var right: VBoxContainer = UiKit.column(8)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 36))
	if _picked.is_empty():
		_picked = Catalog.p1().species_list[0].id
	_detail(right, state, Catalog.p1().species(_picked))


## Loài chưa gặp không khớp bộ lọc nguyên tố nào, để bộ lọc không làm lộ nó.
func _matches(species: Catalog.Species, state: IslandState) -> bool:
	return _element.is_empty() or (species.element == _element and CodexRules.status(species.id, state) != CodexRules.Status.UNKNOWN)


func _cell(species: Catalog.Species, state: IslandState) -> Control:
	var status: CodexRules.Status = CodexRules.status(species.id, state)
	var content: VBoxContainer = UiKit.column(0)
	if status == CodexRules.Status.UNKNOWN:
		# Chưa gặp thì chỉ một bóng trứng; chữ "???" lặp ở mọi ô không nói thêm gì.
		content.alignment = BoxContainer.ALIGNMENT_CENTER
		var ghost: Glyph = Glyph.new("egg", Palette.PLANK, 84)
		ghost.modulate.a = 0.6
		content.add_child(ghost)
	else:
		var art: Control = UiKit.portrait(species.id, species.rarity, 84)
		if status == CodexRules.Status.SEEN:
			art.modulate = Color(0.6, 0.55, 0.5, 0.75)
		content.add_child(art)
		content.add_child(_captions(species, status, state))
	var node: Button = UiKit.cell(content, _pick.bind(species.id), species.id == _picked, 6)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.accessibility_name = _name(species, status)
	return node


static func _captions(species: Catalog.Species, status: CodexRules.Status, state: IslandState) -> VBoxContainer:
	var content: VBoxContainer = UiKit.column(0)
	var title: Label = UiKit.label(_name(species, status), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)
	UiKit.sized(title, 17)
	title.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	title.custom_minimum_size.x = 96
	content.add_child(title)
	var note: String = ""
	match status:
		CodexRules.Status.OWNED: note = I18n.t("ui.codex.count", {"n": str(CodexRules.count_of(species.id, state))})
		CodexRules.Status.OWNED_BEFORE: note = I18n.t("ui.codex.released")
		CodexRules.Status.SEEN: note = I18n.t("ui.codex.state.seen")
	content.add_child(UiKit.trimmed(UiKit.label(note, "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)))
	return content


func _detail(side: VBoxContainer, state: IslandState, species: Catalog.Species) -> void:
	var status: CodexRules.Status = CodexRules.status(species.id, state)
	var info: VBoxContainer = UiKit.column(8)
	var known: bool = status != CodexRules.Status.UNKNOWN
	info.add_child(UiKit.portrait(species.id, species.rarity, 170) if known else Glyph.new("egg", Palette.PLANK, 150) as Control)
	info.add_child(UiKit.label(_name(species, status), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if known:
		info.add_child(UiKit.traits(species.element, species.rarity))
		info.add_child(UiKit.trimmed(UiKit.label("%s · %s" % [I18n.t("ui.hatch.family", {"f": I18n.name_of(Catalog.p1().family(species.family).name)}), I18n.t(HatchScreen.SIZES[species.size])], "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)))
		info.add_child(UiKit.centred(I18n.t("ui.codex.niche", {"t": I18n.name_of(species.niche)})))
		info.add_child(UiKit.centred(I18n.t("ui.codex.where", {"w": _source(species)}), "SoftLabel"))
	else:
		info.add_child(UiKit.centred(I18n.t("ui.codex.unknown_detail"), "SoftLabel"))
		if CodexRules.source_open(species, state):
			info.add_child(UiKit.centred(I18n.t("ui.codex.hint", {"w": _source(species)}), "NumberLabel"))
	side.add_child(keep_scroll("detail", info))
	if status == CodexRules.Status.OWNED:
		side.add_child(UiKit.button(I18n.t("ui.codex.view_dragons"), Router.open.bind("dragons", {"species": species.id})))


static func _name(species: Catalog.Species, status: CodexRules.Status) -> String:
	return I18n.name_of(species.name) if status != CodexRules.Status.UNKNOWN else I18n.t("ui.codex.unknown")


static func _source(species: Catalog.Species) -> String:
	if species.source.begins_with("PVE_"):
		return I18n.t("ui.codex.src.pve", {"n": str(species.source.trim_prefix("PVE_").to_int())})
	return I18n.t("ui.codex.src.quest" if species.source.begins_with("QST_") else "ui.codex.src.tutorial")


func _next_family() -> void:
	var ids: PackedStringArray = [""]
	for family: Catalog.Family in Catalog.p1().families:
		ids.append(family.id)
	_family = ids[(ids.find(_family) + 1) % ids.size()]
	render()


func _next_element() -> void:
	var ids: PackedStringArray = [""]
	for species: Catalog.Species in Catalog.p1().species_list:
		if CodexRules.status(species.id, Session.state) != CodexRules.Status.UNKNOWN and not ids.has(species.element):
			ids.append(species.element)
	_element = ids[(ids.find(_element) + 1) % ids.size()]
	render()


func _pick(id: String) -> void:
	_picked = id
	render()

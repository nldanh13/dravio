class_name CodexScreen
extends GameWindow
## Sách rồng: loài xếp theo họ, chi tiết bên phải. Loài chưa gặp chỉ hiện bóng "???".
## Tab Tiến hóa xếp các hình của từng loài đã gặp; hình chưa đạt thì mờ.

const COLUMNS: int = 5
const STAGE_HEIGHT: float = 190.0
const AGES: Dictionary[DragonState.Age, String] = {DragonState.Age.BABY: "age.baby", DragonState.Age.JUVENILE: "age.juvenile", DragonState.Age.ADULT: "age.adult"}

var _tab: String = "species"
var _picked: String = ""
var _form: String = ""
## Tuổi đang ngắm ở thẻ chi tiết.
var _age: DragonState.Age = DragonState.Age.ADULT
## Rỗng là mọi họ, mọi nguyên tố, mọi độ hiếm.
var _family: String = ""
var _element: String = ""
var _rarity: String = ""


func _init() -> void:
	super("ui.codex.title")


func _ready() -> void:
	_tab = args.get("tab", _tab)
	super()


func _chip_text() -> String:
	if _tab == "forms":
		return "%d/%d" % [CodexRules.forms_count(Session.state), CodexRules.shown_forms(Session.state).size()]
	return "%d/%d" % [CodexRules.opened_count(Session.state), Catalog.p1().species_list.size()]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	if CodexRules.has_forms(state):
		body.add_child(UiKit.tabs(["species", "forms"], [I18n.t("ui.codex.tab.species"), I18n.t("ui.codex.tab.forms")], _tab, _set_tab, 200))
	else:
		_tab = "species"
	if _tab == "forms":
		_render_forms(state)
		return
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
	filters.add_child(UiKit.tab(I18n.t("ui.codex.filter.rarity", {"r": every if _rarity.is_empty() else I18n.t("rarity." + _rarity)}), not _rarity.is_empty(), _next_rarity))
	for filter: Button in filters.get_children():
		UiKit.flexible(filter, 120)
	left.add_child(filters)
	# Chốt lựa chọn trước khi dựng ô để viền chọn và thẻ chi tiết luôn cùng loài.
	var selected: Catalog.Species = Catalog.p1().species(_picked)
	if selected == null or not _matches(selected, state):
		_picked = ""
	var list: VBoxContainer = UiKit.column()
	for family: Catalog.Family in Catalog.p1().families:
		if not _family.is_empty() and family.id != _family:
			continue
		var grid: GridContainer = GridContainer.new()
		grid.columns = UiKit.columns(COLUMNS)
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
				if _picked.is_empty():
					_picked = species.id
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
	if _picked.is_empty():
		return
	var right: VBoxContainer = UiKit.column(8)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 36))
	_detail(right, state, Catalog.p1().species(_picked))


## Loài chưa gặp không khớp bộ lọc nguyên tố hay độ hiếm nào, để bộ lọc không làm lộ nó.
func _matches(species: Catalog.Species, state: IslandState) -> bool:
	if not _family.is_empty() and species.family != _family:
		return false
	if _element.is_empty() and _rarity.is_empty():
		return true
	return CodexRules.status(species.id, state) != CodexRules.Status.UNKNOWN and _element in ["", species.element] and _rarity in ["", species.rarity]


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
	info.add_child(UiKit.label(_name(species, status), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if status in [CodexRules.Status.OWNED, CodexRules.Status.OWNED_BEFORE]:
		# Đã từng nuôi thì ngắm được cả ba tuổi.
		info.add_child(_stage(_sample(species, _age), ""))
		info.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.codex.age", {"a": I18n.t(AGES[_age])}), _next_age)))
	else:
		info.add_child(UiKit.portrait(species.id, species.rarity, 128) if known else Glyph.new("egg", Palette.PLANK, 128) as Control)
	if known:
		info.add_child(UiKit.traits(species.element, species.rarity))
		info.add_child(UiKit.trimmed(UiKit.label("%s · %s" % [I18n.t("ui.hatch.family", {"f": I18n.name_of(Catalog.p1().family(species.family).name)}), I18n.t(HatchScreen.SIZES[species.size])], "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER)))
		if status != CodexRules.Status.SEEN:
			info.add_child(UiKit.centred(I18n.t("ui.codex.lore." + species.id), "NumberLabel"))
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


func _next_rarity() -> void:
	var ids: PackedStringArray = [""]
	for tier: String in Rarity.order():
		for species: Catalog.Species in Catalog.p1().species_list:
			if species.rarity == tier and CodexRules.status(species.id, Session.state) != CodexRules.Status.UNKNOWN and not ids.has(tier):
				ids.append(tier)
	_rarity = ids[(ids.find(_rarity) + 1) % ids.size()]
	render()


func _pick(id: String) -> void:
	_picked = id
	render()


func _set_tab(tab: String) -> void:
	_tab = tab
	render()


# ── Hình tiến hóa ───────────────────────────────────────────────────────────

func _render_forms(state: IslandState) -> void:
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var list: VBoxContainer = UiKit.column()
	var unmet: int = 0
	var shown: Array[Catalog.Evolution] = CodexRules.shown_forms(state)
	for species: Catalog.Species in Catalog.p1().species_list:
		if CodexRules.status(species.id, state) == CodexRules.Status.UNKNOWN:
			unmet += 1
			continue
		var branches: Array[Catalog.Evolution] = shown.filter(func(node: Catalog.Evolution) -> bool: return node.species_id == species.id)
		if _form.is_empty():
			_form = branches[0].id
		var line: HBoxContainer = UiKit.row(10)
		# Chữ từ 130% thì ảnh nhường chỗ cho tên hình; tên loài đã có ở tiêu đề ngay trên.
		if Settings.text_scale < 1.3:
			line.add_child(UiKit.portrait(species.id, species.rarity, 72))
		# Mỗi nhánh một cột, bậc sau nằm dưới bậc trước.
		var grid: GridContainer = GridContainer.new()
		grid.columns = 2
		grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 8)
		for node: Catalog.Evolution in branches:
			grid.add_child(_form_cell(node, state))
		line.add_child(grid)
		list.add_child(UiKit.section(I18n.name_of(species.name), "%d/%d" % [branches.filter(func(node: Catalog.Evolution) -> bool: return CodexRules.is_reached(node.id, state)).size(), branches.size()]))
		list.add_child(line)
	if unmet > 0:
		list.add_child(UiKit.centred(I18n.t("ui.codex.forms.unmet", {"n": str(unmet)}), "SoftLabel"))
	columns.add_child(UiKit.share(keep_scroll("forms", list), 60))
	var side: VBoxContainer = UiKit.column(8)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", side), 40))
	_form_detail(side, Catalog.p1().evolution(_form), state)


func _form_cell(node: Catalog.Evolution, state: IslandState) -> Control:
	var reached: bool = CodexRules.is_reached(node.id, state)
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(_form_art(node, reached, 64 if Settings.text_scale < 1.3 else 52))
	var words: VBoxContainer = UiKit.column(0)
	words.alignment = BoxContainer.ALIGNMENT_CENTER
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	words.add_child(UiKit.paragraph(EvolutionRules.name_of(node.id), "NumberLabel", 100))
	words.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.evo.branch." + node.branch), "SoftLabel")))
	line.add_child(words)
	var cell: Button = UiKit.cell(line, _pick_form.bind(node.id), node.id == _form, 8)
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cell.accessibility_name = EvolutionRules.name_of(node.id)
	return cell


## Ảnh chụp model của hình đã đạt; hình chưa đạt là ảnh loài mờ đi.
static func _form_art(node: Catalog.Evolution, reached: bool, size: float) -> TextureRect:
	if not reached:
		var shadow: TextureRect = UiKit.image(Art.species(node.species_id), size)
		shadow.modulate = Color(0.6, 0.55, 0.5, 0.45)
		return shadow
	return Portraits.image(_reached(node), size)


static func _reached(node: Catalog.Evolution) -> DragonState:
	var model: DragonState = _sample(Catalog.p1().species(node.species_id), DragonState.Age.ADULT)
	model.form = node.id
	return model


## Một con rồng mẫu của loài, chỉ để ngắm.
static func _sample(species: Catalog.Species, age: DragonState.Age) -> DragonState:
	var model: DragonState = DragonState.new()
	model.species_id = species.id
	model.species_name = species.name
	model.element = species.element
	model.rarity = species.rarity
	model.age = age
	return model


static func _stage(dragon: DragonState, form: String) -> DragonStage:
	var stage: DragonStage = DragonStage.new(dragon, form)
	stage.custom_minimum_size.y = STAGE_HEIGHT
	return stage


## Sơ sinh, thiếu niên, trưởng thành rồi quay lại, như các nút lọc.
func _next_age() -> void:
	_age = (_age + 1) % AGES.size() as DragonState.Age
	render()


func _form_detail(side: VBoxContainer, node: Catalog.Evolution, state: IslandState) -> void:
	var reached: bool = CodexRules.is_reached(node.id, state)
	var info: VBoxContainer = UiKit.column(8)
	info.add_child(UiKit.centred(EvolutionRules.name_of(node.id), "HeadingLabel"))
	if reached:
		info.add_child(_stage(_reached(node), node.id))
	else:
		var art: TextureRect = _form_art(node, reached, 130)
		art.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		info.add_child(art)
	var bearers: Array[DragonState] = CodexRules.bearers(node.id, state)
	var note: String = I18n.t("ui.codex.count", {"n": str(bearers.size())}) if not bearers.is_empty() else I18n.t("ui.codex.forms.before" if reached else "ui.codex.forms.locked")
	info.add_child(UiKit.centred(note, "NumberLabel"))
	if not reached:
		info.add_child(UiKit.centred(I18n.t("ui.codex.forms.how", {"name": EvolutionRules.before(node)}), "SoftLabel"))
	info.add_child(DragonEvolveTab.gains(node))
	var gifts: Array[Reward] = EvolutionRules.gifts(node, state)
	if not gifts.is_empty():
		info.add_child(DragonEvolveTab.gift_card(gifts))
	side.add_child(keep_scroll("form", info))
	if not bearers.is_empty():
		side.add_child(UiKit.button(I18n.t("ui.codex.view_dragons"), Router.open.bind("dragon", {"id": bearers[0].id})))
	elif not reached and CodexRules.status(node.species_id, state) == CodexRules.Status.OWNED:
		side.add_child(UiKit.button(I18n.t("ui.codex.view_dragons"), Router.open.bind("dragons", {"species": node.species_id})))


func _pick_form(id: String) -> void:
	_form = id
	render()

class_name BreedScreen
extends GameWindow
## Chọn bố, mẹ ở bên trái, đủ đôi thì xem gen; dự báo, giá và nút bắt đầu bên phải. Tham số tùy chọn: `id` của rồng chọn sẵn.

var _parents: PackedStringArray = ["", ""]
## Dự báo tiềm năng của cặp đang chọn, giữ lại để vẽ lại màn không phải tính lại.
var _ranges: Dictionary[String, PackedInt32Array] = {}
var _ranges_of: String = ""


func _init() -> void:
	super("ui.breed.title")


func _ready() -> void:
	_parents[0] = args.get("id", "")
	super()


func _chip_text() -> String:
	return I18n.t("ui.breed.storage", {"c": str(HatchRules.egg_used(Session.state)), "d": str(HatchRules.egg_cap(Session.state))})


func _spends() -> Array[String]:
	return ["food", "gold"]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	for i: int in 2:
		if state.dragon(_parents[i]) == null:
			_parents[i] = ""
	var a: DragonState = state.dragon(_parents[0])
	var b: DragonState = state.dragon(_parents[1])
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(left, 58))
	var pair: HBoxContainer = UiKit.row()
	# Ô viền vàng là ô mà rồng chạm tiếp theo sẽ vào.
	pair.add_child(_parent(a, 0, a == null))
	pair.add_child(Glyph.new("heart", Palette.HEALTH if a != null and b != null else Palette.PLANK, 32))
	pair.add_child(_parent(b, 1, a != null and b == null))
	left.add_child(pair)
	for job: JobState in state.jobs_of(JobState.Kind.BREED):
		var span: float = maxf(1.0, job.end_at - job.start_at)
		var running: ProgressBar = UiKit.bar(0.0, " ")
		var caption: Label = running.get_child(0)
		count_down(job.end_at, func(seconds: int) -> void:
			caption.text = I18n.t("ui.breed.in_progress", {"t": I18n.countdown(seconds)})
			running.value = 1.0 - seconds / span)
		left.add_child(running)
	var right: VBoxContainer = UiKit.column(10)
	if state.genome_enabled and a != null and b != null and BreedRules.compatible(a, b):
		# Đủ đôi rồi thì danh sách không chạm được nữa, nhường chỗ cho gen của đôi này.
		var genes: VBoxContainer = UiKit.column(8)
		_potentials(genes, a, b)
		if ResearchRules.total(GeneRules.FORECAST, state) > 0:
			_looks(genes, a, b)
		left.add_child(keep_scroll("genes", UiKit.panel("CardPanel", genes)))
	else:
		_list(left, state, a, b)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 42))
	_forecast(right, state, a, b)


func _list(left: VBoxContainer, state: IslandState, a: DragonState, b: DragonState) -> void:
	if a == null or b == null:
		left.add_child(UiKit.section(I18n.t("ui.breed.candidates")))
	var single: DragonState = null
	if (a == null) != (b == null):
		single = a if a != null else b
	var list: GridContainer = GridContainer.new()
	list.columns = 2
	list.add_theme_constant_override("h_separation", 10)
	list.add_theme_constant_override("v_separation", 10)
	for dragon: DragonState in _candidates(state, single):
		list.add_child(_candidate(state, dragon, single))
	if list.get_child_count() == 0:
		list.free()
		left.add_child(UiKit.empty(UiKit.image(Art.hud("dragons"), 110), I18n.t("ui.breed.no_match" if single != null else "ui.dlist.empty")))
	else:
		left.add_child(keep_scroll("candidates", list))


## Lý do một rồng chưa lai được; đang nghỉ thì đếm ngược.
static func reason_label(window: GameWindow, key: String, dragon: DragonState) -> Label:
	var label: Label = UiKit.label(I18n.t(key), "ErrorLabel")
	if key == "ui.breed.reason.rest":
		window.count_down(dragon.breed_ready_at, func(left: int) -> void: label.text = I18n.t(key, {"t": I18n.countdown(left)}))
	return label


## Rồng lai được đứng trước. Đã chọn một bên thì ẩn các họ không hợp.
func _candidates(state: IslandState, single: DragonState) -> Array[DragonState]:
	var now: int = Session.server_now()
	var ready: Array[DragonState] = []
	var rest: Array[DragonState] = []
	for dragon: DragonState in state.dragons:
		if _parents.has(dragon.id) or (single != null and not BreedRules.compatible(single, dragon)):
			continue
		if BreedRules.reason(dragon, now).is_empty() and (single == null or not BreedRules.kin(state, single, dragon)):
			ready.append(dragon)
		else:
			rest.append(dragon)
	ready.append_array(rest)
	return ready


func _parent(dragon: DragonState, index: int, next: bool) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	line.custom_minimum_size.y = 80
	var info: VBoxContainer = UiKit.column(0)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.label(I18n.t("ui.breed.parent_a" if index == 0 else "ui.breed.parent_b"), "SoftLabel"))
	if dragon == null:
		line.add_child(Glyph.new("plus", Palette.WOOD, 60))
		info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.breed.pick"), "NumberLabel"), 110))
	else:
		line.add_child(UiKit.portrait(dragon.species_id, dragon.rarity, 76))
		info.add_child(UiKit.trimmed(UiKit.label(dragon.display_name(I18n.locale), "NumberLabel"), 110))
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(info)
	if dragon == null:
		var slot: PanelContainer = UiKit.panel("ReadyPanel" if next else "CardPanel", line)
		slot.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		return slot
	line.add_child(Glyph.new("close", Palette.WOOD_DARK, 22))
	var node: Button = UiKit.cell(line, _unpick.bind(index), true, 10)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.accessibility_name = "%s · %s" % [I18n.t("ui.breed.unpick"), dragon.display_name(I18n.locale)]
	return node


func _candidate(state: IslandState, dragon: DragonState, single: DragonState) -> Control:
	var reason: String = BreedRules.reason(dragon, Session.server_now())
	if reason.is_empty() and single != null and BreedRules.kin(state, single, dragon):
		reason = "ui.breed.reason.kin"
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(UiKit.portrait(dragon.species_id, dragon.rarity, 72))
	var note: Control
	if reason.is_empty():
		var traits: HBoxContainer = UiKit.row(8)
		traits.add_child(UiKit.image(Art.element(dragon.element), 28))
		traits.add_child(UiKit.rarity(dragon.rarity))
		note = traits
	else:
		note = UiKit.trimmed(reason_label(self, reason, dragon), 130)
	line.add_child(UiKit.caption(dragon.display_name(I18n.locale), note))
	var node: Button = UiKit.cell(line, _pick.bind(dragon.id), false, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.disabled = not reason.is_empty() or not _parents.has("")
	return node


func _forecast(side: VBoxContainer, state: IslandState, a: DragonState, b: DragonState) -> void:
	var block: String = BreedRules.pair_block(state, a, b, Session.server_now())
	if a != null and b != null and BreedRules.compatible(a, b):
		var info: VBoxContainer = UiKit.column(6)
		info.add_child(UiKit.label(I18n.t("ui.breed.outcomes"), "HeadingLabel"))
		var children: Dictionary[String, int] = Catalog.p1().offspring(a.species_id, b.species_id)
		for id: String in children:
			info.add_child(_outcome(state, id, children[id]))
		info.add_child(UiKit.label(I18n.t("ui.breed.rarity"), "HeadingLabel"))
		var rarities: Dictionary[String, int] = BreedRules.rarity_odds(a, b)
		for id: String in rarities:
			var line: HBoxContainer = UiKit.row()
			var name: Label = UiKit.rarity(id)
			name.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			line.add_child(name)
			line.add_child(UiKit.label(_percent(rarities[id]), "NumberLabel"))
			info.add_child(line)
		info.add_child(UiKit.label(I18n.t("ui.breed.element"), "HeadingLabel"))
		var elements: Dictionary[String, int] = BreedRules.element_odds(a, b)
		for id: String in elements:
			var line: HBoxContainer = UiKit.element(id)
			line.add_child(UiKit.spacer())
			line.add_child(UiKit.label(_percent(elements[id]), "NumberLabel"))
			info.add_child(line)
		side.add_child(keep_scroll("forecast", info))
		side.add_child(UiKit.centred(I18n.t("ui.breed.time", {"t": I18n.duration(BreedRules.seconds(a, b))}), "NumberLabel"))
		var cost: HBoxContainer = UiKit.amounts(BreedRules.cost(a, b, state.account.hq_level), state)
		cost.alignment = BoxContainer.ALIGNMENT_CENTER
		side.add_child(cost)
	else:
		side.add_child(UiKit.empty(Glyph.new("egg", Palette.PLANK, 150), I18n.t(block)))
		block = "" if block == "ui.breed.need_pair" else block
	if not block.is_empty():
		side.add_child(UiKit.centred(I18n.t(block), "ErrorLabel"))
	var start: Button = UiKit.button(I18n.t("ui.breed.start"), _ask, "PrimaryButton")
	start.disabled = not BreedRules.pair_block(state, a, b, Session.server_now()).is_empty()
	side.add_child(start)


## Tiềm năng đã biết của bố và mẹ; có nghiên cứu dự báo thì là khoảng mà con thường rơi vào. Không hứa một con số.
func _potentials(info: VBoxContainer, a: DragonState, b: DragonState) -> void:
	var forecast: bool = ResearchRules.total(GeneRules.FORECAST, Session.state) > 0
	var key: String = "%s %s %s %s" % [a.rarity, a.known_genes, b.rarity, b.known_genes]
	if forecast and key != _ranges_of:
		_ranges_of = key
		_ranges = GeneRules.child_ranges(a, b)
	forecast = forecast and not _ranges.is_empty()
	info.add_child(UiKit.label(I18n.t("ui.breed.child_potentials" if forecast else "ui.breed.parent_potentials"), "HeadingLabel"))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 24)
	for gene: String in GeneRules.potentials():
		var text: String = "%d–%d" % [_ranges[gene][0], _ranges[gene][1]] if forecast \
				else "%s · %s" % [GeneRules.value_text(a, gene), GeneRules.value_text(b, gene)]
		var line: HBoxContainer = UiKit.fact(GeneRules.name_of(gene), text)
		line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		grid.add_child(line)
	info.add_child(grid)
	info.add_child(UiKit.paragraph(I18n.t("ui.breed.child_note" if forecast else "ui.gene.inherit_note"), "SoftLabel"))


## Tỉ lệ từng kiểu ngoại hình của con, chỉ với gen đã biết đủ ở cả bố lẫn mẹ.
func _looks(info: VBoxContainer, a: DragonState, b: DragonState) -> void:
	info.add_child(UiKit.label(I18n.t("ui.breed.child_looks"), "HeadingLabel"))
	var secret: int = 0
	for gene: String in GeneRules.looks():
		var odds: Dictionary[String, int] = GeneRules.look_odds(a, b, gene)
		if odds.is_empty():
			secret += 1
			continue
		var parts: PackedStringArray = []
		for look: String in odds:
			parts.append("%s %s" % [I18n.t("ui.allele." + look), _percent(odds[look])])
		info.add_child(UiKit.fact(GeneRules.name_of(gene), (" · " if parts.size() < 3 else "\n").join(parts)))
	if secret > 0:
		info.add_child(UiKit.paragraph(I18n.t("ui.breed.looks_secret", {"n": str(secret)}), "SoftLabel"))


## Loài chưa có trong Sách rồng chỉ hiện "???".
func _outcome(state: IslandState, species_id: String, share: int) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	if CodexRules.status(species_id, state) >= CodexRules.Status.OWNED_BEFORE:
		line.add_child(UiKit.image(Art.species(species_id), 44))
		line.add_child(UiKit.label(I18n.name_of(Catalog.p1().species(species_id).name), "NumberLabel"))
	else:
		line.add_child(Glyph.new("egg", Palette.PLANK, 44))
		line.add_child(UiKit.label(I18n.t("ui.breed.unknown_species"), "NumberLabel"))
	line.add_child(UiKit.spacer())
	line.add_child(UiKit.label(_percent(share), "NumberLabel"))
	return line


func _ask() -> void:
	confirm(I18n.t("ui.breed.confirm_title"), _draw_ask, I18n.t("ui.breed.start"), func() -> bool:
		var state: IslandState = Session.state
		var a: DragonState = state.dragon(_parents[0])
		var b: DragonState = state.dragon(_parents[1])
		return a != null and b != null and Session.send(BreedRules.CONFIRM, "", BreedRules.payload(state, a, b)))


func _draw_ask(column: VBoxContainer) -> void:
	var state: IslandState = Session.state
	var a: DragonState = state.dragon(_parents[0])
	var b: DragonState = state.dragon(_parents[1])
	if a == null or b == null or not BreedRules.pair_block(state, a, b, Session.server_now()).is_empty():
		close_dialog.call_deferred()
		return
	var pair: HBoxContainer = UiKit.row(24)
	pair.alignment = BoxContainer.ALIGNMENT_CENTER
	pair.add_child(UiKit.portrait(a.species_id, a.rarity, 110))
	pair.add_child(UiKit.portrait(b.species_id, b.rarity, 110))
	column.add_child(pair)
	var cost: HBoxContainer = UiKit.amounts(BreedRules.cost(a, b, state.account.hq_level), state)
	cost.alignment = BoxContainer.ALIGNMENT_CENTER
	column.add_child(cost)
	column.add_child(UiKit.paragraph(I18n.t("ui.breed.confirm_busy", {"t": I18n.duration(BreedRules.seconds(a, b)),
		"h": I18n.duration(maxi(BreedRules.rest(a), BreedRules.rest(b)))}), "NumberLabel"))
	column.add_child(UiKit.label("%s · %s" % [I18n.t("ui.breed.sure_egg"), I18n.t("ui.breed.confirm_slot")], "SoftLabel"))


static func _percent(share: int) -> String:
	return I18n.decimal(share / 100.0) + "%"


func _pick(id: String) -> void:
	_parents[_parents.find("")] = id
	render()


func _unpick(index: int) -> void:
	_parents[index] = ""
	render()

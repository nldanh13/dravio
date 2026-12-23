class_name HatchScreen
extends GameWindow
## Ổ ấp ở trên, kho trứng ở dưới, chi tiết trứng đang chọn bên phải.

const SORTS: Array[String] = ["newest", "rarity", "time"]
const SIZES: Dictionary[String, String] = {"small": "ui.hatch.size.small", "medium": "ui.hatch.size.medium", "large": "ui.hatch.size.large"}

var _picked: String = ""
var _sort: String = "newest"


func _init() -> void:
	super("ui.hatch.title")


func _chip_text() -> String:
	return I18n.t("ui.hatch.storage", {"c": str(HatchRules.egg_used(Session.state)), "d": str(HatchRules.egg_cap(Session.state))})


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var eggs: Array[EggState] = _sorted(state)
	if state.egg(_picked) == null:
		_picked = eggs[0].id if not eggs.is_empty() else ""
	var ready: int = HatchRules.ready_count(state, Session.server_now())
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(left, 62))
	var nests: HBoxContainer = UiKit.row()
	var jobs: Array[JobState] = state.jobs_of(JobState.Kind.INCUBATE)
	for i: int in maxi(state.hatch_slots, jobs.size()):
		nests.add_child(_nest(jobs[i] if i < jobs.size() else null, i == 0))
	left.add_child(nests)
	var head: HBoxContainer = UiKit.row()
	head.add_child(UiKit.label(I18n.t("ui.godot.owned", {"a": str(state.owned_count()), "b": str(HatchRules.owned_cap(state.account.hq_level))}), "SoftLabel"))
	head.add_child(UiKit.spacer())
	if eggs.size() > 1:
		head.add_child(UiKit.button(I18n.t("ui.hatch.sort", {"s": I18n.t("ui.hatch.sort." + _sort)}), _next_sort))
	left.add_child(head)
	if eggs.is_empty():
		left.add_child(UiKit.paragraph(I18n.t("ui.hatch.empty"), "SoftLabel"))
		left.add_child(UiKit.spacer())
	else:
		var grid: GridContainer = GridContainer.new()
		grid.columns = 4
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 10)
		for egg: EggState in eggs:
			grid.add_child(_egg(egg))
		left.add_child(keep_scroll("eggs", grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 38))
	var picked: EggState = state.egg(_picked)
	if picked == null:
		right.alignment = BoxContainer.ALIGNMENT_CENTER
		right.add_child(Glyph.new("egg", Palette.PLANK, 150))
		right.add_child(UiKit.label(I18n.t("ui.breed.storage", {"c": "0", "d": str(HatchRules.egg_cap(state))}), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	else:
		_detail(right, state, picked, ready == 0)


static func egg_name(species_id: String) -> String:
	var species: Catalog.Species = Catalog.p1().species(species_id)
	return I18n.t("ui.quest.egg", {"species": I18n.name_of(species.name)}) if species != null else I18n.t("ui.hatch.unknown")


func _sorted(state: IslandState) -> Array[EggState]:
	var eggs: Array[EggState] = HatchRules.sorted_eggs(state)
	match _sort:
		"rarity":
			eggs.sort_custom(func(a: EggState, b: EggState) -> bool:
				var first: int = Rarity.index(a.rarity)
				var second: int = Rarity.index(b.rarity)
				return first > second if first != second else a.id < b.id)
		"time":
			eggs.sort_custom(func(a: EggState, b: EggState) -> bool:
				var first: int = HatchRules.seconds(a)
				var second: int = HatchRules.seconds(b)
				return first < second if first != second else a.id < b.id)
	return eggs


func _next_sort() -> void:
	_sort = SORTS[(SORTS.find(_sort) + 1) % SORTS.size()]
	render()


## Ổ đang ấp, đã nở hoặc trống. Chỉ ổ nở đầu tiên có nút vàng.
func _nest(job: JobState, first: bool) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.custom_minimum_size.y = 96
	if job == null:
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(UiKit.label(I18n.t("ui.hatch.slot_empty"), "SoftLabel"))
	else:
		line.add_child(Glyph.of_egg(job.species_id, 76))
		var info: VBoxContainer = UiKit.column(6)
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		info.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(info)
		if job.end_at <= Session.server_now():
			info.add_child(UiKit.label(I18n.t("ui.hatch.ready"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
			var claim: Button = UiKit.button(I18n.t("ui.hatch.claim"), Session.send.bind(HatchRules.CLAIM, job.id, "job_id=" + job.id), "PrimaryButton" if first else "")
			info.add_child(claim)
		else:
			var text: Label = UiKit.label("", "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
			var bar: ProgressBar = UiKit.bar(0.0)
			info.add_child(text)
			info.add_child(bar)
			var span: float = maxf(1.0, job.end_at - job.start_at)
			count_down(job.end_at, func(left: int) -> void:
				text.text = I18n.countdown(left)
				bar.value = 1.0 - left / span)
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card


func _egg(egg: EggState) -> Control:
	var content: VBoxContainer = UiKit.column(2)
	content.add_child(Glyph.of_egg(egg.species_id, 72))
	var rarity: Label = UiKit.rarity(egg.rarity)
	rarity.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	content.add_child(rarity)
	content.add_child(UiKit.label(I18n.duration(HatchRules.seconds(egg)), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var node: Button = UiKit.cell(content, _pick.bind(egg.id), egg.id == _picked, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, state: IslandState, egg: EggState, primary: bool) -> void:
	var info: VBoxContainer = UiKit.column(6)
	info.add_child(Glyph.of_egg(egg.species_id, 130))
	info.add_child(UiKit.paragraph(egg_name(egg.species_id), "HeadingLabel"))
	var species: Catalog.Species = Catalog.p1().species(egg.species_id)
	info.add_child(UiKit.rarity(egg.rarity))
	if species != null:
		info.add_child(UiKit.element(species.element))
		info.add_child(UiKit.label("%s · %s" % [I18n.t("ui.hatch.family", {"f": I18n.name_of(Catalog.p1().family(species.family).name)}), I18n.t(SIZES[species.size])], "SoftLabel"))
	var source: String = "ui.hatch.source." + egg.source
	if I18n.has_key(source):
		info.add_child(UiKit.label(I18n.t(source), "SoftLabel"))
	info.add_child(UiKit.label(I18n.t("ui.hatch.time", {"t": I18n.duration(HatchRules.seconds(egg))}), "NumberLabel"))
	side.add_child(keep_scroll("egg", info))
	var block: String = HatchRules.start_block(state)
	if not block.is_empty():
		side.add_child(UiKit.paragraph(I18n.t(block), "ErrorLabel"))
	elif RosterRules.active_full(state):
		side.add_child(UiKit.paragraph(I18n.t("ui.hatch.active_full"), "SoftLabel"))
	var start: Button = UiKit.button(I18n.t("ui.hatch.start"), Session.send.bind(HatchRules.START, egg.id, HatchRules.start_payload(egg)), "PrimaryButton" if primary else "")
	start.disabled = not block.is_empty()
	side.add_child(start)


func _pick(id: String) -> void:
	_picked = id
	render()

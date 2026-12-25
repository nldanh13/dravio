class_name HatchScreen
extends GameWindow
## Ổ ấp ở trên, kho trứng ở dưới, chi tiết trứng đang chọn bên phải.

## Trứng rung nhẹ trong mấy giây cuối (S36 §3).
const LAST_SECONDS: int = 5
const SORTS: Array[String] = ["newest", "rarity", "time"]
const SIZES: Dictionary[String, String] = {"small": "ui.hatch.size.small", "medium": "ui.hatch.size.medium", "large": "ui.hatch.size.large"}

var _picked: String = ""
var _sort: String = "newest"


func _init() -> void:
	super("ui.hatch.title")


func _chip_text() -> String:
	return I18n.t("ui.godot.owned", {"a": str(Session.state.owned_count()), "b": str(HatchRules.owned_cap(Session.state.account.hq_level))})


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
	left.add_child(UiKit.section(I18n.t("ui.hatch.slots"), "%d/%d" % [state.jobs_of(JobState.Kind.INCUBATE).size(), state.hatch_slots]))
	var nests: HBoxContainer = UiKit.row()
	var jobs: Array[JobState] = state.jobs_of(JobState.Kind.INCUBATE)
	var count: int = maxi(state.hatch_slots, jobs.size())
	var claimable: bool = true
	for i: int in count:
		var job: JobState = jobs[i] if i < jobs.size() else null
		nests.add_child(_nest(job, claimable, 76.0 if count == 1 else 52.0))
		if job != null and job.end_at <= Session.server_now():
			claimable = false
	var next: ResearchCatalog.Tech = ResearchRules.next_giving("hatch_slots", state)
	if next != null:
		nests.add_child(_locked_nest(next, state))
	left.add_child(nests)
	var sort: Button = null
	if eggs.size() > 1:
		sort = UiKit.tab(I18n.t("ui.hatch.sort", {"s": I18n.t("ui.hatch.sort." + _sort)}), false, _next_sort)
	left.add_child(UiKit.section(I18n.t("ui.hatch.storage", {"c": str(HatchRules.egg_used(state)), "d": str(HatchRules.egg_cap(state))}), "", sort))
	if eggs.is_empty():
		left.add_child(UiKit.empty(Glyph.new("egg", Palette.PLANK, 120), I18n.t("ui.hatch.empty"), UiKit.button(I18n.t("ui.gear.go_pve"), Router.open.bind("pve")) if state.account.hq_level >= TodoRules.PVE_HQ else null))
	else:
		var grid: GridContainer = GridContainer.new()
		grid.columns = UiKit.columns(4)
		grid.add_theme_constant_override("h_separation", 10)
		grid.add_theme_constant_override("v_separation", 10)
		for egg: EggState in eggs:
			grid.add_child(_egg(egg))
		while grid.get_child_count() < grid.columns:
			var blank: Control = UiKit.spacer()
			blank.size_flags_vertical = Control.SIZE_FILL
			grid.add_child(blank)
		left.add_child(keep_scroll("eggs", grid))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", right), 38))
	var picked: EggState = state.egg(_picked)
	if picked == null:
		right.alignment = BoxContainer.ALIGNMENT_CENTER
		right.add_child(Glyph.new("egg", Palette.PLANK, 150))
		right.add_child(UiKit.label(I18n.t("ui.hatch.pick_egg"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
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
func _nest(job: JobState, first: bool, icon: float) -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.custom_minimum_size.y = 96
	if job == null:
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		var ghost: Glyph = Glyph.new("egg", Palette.PLANK, icon - 12.0)
		ghost.modulate.a = 0.6
		line.add_child(ghost)
		# Nhiều ổ thì mỗi ổ hẹp: chữ xuống dòng thay vì cụt.
		var words: String = I18n.t("ui.hatch.slot_empty")
		line.add_child(UiKit.label(words, "SoftLabel") if icon >= 76.0 else UiKit.small_caption(words))
	else:
		var egg: Control = UiKit.egg(job.species_id, icon)
		line.add_child(egg)
		var info: VBoxContainer = UiKit.column(6)
		info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		info.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(info)
		if job.end_at <= Session.server_now():
			Juice.glow(egg)
			info.add_child(UiKit.label(I18n.t("ui.hatch.ready"), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
			var claim: Button = UiKit.button(I18n.t("ui.hatch.claim" if icon >= 76.0 else "ui.btn.claim"), Session.send.bind(HatchRules.CLAIM, job.id, "job_id=" + job.id), "PrimaryButton" if first else "")
			info.add_child(UiKit.flexible(claim, 100.0))
		else:
			var text: Label = UiKit.label("", "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER)
			var bar: ProgressBar = UiKit.bar(0.0)
			info.add_child(text)
			info.add_child(bar)
			var span: float = maxf(1.0, job.end_at - job.start_at)
			count_down(job.end_at, func(left: int) -> void:
				text.text = I18n.countdown(left)
				bar.value = 1.0 - left / span
				if left <= LAST_SECONDS:
					Juice.wobble(egg))
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card


## Ô ấp kế tiếp còn khóa: nói rõ nghiên cứu nào mở nó và dẫn tới đó (S36 §3).
static func _locked_nest(tech: ResearchCatalog.Tech, state: IslandState) -> Control:
	var words: String = I18n.t("ui.hatch.slot_locked", {"tech": ResearchRules.name_of(tech.id)})
	var line: HBoxContainer = UiKit.row(8)
	line.add_child(Glyph.new("lock", Palette.PLANK, 36))
	var note: Label = UiKit.small_caption(words)
	note.max_lines_visible = 3
	note.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(note)
	var ready: bool = state.building_of_type(ResearchCatalog.ACADEMY) != null
	var node: Button = UiKit.cell(line, Router.open.bind("research", {"tech": tech.id}) if ready else Router.open.bind("build"), false, 8)
	node.accessibility_name = words
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_stretch_ratio = 0.9
	return node


func _egg(egg: EggState) -> Control:
	var content: VBoxContainer = UiKit.column(2)
	content.add_child(UiKit.egg(egg.species_id, 72))
	content.add_child(UiKit.small_caption(egg_name(egg.species_id)))
	# Trứng lai chỉ lộ loài và độ hiếm lúc nở, tới lúc đó máy chủ để trống.
	if not egg.rarity.is_empty():
		var rarity: Label = UiKit.rarity(egg.rarity)
		rarity.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		content.add_child(rarity)
	content.add_child(UiKit.label(I18n.duration(ResearchRules.hatch_seconds(HatchRules.seconds(egg), Session.state)), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var node: Button = UiKit.cell(content, _pick.bind(egg.id), egg.id == _picked, 8)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, state: IslandState, egg: EggState, primary: bool) -> void:
	var info: VBoxContainer = UiKit.column(6)
	info.add_child(UiKit.egg(egg.species_id, 130))
	info.add_child(UiKit.centred(egg_name(egg.species_id), "HeadingLabel"))
	var species: Catalog.Species = Catalog.p1().species(egg.species_id)
	info.add_child(UiKit.traits(species.element if species != null else "", egg.rarity))
	if species != null:
		info.add_child(UiKit.centred("%s · %s" % [I18n.t("ui.hatch.family", {"f": I18n.name_of(Catalog.p1().family(species.family).name)}), I18n.t(SIZES[species.size])], "SoftLabel"))
	var source: String = "ui.hatch.source." + egg.source
	if I18n.has_key(source):
		info.add_child(UiKit.centred(I18n.t(source), "SoftLabel"))
	side.add_child(keep_scroll("egg", info))
	# Thời gian đứng ngay trên nút, nơi người chơi quyết định.
	side.add_child(UiKit.centred(I18n.t("ui.hatch.time", {"t": I18n.duration(ResearchRules.hatch_seconds(HatchRules.seconds(egg), Session.state))}), "NumberLabel"))
	var block: String = HatchRules.start_block(state)
	if not block.is_empty():
		side.add_child(UiKit.centred(I18n.t(block), "ErrorLabel"))
	elif RosterRules.active_full(state):
		side.add_child(UiKit.centred(I18n.t("ui.hatch.active_full"), "SoftLabel"))
	var start: Button = UiKit.button(I18n.t("ui.hatch.start"), Session.send.bind(HatchRules.START, egg.id, HatchRules.start_payload(egg)), "PrimaryButton" if primary else "")
	start.disabled = not block.is_empty()
	side.add_child(start)


func _pick(id: String) -> void:
	_picked = id
	render()

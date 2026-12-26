class_name DragonScreen
extends GameWindow
## Hồ sơ một con rồng: chân dung, bốn tab, nội dung tab.
## Ở tab Kỹ năng và Trang bị, cột trái đổi thành chi tiết của món đang chọn để không phải mở thêm lớp.
## Tham số: `id`; tùy chọn `herd` (thứ tự của nút ‹ ›), `tab` và `scroll` (cuộn kỹ năng cần chọn sẵn).

const TABS: Array[String] = ["overview", "skills", "gear", "genes", "evo"]
const TAB_SIGNS: Dictionary[String, String] = {"overview": "heart", "skills": "book", "gear": "shield", "genes": "helix", "evo": "up"}
const VISIT: String = "visit_dragon_profile"

var _tab: String = "overview"
var _skills: DragonSkillsTab
var _gear: DragonGearTab
var _evolve: DragonEvolveTab
## Gen đang chọn trong hộp phân tích.
var _gene: String = ""
## Khung 3D giữ qua các lần dựng lại màn, vì mỗi lệnh đều dựng lại mà nạp model thì tốn.
var _stage: DragonStage
var _awaiting_form: String = ""
## Con rồng ngay trước khi đổi hình, để cảnh nhận hình mới so sánh.
var _before: DragonState
var _gifts: Array[Reward] = []


func _init() -> void:
	super("ui.dpanel.profile")


func _ready() -> void:
	_tab = args.get("tab", _tab)
	_skills = DragonSkillsTab.new(self, args.get("scroll", "") as String)
	_gear = DragonGearTab.new(self)
	_evolve = DragonEvolveTab.new(self)
	super()
	var state: IslandState = Session.state
	if state.dragon(dragon_id()) != null and not state.quests.daily.has(VISIT):
		Session.send(VISIT, dragon_id())


func current_tab() -> String:
	return _tab


func dragon_id() -> String:
	return args["id"]


func _title_text() -> String:
	var dragon: DragonState = Session.state.any_dragon(dragon_id())
	return dragon.display_name(I18n.locale) if dragon != null else ""


func _chip_text() -> String:
	if _tab == "evo":
		var dragon: DragonState = Session.state.dragon(dragon_id())
		return I18n.t("ui.evo.attempts", {"n": str(EvolutionRules.attempts_left(dragon)), "max": str(EvolutionRules.attempts(dragon))}) if dragon != null else ""
	return I18n.t("ui.dlist.chip.preserved") if Session.state.preserved_dragon(dragon_id()) != null else ""


func _spends() -> Array[String]:
	match _tab:
		"overview": return ["food"]
		"gear": return ["gold"]
		"evo": return ["food", "gold"]
		_: return []


func _render(state: IslandState) -> void:
	if _stage != null and _stage.get_parent() != null:
		_stage.get_parent().remove_child(_stage)
	UiKit.clear(body)
	var dragon: DragonState = state.any_dragon(dragon_id())
	if dragon == null:
		Router.back.call_deferred()
		return
	var active: bool = state.dragon(dragon.id) != null
	if not active and _tab != "genes" or _tab == "evo" and not EvolutionRules.is_shown(dragon, state):
		_tab = "overview"
	var columns: HBoxContainer = UiKit.row(16 if Settings.is_large_text() else 20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var side: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(side, 32 if Settings.text_scale > 1.2 else 40))
	var tabs: VBoxContainer = UiKit.column(10)
	columns.add_child(tabs)
	for tab: String in TABS:
		if EvolutionRules.is_shown(dragon, state) if tab == "evo" else active or tab == "overview" or tab == "genes":
			tabs.add_child(UiKit.rail_tab(TAB_SIGNS[tab], I18n.t("ui.dprof.tab." + tab), tab == _tab, select_tab.bind(tab)))
	var main: VBoxContainer = UiKit.column()
	columns.add_child(UiKit.share(main, 60))
	match _tab:
		"skills":
			_skills.draw(side, main, dragon, state)
		"gear":
			_gear.draw(side, main, dragon, state)
		"evo":
			_evolve.draw(side, main, dragon, state)
			if not _awaiting_form.is_empty() and dragon.form == _awaiting_form:
				_awaiting_form = ""
				Router.open.call_deferred("evolved", {"before": _before, "after": dragon, "gifts": _gifts})
		"genes":
			draw_portrait(side, dragon)
			_genes(main, dragon, state, active)
		_:
			draw_portrait(side, dragon)
			_overview(main, dragon, state, active)


func _notification(what: int) -> void:
	# Khung 3D có thể đang nằm ngoài cây, lúc đó không ai giải phóng hộ.
	if what == NOTIFICATION_PREDELETE and is_instance_valid(_stage) and _stage.get_parent() == null:
		_stage.free()


## Đã gửi lệnh nhận hình mới: khi rồng thật sự đổi hình thì mở cảnh nhận hình mới.
func celebrate_form(form: String) -> void:
	_before = Session.state.dragon(dragon_id())
	_awaiting_form = form
	_gifts = EvolutionRules.gifts(Catalog.p1().evolution(form), Session.state)


func select_tab(tab: String) -> void:
	_tab = tab
	render()


## [param form] là hình cho xem trước; mặc định là hình đang có.
func draw_portrait(side: VBoxContainer, dragon: DragonState, form: String = dragon.form) -> void:
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	if _stage == null or not _stage.shows(dragon, form):
		if _stage != null:
			_stage.free()
		_stage = DragonStage.new(dragon, form)
	else:
		# Đổi tên, đổi ngôn ngữ hoặc xem con khác cùng dáng vẫn giữ được góc xoay.
		_stage.accessibility_name = dragon.display_name(I18n.locale)
	_stage.hungry = dragon.satiety < MoodRules.HUNGRY
	var frame: MarginContainer = MarginContainer.new()
	frame.size_flags_vertical = Control.SIZE_EXPAND_FILL
	frame.add_child(_stage)
	var over: VBoxContainer = UiKit.column(0)
	over.mouse_filter = Control.MOUSE_FILTER_IGNORE
	over.add_child(_traits_chip(dragon))
	var gap: Control = UiKit.spacer()
	gap.size_flags_vertical = Control.SIZE_EXPAND_FILL
	over.add_child(gap)
	over.add_child(_stage_buttons(dragon))
	var inset: MarginContainer = MarginContainer.new()
	inset.mouse_filter = Control.MOUSE_FILTER_IGNORE
	for edge: String in ["left", "top", "right", "bottom"]:
		inset.add_theme_constant_override("margin_" + edge, 14)
	inset.add_child(over)
	frame.add_child(inset)
	side.add_child(frame)


## Nguyên tố, độ hiếm và cấp nằm ngay trên khung cảnh.
static func _traits_chip(dragon: DragonState) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	line.add_child(UiKit.image(Art.element(dragon.element), 30))
	# Chữ lớn thì khung cảnh hẹp: chỉ giữ cấp, độ hiếm đã có ở màu viền khung.
	if Settings.text_scale <= 1.2:
		line.add_child(UiKit.rarity(dragon.rarity))
		line.add_child(UiKit.label("·", "SoftLabel"))
	line.add_child(UiKit.label(I18n.t("ui.hud.level", {"n": str(dragon.level)}), "NumberLabel"))
	var chip: PanelContainer = UiKit.panel("ChipPanel", line)
	chip.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	chip.mouse_filter = Control.MOUSE_FILTER_IGNORE
	chip.accessibility_name = I18n.t("element." + dragon.element)
	return chip


## Hai nút ‹ › ở hai mép khung để xem con trước, con sau trong cùng đàn mà không phải ra danh sách.
## Ở tab đầu, giữa hai nút là ngôi sao yêu thích và các việc ít dùng.
func _stage_buttons(dragon: DragonState) -> HBoxContainer:
	var line: HBoxContainer = UiKit.row(8)
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var state: IslandState = Session.state
	var herd: Array[DragonState] = state.dragons if state.dragon(dragon.id) != null else state.preserved
	var order: PackedStringArray = args.get("herd", PackedStringArray())
	if order.has(dragon.id):
		herd = []
		for id: String in order:
			var other: DragonState = state.any_dragon(id)
			if other != null:
				herd.append(other)
	var place: int = herd.find(dragon)
	if herd.size() > 1:
		line.add_child(_step_button("back", herd[posmod(place - 1, herd.size())]))
	line.add_child(UiKit.spacer())
	if _tab == "overview" and state.account.tutorial_done:
		line.add_child(_star_button(dragon, state.favorites.has(dragon.id)))
		line.add_child(UiKit.glyph_button("more", "ui.dprof.more", open_dialog.bind(_draw_more)))
		line.add_child(UiKit.spacer())
	if herd.size() > 1:
		line.add_child(_step_button("next", herd[(place + 1) % herd.size()]))
	for node: Control in line.get_children():
		if node is Button:
			node.custom_minimum_size.x = 64
	return line


func _step_button(kind: String, other: DragonState) -> Button:
	var node: Button = UiKit.glyph_button(kind, "ui.btn.view", _show_other.bind(other.id, _tab))
	node.accessibility_name = other.display_name(I18n.locale)
	return node


# ── Tổng quan ───────────────────────────────────────────────────────────────

func _overview(main: VBoxContainer, dragon: DragonState, state: IslandState, active: bool) -> void:
	var now: int = Session.server_now()
	var content: VBoxContainer = UiKit.column(16)
	content.alignment = BoxContainer.ALIGNMENT_CENTER
	var xp: String = "%s / %s XP" % [I18n.number(dragon.xp), I18n.number(dragon.next_xp)] if dragon.next_xp > 0 else I18n.t("ui.dprof.level_max")
	content.add_child(UiKit.stat_bar("xp", float(dragon.xp) / dragon.next_xp if dragon.next_xp > 0 else 1.0, xp))
	_needs(content, dragon)
	if dragon.age != DragonState.Age.ADULT:
		_ages(content, state, dragon, active)
	if dragon.stats != null:
		_combat(content, dragon)
	if dragon.age == DragonState.Age.ADULT and Settings.text_scale <= 1.2:
		_ready_skills(content, dragon)
	var idle: bool = active and state.account.tutorial_done and dragon.task == null and not dragon.evolving
	if dragon.task != null and dragon.task.end_at > now:
		_task_line(content, dragon)
	elif idle and Settings.text_scale > 1.2:
		content.add_child(BottomCard.work_button(dragon))
	var card: PanelContainer = _filling(content)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	main.add_child(keep_scroll("overview", card))
	var actions: HBoxContainer = UiKit.row()
	actions.alignment = BoxContainer.ALIGNMENT_END
	if idle and Settings.text_scale <= 1.2:
		actions.add_child(UiKit.flexible(BottomCard.work_button(dragon), 140))
	if active:
		if state.account.tutorial_done:
			var nourish: Button = UiKit.button(I18n.t("ui.nourish.open"), open_dialog.bind(_draw_nourish))
			nourish.disabled = not FeedRules.nourish_block(dragon).is_empty()
			actions.add_child(UiKit.flexible(nourish, 160))
		actions.add_child(UiKit.flexible(BottomCard.feed_button(state, dragon), 170))
	else:
		var wait: int = RosterRules.wait_seconds(dragon, now)
		if wait > 0:
			main.add_child(_roster_reason("ui.reason.roster_cooldown", dragon))
		var enter: Button = UiKit.button(I18n.t("ui.btn.move_to_island"), _enter.bind(dragon.id), "PrimaryButton")
		enter.disabled = wait > 0
		actions.add_child(enter)
	main.add_child(actions)


## Ba nhu cầu trên một hàng, chỉ ký hiệu và số. Có con số đáng lo thì mới nói thành lời.
func _needs(content: VBoxContainer, dragon: DragonState) -> void:
	var line: HBoxContainer = UiKit.row(14)
	content.add_child(line)
	for id: String in BioRules.MARKS:
		var value: int = BioRules.value(id, dragon)
		line.add_child(UiKit.gauge(id, value / 100.0, "%d%%" % value, BioRules.text(id, dragon), BioRules.MARKS[id]))
		if not BioRules.note(id, dragon).is_empty():
			content.add_child(UiKit.paragraph(BioRules.text(id, dragon), "ErrorLabel", 300))


## Ba tuổi của rồng với hình thật; tuổi đang có được tô sáng, dưới tuổi kế tiếp là giờ còn lại. Chạm để nghe cách lớn nhanh hơn.
func _ages(content: VBoxContainer, state: IslandState, dragon: DragonState, active: bool) -> void:
	var line: HBoxContainer = UiKit.row(10)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	for age: DragonState.Age in DragonState.Age.values() as Array[DragonState.Age]:
		var look: DragonState = DragonState.new()
		look.species_id = dragon.species_id
		look.known_genes = dragon.known_genes
		look.age = age
		if age > 0:
			line.add_child(Glyph.new("next", Palette.WOOD if age <= dragon.age + 1 else Palette.PLANK, 22))
		var step: VBoxContainer = UiKit.column(0)
		var face: TextureRect = Portraits.image(look, 72)
		face.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		UiKit.sticker(face)
		step.add_child(face)
		var note: Label = UiKit.sized(UiKit.label(I18n.t(look.age_key()), "NumberLabel" if age == dragon.age else "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER), 17)
		if Settings.is_large_text():
			note.autowrap_mode = TextServer.AUTOWRAP_WORD
		else:
			note.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
		step.add_child(note)
		var frame: PanelContainer = UiKit.panel("AgePanel" if age == dragon.age else "PlainPanel", step)
		frame.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		frame.modulate.a = 1.0 if age <= dragon.age + 1 else 0.6
		line.add_child(frame)
		if active and age == dragon.age + 1 and dragon.grows_at > Session.server_now():
			count_down(dragon.grows_at, func(left: int) -> void: note.text = I18n.countdown(left))
	var about: String = I18n.t("ui.growth.well_fed")
	if dragon.age == DragonState.Age.BABY:
		about = I18n.t("ui.growth.early") + "\n" + about
	var row: Button = UiKit.cell(line, func() -> void: pass, false, 0)
	row.theme_type_variation = "GhostButton"
	row.toggle_mode = false
	row.accessibility_name = about
	row.pressed.connect(func() -> void: Hint.above(row, about))
	content.add_child(row)
	if active and dragon.grows_at > Session.server_now() and dragon.catalyst_cut > 0 and state.item_count(BagRules.CATALYST) > 0:
		content.add_child(UiKit.button(I18n.t("ui.growth.catalyst", {"t": I18n.duration(dragon.catalyst_cut)}), Session.send.bind(BagRules.USE, BagRules.CATALYST, BagRules.growth_payload(dragon))))


## Ba kỹ năng mang ra trận; chạm để đổi.
func _ready_skills(content: VBoxContainer, dragon: DragonState) -> void:
	var line: HBoxContainer = UiKit.row(10)
	for slot: int in range(1, 4):
		var skill: DragonState.Skill = SkillRules.in_slot(dragon, slot)
		var open: bool = slot <= SkillRules.slots_at(dragon.level)
		var stack: VBoxContainer = UiKit.column(4)
		stack.alignment = BoxContainer.ALIGNMENT_CENTER
		stack.add_child(DragonSkillsTab.sign_of(Catalog.p1().skill(skill.id), 40) if skill != null else Glyph.new("plus" if open else "lock", Palette.PLANK, 40))
		stack.add_child(UiKit.small_caption(I18n.name_of(Catalog.p1().skill(skill.id).name) if skill != null
				else I18n.t("ui.skills.slot_empty") if open else I18n.t("ui.skills.slot_locked", {"n": str(SkillRules.unlock_level(slot))})))
		var node: Button = UiKit.cell(stack, select_tab.bind("skills"), false, 8)
		node.accessibility_name = I18n.t("ui.skills.slot_number", {"n": str(slot)})
		node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(node)
	content.add_child(line)


## Bốn chỉ số chính bằng ký hiệu và số. Chạm để xem tên, phần còn lại và chỉ số từ đâu mà có.
func _combat(content: VBoxContainer, dragon: DragonState) -> void:
	var line: GridContainer = GridContainer.new()
	line.columns = 2 if Settings.text_scale > 1.2 else 4
	line.add_theme_constant_override("h_separation", 12)
	line.add_theme_constant_override("v_separation", 8)
	var signs: Dictionary[String, Glyph] = {
		"hp": Glyph.new("heart", Palette.HEALTH, 34), "atk": Glyph.new("sword", Palette.WOOD, 34),
		"def": Glyph.new("shield", Palette.ENERGY, 34), "spd": Glyph.new("fast", Palette.MOSS, 34),
	}
	var values: Dictionary[String, int] = {"hp": dragon.stats.hp, "atk": dragon.stats.atk, "def": dragon.stats.def, "spd": dragon.stats.spd}
	for stat: String in signs:
		var pair: HBoxContainer = UiKit.row(8)
		pair.alignment = BoxContainer.ALIGNMENT_CENTER
		pair.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		pair.add_child(signs[stat])
		pair.add_child(UiKit.label(I18n.number(values[stat]), "NumberLabel"))
		line.add_child(pair)
	var open: Button = UiKit.cell(line, open_dialog.bind(_draw_sources))
	open.accessibility_name = I18n.t("ui.stat.source.title")
	content.add_child(open)


## Đổi thức ăn dư lấy EXP. Hộp thoại mở tiếp sau mỗi lần cho ăn để bấm nhiều lần.
func _draw_nourish(column: VBoxContainer) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.dragon(dragon_id())
	if dragon == null or not FeedRules.nourish_block(dragon).is_empty():
		close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(I18n.t("ui.nourish.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	column.add_child(UiKit.centred(I18n.t("ui.nourish.hint"), "SoftLabel"))
	column.add_child(UiKit.stat_bar("xp", float(dragon.xp) / dragon.next_xp, "%s · XP %s / %s" % [I18n.t("ui.hud.level", {"n": str(dragon.level)}), I18n.number(dragon.xp), I18n.number(dragon.next_xp)]))
	var owned: int = state.balance("food")
	column.add_child(UiKit.fact(I18n.t("ui.nourish.owned"), I18n.number(owned)))
	for levels: int in FeedRules.nourish_steps(dragon):
		var food: int = FeedRules.nourish_cost(dragon, levels)
		var step: Button = UiKit.button(I18n.t("ui.nourish.step", {"n": str(dragon.level + levels), "food": I18n.number(food)}), FeedRules.nourish(dragon, food), "PrimaryButton")
		step.disabled = food > owned
		column.add_child(WriteLock.guard(step))
	var need: int = FeedRules.nourish_cost(dragon, 1)
	if owned < need:
		if owned > 0:
			column.add_child(WriteLock.guard(UiKit.button(I18n.t("ui.nourish.all", {"food": I18n.number(owned)}), FeedRules.nourish(dragon, owned))))
		column.add_child(ShortageView.button({"food": need}, self))
	column.add_child(UiKit.button(I18n.t("ui.btn.close"), close_dialog))


## Mỗi chỉ số: phần của rồng, phần trang bị cộng thẳng, phần cộng theo phần trăm.
func _draw_sources(column: VBoxContainer) -> void:
	var dragon: DragonState = Session.state.any_dragon(dragon_id())
	if dragon == null or dragon.stats == null:
		close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(I18n.t("ui.stat.source.title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if not dragon.stats.body.is_empty():
		_source_table(column, dragon)
	else:
		for stat: String in StatRules.SPLIT:
			column.add_child(UiKit.fact(I18n.t("ui.stat." + stat), I18n.number(StatRules.total(dragon.stats, stat))))
	column.add_child(UiKit.fact(I18n.t("ui.stat.pace"), I18n.t("ui.stat.pace.value", {"n": str(dragon.stats.spd)})))
	column.add_child(UiKit.fact(I18n.t("ui.stat.crit"), I18n.decimal(dragon.stats.crit) + "%"))
	column.add_child(UiKit.fact(I18n.t("ui.stat.res"), I18n.decimal(dragon.stats.res) + "%"))
	column.add_child(UiKit.button(I18n.t("ui.btn.close"), close_dialog))


static func _source_table(column: VBoxContainer, dragon: DragonState) -> void:
	var grid: GridContainer = GridContainer.new()
	grid.columns = 5
	grid.add_theme_constant_override("h_separation", 24)
	grid.add_theme_constant_override("v_separation", 12)
	for head: String in ["", "ui.stat.source.body", "ui.stat.source.gear", "ui.stat.source.bonus", "ui.stat.source.total"]:
		grid.add_child(_source_cell("" if head.is_empty() else I18n.t(head), "SoftLabel"))
	for stat: String in StatRules.SPLIT:
		grid.add_child(_source_cell(I18n.t("ui.stat." + stat), "SoftLabel", HORIZONTAL_ALIGNMENT_LEFT))
		for part: int in [dragon.stats.body[stat], dragon.stats.gear[stat], StatRules.bonus(dragon.stats, stat)] as Array[int]:
			grid.add_child(_source_cell(I18n.number(part) if part != 0 else "–", ""))
		grid.add_child(_source_cell(I18n.number(StatRules.total(dragon.stats, stat)), "NumberLabel"))
	column.add_child(grid)
	column.add_child(UiKit.paragraph(I18n.t("ui.stat.source.note"), "SoftLabel"))


static func _source_cell(text: String, variation: String, align: HorizontalAlignment = HORIZONTAL_ALIGNMENT_RIGHT) -> Label:
	var cell: Label = UiKit.label(text, variation, align)
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return cell


## Ngôi sao vàng là yêu thích: dễ tìm lại, và không thả nhầm được.
static func _star_button(dragon: DragonState, on: bool) -> Button:
	var node: Button = UiKit.glyph_button("star", "ui.favorite.remove" if on else "ui.favorite.add", Session.send.bind(RosterRules.FAVORITE, dragon.id, RosterRules.favorite_payload(not on)))
	(node.get_child(0) as Glyph).tint = Palette.HONEY if on else Palette.PLANK
	return node


## Các việc ít dùng của một con rồng: đổi tên, làm đại diện, vào Khu bảo tồn, thả về tự nhiên. Việc chưa làm được thì nói lý do ngay dưới nút.
func _draw_more(column: VBoxContainer) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.any_dragon(dragon_id())
	if dragon == null:
		close_dialog.call_deferred()
		return
	column.add_child(UiKit.label(dragon.display_name(I18n.locale), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	# Hai nút này chung một hàng, nếu không hộp thoại cao hơn màn hình khi có đủ các dòng lý do.
	var about: HBoxContainer = UiKit.row()
	if MemoryRules.is_open(state):
		about.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.memory.open"), open_dialog.bind(DragonMemories.draw.bind(self, dragon.id)))))
	about.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.rename.open"), func() -> void:
		close_dialog()
		Router.open("rename_dragon", {"id": dragon.id}))))
	column.add_child(about)
	var represent: Button = UiKit.button(I18n.t("ui.represent.set"), func() -> void:
		if Session.send(RosterRules.REPRESENT, dragon.id, ""):
			close_dialog())
	column.add_child(WriteLock.guard(represent))
	var wait: int = RosterRules.represent_wait(state, Session.server_now())
	var reason: String = ""
	if RosterRules.representative(state) == dragon.id:
		reason = I18n.t("ui.represent.is")
	elif state.dragon(dragon.id) == null:
		reason = I18n.t("ui.represent.preserved")
	elif wait > 0:
		reason = I18n.t("ui.represent.wait", {"t": I18n.countdown(wait)})
	represent.disabled = not reason.is_empty()
	if represent.disabled:
		column.add_child(UiKit.centred(reason, "SoftLabel"))
	if state.dragon(dragon.id) != null and HerdShow.can_choose(state):
		var on: bool = HerdShow.shown(state).has(dragon.id)
		var show_it: Button = UiKit.button(I18n.t("ui.show.hide_one" if on else "ui.show.show_one"), func() -> void:
			HerdShow.toggle(Session.state, dragon.id)
			close_dialog())
		show_it.disabled = not on and HerdShow.is_full(state)
		column.add_child(show_it)
		if show_it.disabled:
			column.add_child(UiKit.centred(I18n.t("ui.show.full", {"n": str(HerdShow.most())}), "SoftLabel"))
	if state.dragon(dragon.id) != null:
		var stay: String = RosterRules.leave_block(state, dragon, Session.server_now())
		var leave: Button = UiKit.button(I18n.t("ui.btn.move_to_sanctuary"), func() -> void:
			if Session.send(RosterRules.MOVE, dragon.id, RosterRules.payload(Session.state, dragon, "preserved")):
				close_dialog())
		leave.disabled = not stay.is_empty()
		column.add_child(WriteLock.guard(leave))
		# Cùng một lý do với nút thả ngay dưới thì chỉ nói một lần.
		if leave.disabled and I18n.t(stay) != I18n.t(RosterRules.release_block(state, dragon)):
			column.add_child(UiKit.centred(I18n.t(stay, {"t": I18n.countdown(RosterRules.wait_seconds(dragon, Session.server_now()))}), "SoftLabel"))
	var release: Button = UiKit.button(I18n.t("ui.release.open"), open_dialog.bind(_draw_release))
	var block: String = RosterRules.release_block(state, dragon)
	release.disabled = not block.is_empty()
	column.add_child(release)
	if release.disabled:
		column.add_child(UiKit.centred(I18n.t(block), "SoftLabel"))
	var back: Button = UiKit.button(I18n.t("ui.btn.close"), close_dialog)
	back.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(back)


## Xem trước rồi giữ nút hai giây: thả rồi không lấy lại được (S32 §2.8).
func _draw_release(column: VBoxContainer) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.any_dragon(dragon_id())
	if dragon == null or not RosterRules.release_block(state, dragon).is_empty():
		close_dialog.call_deferred()
		return
	column.add_child(UiKit.centred(I18n.t("ui.release.title", {"name": dragon.display_name(I18n.locale)}), "TitleLabel"))
	var reward: Dictionary[String, int] = RosterRules.release_reward(state, dragon)
	if reward.is_empty():
		column.add_child(UiKit.centred(I18n.t("ui.release.no_reward", {"n": str(RosterRules.REWARDED_PER_DAY)}), "SoftLabel"))
	else:
		var gains: HBoxContainer = UiKit.amounts(reward)
		gains.alignment = BoxContainer.ALIGNMENT_CENTER
		column.add_child(gains)
	column.add_child(UiKit.centred(I18n.t("ui.release.keeps"), "SoftLabel"))
	column.add_child(UiKit.centred(I18n.t("ui.release.final"), "ErrorLabel"))
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(WriteLock.guard(HoldButton.new(I18n.t("ui.release.hold"), func() -> void:
		if Session.send(RosterRules.RELEASE, dragon.id, ""):
			close_dialog())))
	line.add_child(UiKit.button(I18n.t("ui.release.stay"), close_dialog, "PrimaryButton"))
	column.add_child(line)


## Việc đang làm và giờ xong; việc ở công trình thì gọi về được ngay.
func _task_line(care: VBoxContainer, dragon: DragonState) -> void:
	var line: HBoxContainer = UiKit.row()
	var task: Label = UiKit.paragraph("", "SoftLabel", 200)
	task.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	task.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(task)
	if dragon.task.kind == WorkRules.KIND or dragon.task.kind == WorkRules.BUILD_KIND:
		line.add_child(UiKit.button(I18n.t("ui.work.recall"), Session.send.bind(WorkRules.REST, dragon.id, "")))
	care.add_child(line)
	if WorkRules.is_waiting(dragon.task):
		task.text = I18n.t("ui.task.waiting", {"building": I18n.name_of(dragon.task.building_name)})
	else:
		count_down(dragon.task.end_at, func(left: int) -> void: task.text = task_text(dragon.task, left))


static func _filling(content: Control) -> PanelContainer:
	var card: PanelContainer = UiKit.panel("CardPanel", content)
	card.size_flags_vertical = Control.SIZE_EXPAND_FILL
	return card


func _roster_reason(key: String, dragon: DragonState) -> Label:
	var reason: Label = UiKit.paragraph(I18n.t(key), "SoftLabel", 200)
	reason.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	if key == "ui.reason.roster_cooldown":
		count_down(dragon.last_roster_move_at + RosterRules.COOLDOWN, func(left: int) -> void:
			reason.text = I18n.t(key, {"t": I18n.countdown(left)}))
	return reason


## Đàn đã đầy thì phải chọn một rồng rảnh để đổi chỗ.
func _enter(id: String) -> void:
	var state: IslandState = Session.state
	if not RosterRules.active_full(state):
		Session.send(RosterRules.MOVE, id, RosterRules.payload(state, state.preserved_dragon(id), "active"))
		return
	pick_dragon(I18n.t("ui.roster.swap.title"), state.dragons,
		func(other: DragonState) -> String: return _swap_block(other),
		func(other: DragonState) -> bool:
			var dragon: DragonState = Session.state.preserved_dragon(id)
			return dragon != null and Session.send(RosterRules.MOVE, id, RosterRules.payload(Session.state, dragon, "active", other.id)))


static func _swap_block(other: DragonState) -> String:
	var now: int = Session.server_now()
	var key: String = RosterRules.leave_block(Session.state, other, now, true)
	return I18n.t(key, {"t": I18n.countdown(RosterRules.wait_seconds(other, now))}) if not key.is_empty() else ""


# ── Di truyền ───────────────────────────────────────────────────────────────

## Bậc thành thạo nguyên tố chủ đạo, thưởng đang có và cách lên bậc.
func _mastery(column: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	var level: int = MasteryRules.level(dragon, state)
	var most: int = MasteryRules.cap(dragon)
	var head: HBoxContainer = UiKit.row(12)
	head.add_child(UiKit.label(I18n.t("ui.mastery.level", {"n": str(level), "max": str(most)}), "NumberLabel"))
	var points: int = MasteryRules.experience(dragon, state)
	if level < most:
		var next: int = MasteryRules.needed(level + 1)
		head.add_child(UiKit.bar(float(points) / next, "%s / %s" % [I18n.number(points), I18n.number(next)]))
	column.add_child(head)
	if level > 0:
		column.add_child(UiKit.paragraph(I18n.t("ui.mastery.bonus", {"n": str(MasteryRules.bonus(level)), "element": I18n.t("element." + dragon.element)}), "", 300))
	var next_step: String = I18n.t("ui.mastery.how", {"win": str(MasteryRules.gain(true)), "loss": str(MasteryRules.gain(false))})
	if level == most:
		next_step = I18n.t("ui.mastery.cap_evolve" if EvolutionRules.choices(dragon).any(EvolutionRules.is_open.bind(state)) else "ui.mastery.cap")
	column.add_child(UiKit.paragraph(next_step, "SoftLabel", 300))


func _genes(main: VBoxContainer, dragon: DragonState, state: IslandState, active: bool) -> void:
	var content: VBoxContainer = UiKit.column(14)
	var elements: VBoxContainer = UiKit.column(6)
	elements.add_child(UiKit.label(I18n.t("ui.gene.elements"), "HeadingLabel"))
	var order: PackedStringArray = [dragon.element]
	for id: String in dragon.secondary_elements:
		if not order.has(id):
			order.append(id)
	for id: String in order:
		var line: HBoxContainer = UiKit.element(id)
		for stat: DragonState.ElementStat in dragon.element_stats:
			if stat.element == id:
				var text: String = "%s %d" % [I18n.t("ui.gene.col.affinity"), stat.affinity]
				if id != dragon.element or not MasteryRules.is_open(state):
					text += " · %s %d" % [I18n.t("ui.gene.col.mastery"), stat.mastery]
				var values: Label = UiKit.trimmed(UiKit.label(text, "SoftLabel", HORIZONTAL_ALIGNMENT_RIGHT))
				values.size_flags_horizontal = Control.SIZE_EXPAND_FILL
				line.add_child(values)
		elements.add_child(line)
		if id == dragon.element and MasteryRules.is_open(state):
			_mastery(elements, dragon, state)
	content.add_child(UiKit.panel("CardPanel", elements))

	_potentials(content, dragon, state)
	if TemperRules.is_known(dragon):
		var temper: VBoxContainer = UiKit.column(8)
		temper.add_child(UiKit.label(I18n.t("ui.gene.personality"), "HeadingLabel"))
		var traits: VBoxContainer = UiKit.column(4)
		for gene: String in TemperRules.GENES:
			traits.add_child(_gene_fact(GeneRules.name_of(gene), TemperRules.text(dragon, gene)))
		temper.add_child(traits)
		content.add_child(UiKit.panel("CardPanel", temper))
	var looks: PackedStringArray = GeneRules.known_looks(dragon)
	if not looks.is_empty():
		var look: VBoxContainer = UiKit.column(8)
		look.add_child(UiKit.label(I18n.t("ui.gene.looks"), "HeadingLabel"))
		# Mỗi dòng một gen: tên màu và kiểu dáng dài, chia hai cột thì tên gen bị cắt.
		for gene: String in looks:
			look.add_child(_gene_fact(GeneRules.name_of(gene), GeneRules.look_text(dragon, gene)))
		content.add_child(UiKit.panel("CardPanel", look))

	var family: VBoxContainer = UiKit.column(8)
	var head: HBoxContainer = UiKit.row()
	var caption: Label = UiKit.label(I18n.t("ui.gene.parents"), "HeadingLabel")
	caption.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(caption)
	family.add_child(head)
	# Dòng cổ của họ rồng và câu khắc trên di tích (LORE §3); chỉ là chuyện kể, không cộng gì.
	var line_id: String = Catalog.p1().species(dragon.species_id).family
	family.add_child(UiKit.paragraph(I18n.t("ui.line.quote", {"name": I18n.t("ui.line.name." + line_id), "words": I18n.t("ui.line.words." + line_id)}), "SoftLabel"))
	var parents: PackedStringArray = Lineage.known_parents(state, dragon.id)
	if parents.is_empty():
		family.add_child(UiKit.label(I18n.t("ui.godot.no_parents"), "SoftLabel"))
	else:
		family.add_child(_relatives(parents, state))
		head.add_child(UiKit.button(I18n.t("ui.gene.tree"), open_dialog.bind(_draw_tree.bind(dragon.id))))
	if state.third_forms_enabled and state.heirs.has(dragon.id):
		var blood: HBoxContainer = UiKit.row(8)
		blood.add_child(Glyph.new("check", Palette.MOSS, 26))
		var words: Label = UiKit.paragraph(I18n.t("ui.gene.lineage"), "NumberLabel")
		words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		blood.add_child(words)
		family.add_child(blood)
	var children: Array[DragonState] = Lineage.children_of(state, dragon.id)
	if not children.is_empty():
		family.add_child(UiKit.label(I18n.t("ui.gene.children", {"n": str(children.size())}), "HeadingLabel"))
		var ids: PackedStringArray = []
		for child: DragonState in children:
			ids.append(child.id)
		family.add_child(_relatives(ids, state))
	content.add_child(UiKit.panel("CardPanel", family))
	main.add_child(keep_scroll("genes", content))
	if active:
		_study_line(main, dragon, state)
		var line: HBoxContainer = UiKit.row()
		line.alignment = BoxContainer.ALIGNMENT_END
		if state.genome_enabled and not state.gene_studies.has(dragon.id) and not GeneRules.unknown(dragon).is_empty():
			line.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.gene.study"), _open_study), 120))
		var reason: String = BreedRules.reason(dragon, Session.server_now())
		if not reason.is_empty():
			line.add_child(BreedScreen.reason_label(self, reason, dragon))
		var breed: Button = UiKit.button(I18n.t("ui.dprof.breed"), Router.open.bind("breed", {"id": dragon.id}), "PrimaryButton")
		breed.disabled = not reason.is_empty()
		line.add_child(breed)
		main.add_child(line)


## Tiềm năng chia hai nhóm: chiến đấu và công việc. Gen chưa biết hiện dấu hỏi.
func _potentials(content: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	var genes: PackedStringArray = GeneRules.potentials()
	var known: int = 0
	var best: int = 0
	for gene: String in genes:
		var points: int = GeneRules.value(dragon, gene)
		known += 1 if points >= 0 else 0
		best += 1 if points >= 0 and GeneRules.stars(points) == 5 else 0
	if known == 0 and not state.genome_enabled:
		return
	var card: VBoxContainer = UiKit.column(8)
	card.add_child(UiKit.section(I18n.t("ui.gene.potentials"), "%d/%d" % [known, genes.size()]))
	if best >= 2:
		card.add_child(UiKit.label(I18n.t("ui.gene.outstanding"), "NumberLabel"))
	var grid: GridContainer = _pairs()
	grid.add_child(_wide(UiKit.label(I18n.t("ui.gene.combat"), "NumberLabel")))
	grid.add_child(_wide(UiKit.label(I18n.t("ui.gene.work"), "NumberLabel")))
	for i: int in GeneRules.COMBAT:
		for gene: String in [genes[i], genes[i + GeneRules.COMBAT]] as Array[String]:
			var text: String = GeneRules.value_text(dragon, gene)
			grid.add_child(_gene_fact(GeneRules.name_of(gene), I18n.t("ui.gene.score", {"n": text}) if GeneRules.value(dragon, gene) >= 0 else text))
	card.add_child(grid)
	if known < genes.size():
		card.add_child(UiKit.paragraph(I18n.t("ui.gene.unknown_note" if dragon.age == DragonState.Age.ADULT else "ui.gene.young_note"), "SoftLabel"))
	content.add_child(UiKit.panel("CardPanel", card))


static func _pairs() -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 40)
	grid.add_theme_constant_override("v_separation", 6)
	return grid


static func _gene_fact(name: String, value: String) -> Control:
	var line: HBoxContainer = UiKit.fact(name, value)
	UiKit.trimmed(line.get_child(0) as Label, 100)
	return _wide(line)


static func _wide(node: Control) -> Control:
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _study_line(main: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	if not state.gene_studies.has(dragon.id):
		return
	var study: GeneRules.Study = state.gene_studies[dragon.id]
	var label: Label = UiKit.centred("", "NumberLabel")
	main.add_child(label)
	count_down(study.end_at, func(left: int) -> void: label.text = I18n.t("ui.gene.studying", {"name": GeneRules.name_of(study.gene), "t": I18n.countdown(left)}))


func _open_study() -> void:
	_gene = ""
	open_dialog(_draw_study)


## Chọn một gen chưa biết rồi trả thức ăn để phân tích.
func _draw_study(column: VBoxContainer) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.dragon(dragon_id())
	if dragon == null or state.gene_studies.has(dragon.id):
		close_dialog()
		return
	column.add_child(UiKit.label(I18n.t("ui.gene.study"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var level: int = ResearchRules.total(GeneRules.LEVEL, state)
	if level == 0:
		column.add_child(UiKit.centred(I18n.t("ui.research.needs", {"name": ResearchRules.name_of(GeneRules.TECHS[0]), "n": "1"}), "NumberLabel"))
		if ResearchRules.academy_level(state) > 0:
			column.add_child(dialog_actions(I18n.t("ui.research.open"), Router.open.bind("research")))
		else:
			column.add_child(UiKit.centred(I18n.t("ui.research.needs_academy"), "SoftLabel"))
			_close_button(column)
		return
	var genes: PackedStringArray = GeneRules.unknown(dragon)
	if not genes.has(_gene):
		_gene = ""
	var grid: GridContainer = _pairs()
	grid.add_theme_constant_override("h_separation", 12)
	grid.add_theme_constant_override("v_separation", 10)
	var locked: bool = false
	for gene: String in genes:
		if GeneRules.level_of(gene) > level:
			locked = true
			continue
		if _gene.is_empty():
			_gene = gene
		var cell: Button = UiKit.cell(UiKit.trimmed(UiKit.label(GeneRules.name_of(gene), "NumberLabel")), _pick_gene.bind(gene), gene == _gene)
		cell.accessibility_name = GeneRules.name_of(gene)
		grid.add_child(_wide(cell))
	if grid.get_child_count() > 0:
		var scroll: ScrollContainer = keep_scroll("study", grid)
		scroll.custom_minimum_size.y = 300
		column.add_child(scroll)
	else:
		grid.free()
	if locked:
		column.add_child(UiKit.centred(I18n.t("ui.gene.hidden_needs", {"name": ResearchRules.name_of(GeneRules.TECHS[1])}), "SoftLabel"))
	if _gene.is_empty():
		_close_button(column)
		return
	var cost: HBoxContainer = UiKit.amounts(GeneRules.cost(_gene, state), state)
	cost.alignment = BoxContainer.ALIGNMENT_CENTER
	cost.add_child(UiKit.label(I18n.duration(GeneRules.seconds(_gene)), "NumberLabel"))
	column.add_child(cost)
	var problem: String = GeneRules.error(dragon, _gene, state)
	if not problem.is_empty():
		column.add_child(UiKit.centred(BuildRules.missing_text(GeneRules.cost(_gene, state), state) if problem == "INSUFFICIENT" else I18n.error_text(problem), "ErrorLabel"))
	if problem == "INSUFFICIENT":
		var line: HBoxContainer = UiKit.row(20)
		line.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(UiKit.button(I18n.t("ui.btn.cancel"), close_dialog))
		line.add_child(ShortageView.button(GeneRules.cost(_gene, state), self))
		column.add_child(line)
		return
	column.add_child(dialog_actions(I18n.t("ui.gene.study_ok"), Session.send.bind(GeneRules.STUDY, dragon.id, "gene=" + _gene), not problem.is_empty()))


func _close_button(column: VBoxContainer) -> void:
	var close: Button = UiKit.button(I18n.t("ui.btn.close"), close_dialog)
	close.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	column.add_child(close)


func _pick_gene(gene: String) -> void:
	_gene = gene
	render()


## Người thân còn trong đàn thì chạm được để mở hồ sơ.
func _relatives(ids: PackedStringArray, state: IslandState) -> Control:
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 12)
	flow.add_theme_constant_override("v_separation", 10)
	for id: String in ids:
		var owned: DragonState = state.any_dragon(id)
		if owned == null:
			flow.add_child(UiKit.panel("ChipPanel", UiKit.label("%s · %s" % [Lineage.name_of(state, id), I18n.t("ui.gene.released")], "SoftLabel")))
			continue
		var line: HBoxContainer = UiKit.row(8)
		line.add_child(UiKit.dragon(owned, 52))
		line.add_child(UiKit.label(owned.display_name(I18n.locale), "NumberLabel"))
		flow.add_child(UiKit.cell(line, _show_other.bind(id), false, 8))
	return flow


## [param root] là con đứng dưới cùng của cây: rồng đang xem, hoặc một tổ tiên khi đi ngược lên.
func _draw_tree(column: VBoxContainer, root: String) -> void:
	var state: IslandState = Session.state
	column.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.gtree.title", {"name": Lineage.name_of(state, root)}), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER)))
	column.add_child(FamilyTree.new(state, root, _show_other, func(elder: String) -> void: open_dialog(_draw_tree.bind(elder))))
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	if root != dragon_id():
		line.add_child(UiKit.button(I18n.t("ui.gtree.back", {"name": Lineage.name_of(state, dragon_id())}), open_dialog.bind(_draw_tree.bind(dragon_id()))))
	line.add_child(UiKit.button(I18n.t("ui.btn.close"), close_dialog))
	column.add_child(line)


func _show_other(id: String, tab: String = "genes") -> void:
	close_dialog()
	args = {"id": id, "herd": args.get("herd", PackedStringArray())}
	_tab = tab
	_skills = DragonSkillsTab.new(self, "")
	_gear = DragonGearTab.new(self)
	render()


# ── Dùng chung ──────────────────────────────────────────────────────────────

static func task_text(task: DragonState.Task, left: int) -> String:
	var time: String = I18n.countdown(left)
	match task.kind:
		"build", "breed", "expedition", "core", WorkRules.KIND:
			return I18n.t("ui.task." + task.kind, {"building": I18n.name_of(task.building_name), "t": time})
		_:
			return "%s · %s" % [I18n.t("ui.reason.busy"), time]

class_name DragonSkillsTab
extends RefCounted
## Tab Kỹ năng của hồ sơ rồng: ô trang bị, kỹ năng đã học, cuộn trong túi.

## Giữ từng này giây thì so sánh.
const HOLD: float = 0.5

var _window: DragonScreen
## Mã kỹ năng đang chọn, đã học hoặc từ cuộn.
var _picked: String = ""
## Kỹ năng đang so với cái đã chọn, rỗng là không so (S34 §5).
var _versus: String = ""


func _init(window: DragonScreen, scroll: String) -> void:
	_window = window
	var skill: Catalog.Skill = Catalog.p1().skill_of_scroll(scroll)
	if skill != null:
		_picked = skill.id


func draw(side: VBoxContainer, main: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	var known: DragonState.Skill = SkillRules.find(dragon, _picked)
	var def: Catalog.Skill = Catalog.p1().skill(_picked)
	var lessons: Array[Catalog.Skill] = SkillRules.lessons(dragon, state, Session.server_now())
	if known == null and not lessons.has(def):
		def = null
	if def == null:
		_window.draw_portrait(side, dragon)
		side.add_child(UiKit.label(I18n.t("ui.skills.pick"), "SoftLabel", HORIZONTAL_ALIGNMENT_CENTER))
	elif Catalog.p1().skill(_versus) != null:
		_compare(side, dragon, def, Catalog.p1().skill(_versus))
	else:
		_detail(side, dragon, state, def, known)

	var head: HBoxContainer = UiKit.row(20)
	head.add_child(UiKit.paragraph(I18n.t("ui.skills.slots"), "HeadingLabel"))
	head.add_child(UiKit.label(I18n.t("ui.skills.books", {"n": I18n.number(state.item_count(SkillRules.BOOK))}), "NumberLabel"))
	main.add_child(head)
	var slots: HBoxContainer = UiKit.row(8)
	for slot: int in range(1, SkillRules.slot_max() + 1):
		slots.add_child(_slot(dragon, slot, known))
	main.add_child(slots)
	var list: VBoxContainer = UiKit.column()
	# Chữ lớn thì hai bộ cuộn theo danh sách, để danh sách còn đủ chỗ.
	SkillSetsRow.draw(list if Settings.is_large_text() else main, _window, dragon, state)
	list.add_child(UiKit.label(I18n.t("ui.skills.known", {"n": str(dragon.skills.size())}), "HeadingLabel"))
	var learned: GridContainer = _grid()
	for skill: DragonState.Skill in dragon.skills:
		learned.add_child(_card(Catalog.p1().skill(skill.id), skill))
	list.add_child(learned)
	if def != null and dragon.skills.size() + lessons.size() > 1:
		list.add_child(UiKit.paragraph(I18n.t("ui.skills.hold_hint"), "SoftLabel"))
	list.add_child(UiKit.section(I18n.t("ui.skills.learn_title"), "", ScrollScreen.entry(state)))
	var scrolls: GridContainer = _grid()
	for skill: Catalog.Skill in lessons:
		var teachers: Array[DragonState] = SkillRules.teachers(dragon, skill.id, state, Session.server_now())
		scrolls.add_child(_card(skill, null, "" if teachers.is_empty() else I18n.t("ui.skills.teacher", {"name": teachers[0].display_name(I18n.locale)})))
	if scrolls.get_child_count() == 0:
		scrolls.free()
		list.add_child(UiKit.paragraph(I18n.t("ui.skills.no_scroll"), "SoftLabel"))
	else:
		list.add_child(scrolls)
	var scroll: ScrollContainer = _window.keep_scroll("skills", list)
	scroll.set_drag_forwarding(Callable(), _can_land, _drop_out)
	main.add_child(scroll)


static func effect_text(def: Catalog.Skill, level: int) -> String:
	return I18n.t("ui.skills.fx." + def.effect, {"v": I18n.decimal(def.values[level - 1])})


func _slot(dragon: DragonState, slot: int, picked: DragonState.Skill) -> Control:
	var content: VBoxContainer = UiKit.column(2)
	content.alignment = BoxContainer.ALIGNMENT_CENTER
	var skill: DragonState.Skill = SkillRules.in_slot(dragon, slot)
	var open: bool = slot <= SkillRules.slots_at(dragon.level)
	var caption: String = I18n.t("ui.skills.slot_empty")
	if not open:
		content.add_child(Glyph.new("lock", Palette.PLANK, 34))
		caption = I18n.t("ui.skills.slot_locked", {"n": str(SkillRules.unlock_level(slot))})
	elif skill != null:
		content.add_child(sign_of(Catalog.p1().skill(skill.id), 34))
		caption = I18n.name_of(Catalog.p1().skill(skill.id).name)
	else:
		content.add_child(Glyph.new("plus", Palette.WOOD, 34))
	content.add_child(UiKit.small_caption(caption))
	var action: Callable = _pick.bind(skill.id) if skill != null else _equip.bind(dragon.id, slot)
	var node: Button = UiKit.cell(content, action, skill != null and skill.id == _picked, 4)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.disabled = not open or (skill == null and (picked == null or SkillRules.busy(dragon, Session.server_now(), false)))
	node.set_drag_forwarding(_lift.bind(dragon.id, skill), _can_land if open else func(_at: Vector2, _data: Variant) -> bool: return false, _land_on.bind(slot))
	return node


func _card(def: Catalog.Skill, skill: DragonState.Skill, note: String = "") -> Control:
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(sign_of(def, 48))
	var line_two: String = I18n.t("ui.skills.kind." + def.kind) if note.is_empty() else note
	if skill != null:
		line_two = "%s · %s" % [I18n.t("ui.skills.next", {"n": str(skill.level)}),
			I18n.t("ui.skills.slot_number", {"n": str(skill.slot)}) if skill.slot > 0 else line_two]
	line.add_child(UiKit.caption(I18n.name_of(def.name), UiKit.trimmed(UiKit.label(line_two, "SoftLabel"))))
	var node: Button = UiKit.cell(line, _pick.bind(def.id), def.id == _picked or def.id == _versus, 10)
	if not _picked.is_empty() and def.id != _picked:
		_on_hold(node, _set_versus.bind(def.id))
	node.accessibility_name = I18n.name_of(def.name)
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return node


func _detail(side: VBoxContainer, dragon: DragonState, state: IslandState, def: Catalog.Skill, known: DragonState.Skill) -> void:
	var info: VBoxContainer = UiKit.column(8)
	var head: HBoxContainer = UiKit.row()
	head.add_child(sign_of(def, 64))
	var names: VBoxContainer = UiKit.column(0)
	names.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	names.add_child(UiKit.paragraph(I18n.name_of(def.name), "HeadingLabel"))
	names.add_child(UiKit.paragraph(_kind(def), "SoftLabel"))
	if known != null and known.innate:
		names.add_child(UiKit.label(I18n.t("ui.skills.src.innate"), "SoftLabel"))
	head.add_child(names)
	info.add_child(head)
	info.add_child(UiKit.paragraph(I18n.name_of(def.description), "SoftLabel"))
	var level: int = known.level if known != null else 1
	info.add_child(UiKit.label(I18n.t("ui.skills.level", {"n": str(level), "max": str(SkillRules.max_level())}), "NumberLabel"))
	info.add_child(UiKit.paragraph(_numbers(def, level), "NumberLabel"))
	if known != null and level < SkillRules.max_level():
		info.add_child(UiKit.paragraph("%s: %s" % [I18n.t("ui.skills.next", {"n": str(level + 1)}), _numbers(def, level + 1)], "SoftLabel"))
	if SkillRules.NOT_APPLIED.has(def.effect):
		info.add_child(UiKit.paragraph(I18n.t("ui.skills.not_applied"), "ErrorLabel"))
	if known != null and level < SkillRules.max_level() and state.item_count(SkillRules.BOOK) < SkillRules.books_for(level + 1):
		_book_sources(info, state)
	side.add_child(_window.keep_scroll("skill", info))
	if known == null:
		_learn_actions(side, dragon, def, state)
	else:
		_known_actions(side, dragon, state, known)


## Thiếu sách thì chỉ luôn chỗ kiếm (S34 §6).
static func _book_sources(info: VBoxContainer, state: IslandState) -> void:
	var book: Catalog.Item = Catalog.p1().item(SkillRules.BOOK)
	info.add_child(UiKit.label(I18n.t("ui.skills.book_sources"), "HeadingLabel"))
	for source: Catalog.ItemSource in BagRules.sources(book, state).slice(0, BagScreen.SOURCES_SHOWN):
		info.add_child(BagScreen.source_row(source, book, state))


func _learn_actions(side: VBoxContainer, dragon: DragonState, def: Catalog.Skill, state: IslandState) -> void:
	var block: String = ""
	if dragon.skills.size() >= SkillRules.learned_max():
		block = I18n.t("ui.skills.learn_full")
	elif SkillRules.busy(dragon, Session.server_now(), true):
		block = I18n.error_text("DRAGON_BUSY")
	if not block.is_empty():
		side.add_child(UiKit.paragraph(block, "ErrorLabel"))
	var scroll: bool = state.item_count(def.scroll) > 0
	var teachers: Array[DragonState] = SkillRules.teachers(dragon, def.id, state, Session.server_now())
	if not teachers.is_empty():
		_teach_action(side, dragon, def, teachers[0], state, block.is_empty(), not scroll)
	if not scroll:
		return
	var learn: Button = UiKit.button(I18n.t("ui.skills.learn"), func() -> void:
		_window.confirm(I18n.t("ui.skills.learn_title"), func(column: VBoxContainer) -> void:
			column.add_child(UiKit.paragraph(I18n.t("ui.skills.use_scroll", {"name": I18n.name_of(def.name)}), "NumberLabel"))
			column.add_child(UiKit.paragraph(I18n.t("ui.skills.learn_note"), "SoftLabel"))
			if SkillRules.NOT_APPLIED.has(def.effect):
				column.add_child(UiKit.paragraph(I18n.t("ui.skills.not_applied"), "ErrorLabel")),
			I18n.t("ui.skills.learn"), Session.send.bind(SkillRules.LEARN, dragon.id, SkillRules.learn_payload(dragon, def))), "PrimaryButton")
	learn.disabled = not block.is_empty()
	side.add_child(UiKit.flexible(learn))


## Nhờ một con cùng họ dạy: trả vàng, thầy không mất gì. Có cuộn trong túi thì dùng cuộn là nút chính.
func _teach_action(side: VBoxContainer, dragon: DragonState, def: Catalog.Skill, teacher: DragonState, state: IslandState, ready: bool, main: bool) -> void:
	var name: String = teacher.display_name(I18n.locale)
	var cost: Dictionary[String, int] = {"gold": SkillRules.teach_price(state)}
	var working: bool = SkillRules.busy(teacher, Session.server_now(), true)
	if working:
		side.add_child(UiKit.paragraph(I18n.t("ui.skills.teacher_busy", {"name": name}), "ErrorLabel"))
	side.add_child(UiKit.amounts(cost, state))
	if ready and not working and state.balance("gold") < cost["gold"]:
		side.add_child(UiKit.flexible(ShortageView.button(cost, _window)))
		return
	var teach: Button = UiKit.button(I18n.t("ui.skills.teach", {"name": name}), func() -> void:
		_window.confirm(I18n.t("ui.skills.learn_title"), func(column: VBoxContainer) -> void:
			column.add_child(UiKit.paragraph(I18n.t("ui.skills.teach_ask", {"name": name, "skill": I18n.name_of(def.name)}), "NumberLabel"))
			column.add_child(UiKit.amounts(cost, Session.state))
			column.add_child(UiKit.paragraph(I18n.t("ui.skills.learn_note"), "SoftLabel"))
			if SkillRules.NOT_APPLIED.has(def.effect):
				column.add_child(UiKit.paragraph(I18n.t("ui.skills.not_applied"), "ErrorLabel")),
			I18n.t("ui.skills.learn"), Session.send.bind(SkillRules.TEACH, dragon.id, SkillRules.teach_payload(dragon, def, teacher))),
		"PrimaryButton" if main else "")
	teach.disabled = not ready or working
	side.add_child(UiKit.flexible(teach))


func _known_actions(side: VBoxContainer, dragon: DragonState, state: IslandState, known: DragonState.Skill) -> void:
	var busy: bool = SkillRules.busy(dragon, Session.server_now(), false)
	if busy:
		side.add_child(UiKit.label(I18n.error_text("DRAGON_BUSY"), "ErrorLabel"))
	var line: HBoxContainer = UiKit.row()
	var choose: Button = UiKit.button(I18n.t("ui.skills.equip" if known.slot == 0 else "ui.godot.change_slot"), _choose_slot.bind(dragon.id))
	choose.disabled = busy
	choose.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(UiKit.flexible(choose, 100))
	if known.slot > 0:
		var remove: Button = UiKit.button(I18n.t("ui.skills.unequip"), _equip.bind(dragon.id, 0))
		remove.disabled = busy
		remove.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(UiKit.flexible(remove, 100))
	side.add_child(line)
	if known.level < SkillRules.max_level():
		var need: int = SkillRules.books_for(known.level + 1)
		var short: int = need - state.item_count(SkillRules.BOOK)
		if short > 0:
			side.add_child(UiKit.paragraph(I18n.t("ui.skills.short", {"n": str(short)}), "SoftLabel"))
			if not busy:
				side.add_child(UiKit.flexible(ShortageView.button({}, _window, {SkillRules.BOOK: need})))
				return
		var upgrade: Button = UiKit.button(I18n.t("ui.skills.upgrade", {"n": str(need)}),
			Session.send.bind(SkillRules.UPGRADE, dragon.id, SkillRules.upgrade_payload(dragon, known)), "PrimaryButton")
		upgrade.disabled = busy or short > 0
		side.add_child(UiKit.flexible(upgrade))
	else:
		side.add_child(UiKit.label(I18n.t("ui.skills.max"), "SoftLabel"))


## Đảo có thể đồng bộ khi đang giữ một ô hoặc khi hộp đổi chỗ còn mở.
func _editable_dragon(dragon_id: String) -> DragonState:
	if Session.state == null or _window.dragon_id() != dragon_id:
		return null
	var dragon: DragonState = Session.state.dragon(dragon_id)
	return dragon if dragon != null and not SkillRules.busy(dragon, Session.server_now(), false) else null


## Còn ô trống thì lắp luôn; hết ô hoặc đang đổi chỗ thì hỏi ô nào.
func _choose_slot(dragon_id: String) -> void:
	var dragon: DragonState = _editable_dragon(dragon_id)
	if dragon == null:
		return
	var known: DragonState.Skill = SkillRules.find(dragon, _picked)
	if known == null:
		return
	if known.slot == 0:
		for slot: int in range(1, SkillRules.slots_at(dragon.level) + 1):
			if SkillRules.in_slot(dragon, slot) == null:
				_equip(dragon_id, slot)
				return
	_window.open_dialog(_draw_slot_dialog.bind(dragon_id))


func _draw_slot_dialog(column: VBoxContainer, dragon_id: String) -> void:
	var dragon: DragonState = _editable_dragon(dragon_id)
	column.add_child(UiKit.label(I18n.t("ui.skills.change_slot"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if dragon == null or SkillRules.find(dragon, _picked) == null:
		column.add_child(UiKit.label(I18n.error_text("DRAGON_BUSY"), "ErrorLabel"))
		column.add_child(UiKit.button(I18n.t("ui.btn.cancel"), _window.close_dialog))
		return
	for slot: int in range(1, SkillRules.slots_at(dragon.level) + 1):
		var skill: DragonState.Skill = SkillRules.in_slot(dragon, slot)
		var caption: String = I18n.name_of(Catalog.p1().skill(skill.id).name) if skill != null else I18n.t("ui.skills.slot_empty")
		var pick: Button = UiKit.button("%s · %s" % [I18n.t("ui.skills.slot_number", {"n": str(slot)}), caption], func() -> void:
			if _equip(dragon_id, slot):
				_window.close_dialog())
		pick.disabled = skill != null and skill.id == _picked
		column.add_child(WriteLock.guard(pick))
	column.add_child(UiKit.button(I18n.t("ui.btn.cancel"), _window.close_dialog))


func _equip(dragon_id: String, slot: int) -> bool:
	var dragon: DragonState = _editable_dragon(dragon_id)
	if dragon == null or slot < 0 or slot > SkillRules.slots_at(dragon.level) or SkillRules.find(dragon, _picked) == null:
		return false
	return Session.send(SkillRules.EQUIP, dragon_id, SkillRules.equip_payload(dragon, SkillRules.slots_after(dragon, _picked, slot)))


# Kéo ô sang ô khác để đổi chỗ, kéo ra danh sách để tháo (S34 §5).

func _lift(at: Vector2, dragon_id: String, skill: DragonState.Skill) -> Variant:
	if skill == null:
		return null
	var data: Dictionary = {"skill": skill.id, "dragon": dragon_id, "from": skill.slot}
	if not _can_land(at, data):
		return null
	var ghost: Control = Control.new()
	var art: Glyph = sign_of(Catalog.p1().skill(skill.id), 72)
	art.position = Vector2(-36, -36)
	ghost.add_child(art)
	_window.set_drag_preview(ghost)
	return data


func _can_land(_at: Vector2, data: Variant) -> bool:
	if not (data is Dictionary and data.get("skill") is String and data.get("dragon") is String and data.get("from") is int):
		return false
	var dragon: DragonState = _editable_dragon(data["dragon"])
	if dragon == null:
		return false
	var skill: DragonState.Skill = SkillRules.find(dragon, data["skill"])
	return skill != null and skill.slot > 0 and skill.slot == data["from"]


func _land_on(at: Vector2, data: Variant, slot: int) -> void:
	if not _can_land(at, data) or data["from"] == slot:
		return
	_picked = data["skill"]
	_versus = ""
	_equip(data["dragon"], slot)


func _drop_out(at: Vector2, data: Variant) -> void:
	_land_on(at, data, 0)


static func _on_hold(node: Button, action: Callable) -> void:
	var timer: Timer = Timer.new()
	timer.one_shot = true
	node.add_child(timer)
	node.button_down.connect(timer.start.bind(HOLD))
	node.button_up.connect(timer.stop)
	timer.timeout.connect(action)


func _set_versus(id: String) -> void:
	Juice.buzz(20)
	_versus = id
	_window.render()


## Hai cột ngang hàng, dòng nào khác nhau thì in đậm. Không nói cái nào hơn (D21.21).
func _compare(side: VBoxContainer, dragon: DragonState, first: Catalog.Skill, second: Catalog.Skill) -> void:
	side.add_child(UiKit.label(I18n.t("ui.skills.compare"), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var grid: GridContainer = GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 16)
	grid.add_theme_constant_override("v_separation", 10)
	for def: Catalog.Skill in [first, second] as Array[Catalog.Skill]:
		var head: VBoxContainer = UiKit.column(4)
		head.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var art: Glyph = sign_of(def, 52)
		art.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		head.add_child(art)
		head.add_child(UiKit.centred(I18n.name_of(def.name), "NumberLabel"))
		grid.add_child(head)
	var left: PackedStringArray = _facts(dragon, first)
	var right: PackedStringArray = _facts(dragon, second)
	for i: int in left.size():
		for text: String in [left[i], right[i]] as Array[String]:
			var cell: Label = UiKit.centred(text, "SoftLabel" if left[i] == right[i] else "NumberLabel")
			cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			grid.add_child(cell)
	side.add_child(_window.keep_scroll("compare", grid))
	side.add_child(UiKit.button(I18n.t("ui.skills.compare_close"), _pick.bind(_picked)))


## Cấp, loại, hiệu ứng và hồi chiêu; kỹ năng chưa học tính ở cấp 1.
static func _facts(dragon: DragonState, def: Catalog.Skill) -> PackedStringArray:
	var known: DragonState.Skill = SkillRules.find(dragon, def.id)
	var level: int = known.level if known != null else 1
	var wait: float = def.cooldowns[level - 1]
	return [
		I18n.t("ui.skills.level", {"n": str(level), "max": str(SkillRules.max_level())}), _kind(def), effect_text(def, level),
		I18n.t("ui.skills.cooldown", {"v": I18n.decimal(wait)}) if wait > 0 else I18n.t("ui.skills.always"),
	]


static func _kind(def: Catalog.Skill) -> String:
	return "%s · %s" % [I18n.t("ui.skills.kind." + def.kind), I18n.t("ui.skills.ctx.work" if SkillRules.is_work(def) else "ui.skills.ctx.combat")]


func _pick(id: String) -> void:
	_picked = id
	_versus = ""
	_window.render()


static func _numbers(def: Catalog.Skill, level: int) -> String:
	var text: String = effect_text(def, level)
	if def.cooldowns[level - 1] > 0:
		text += " · " + I18n.t("ui.skills.cooldown", {"v": I18n.decimal(def.cooldowns[level - 1])})
	return text


static func sign_of(def: Catalog.Skill, side: float) -> Glyph:
	var kinds: Dictionary[String, String] = {"active": "sword", "passive": "shield"}
	return Glyph.new(kinds.get(def.kind, "star") as String, Color("b5562f") if def.kind == "active" else Palette.MOSS, side)


static func _grid() -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 10)
	grid.add_theme_constant_override("v_separation", 10)
	return grid

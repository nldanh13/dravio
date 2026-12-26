class_name DragonEvolveTab
extends RefCounted
## Tab Tiến hóa của hồ sơ rồng (S38): chọn nhánh, xem trước hình, điều kiện, thứ tăng thêm và giá.
## Đang đổi hình thì hiện đồng hồ; tới giờ thì nhận hình mới.

var _window: DragonScreen
var _picked: String = ""
## Khung bên trái đang cho xem hình sau khi tiến hóa.
var _after: bool = true


func _init(window: DragonScreen) -> void:
	_window = window


func draw(side: VBoxContainer, main: VBoxContainer, dragon: DragonState, state: IslandState) -> void:
	var reached: Catalog.Evolution = Catalog.p1().evolution(dragon.form)
	var running: EvolutionRules.Running = EvolutionRules.running_of(dragon, state)
	var place: int = EvolutionRules.place_of(dragon, state)
	var branches: Array[Catalog.Evolution] = EvolutionRules.choices(dragon).filter(func(next: Catalog.Evolution) -> bool:
		return next.tier == 1 or EvolutionRules.is_open(next, state) or running != null or place >= 0)
	# Hết đường đi tiếp thì chỉ còn xem hình đang có.
	var settled: bool = branches.is_empty()
	var node: Catalog.Evolution = reached
	if running != null:
		node = Catalog.p1().evolution(running.node)
	elif place >= 0:
		node = Catalog.p1().evolution(state.evolution_queue[place].node)
	elif not settled:
		node = Catalog.p1().evolution(_picked)
		if node == null or not branches.has(node):
			node = branches[0]
	_preview(side, dragon, node, settled)
	var cards: HBoxContainer = UiKit.row(10)
	var line: Array[Catalog.Evolution] = branches.duplicate()
	if settled and reached.tier == 1:
		line = EvolutionRules.branches(dragon.species_id)
	elif reached != null:
		line.push_front(reached)
		if settled:
			line.push_front(Catalog.p1().evolution(reached.from))
	for branch: Catalog.Evolution in line:
		var had: bool = reached != null and (branch == reached or branch.id == reached.from)
		cards.add_child(_branch_cell(branch, branch == node, had, running != null or reached != null or place >= 0))
	main.add_child(cards)
	if running != null:
		_running(main, dragon, node, running)
	elif place >= 0:
		_waiting(main, dragon, node, place)
	elif settled:
		var done: VBoxContainer = UiKit.column(14)
		done.add_child(gains(node, dragon))
		done.add_child(UiKit.paragraph(I18n.t("ui.evo.later"), "SoftLabel"))
		main.add_child(_window.keep_scroll("evolve", done))
	else:
		_offer(main, dragon, node, state)


func _preview(side: VBoxContainer, dragon: DragonState, node: Catalog.Evolution, reached: bool) -> void:
	_window.draw_portrait(side, dragon, node.id if reached or _after else dragon.form)
	if reached:
		return
	var line: HBoxContainer = UiKit.row(8)
	for after: bool in [false, true]:
		line.add_child(UiKit.flexible(UiKit.tab(I18n.t("ui.evo.after" if after else "ui.evo.now"), after == _after, _show_after.bind(after), 0)))
	side.add_child(line)


func _show_after(after: bool) -> void:
	_after = after
	_window.render()


func _branch_cell(node: Catalog.Evolution, chosen: bool, reached: bool, settled: bool) -> Control:
	var info: VBoxContainer = UiKit.column(0)
	info.add_child(UiKit.paragraph(EvolutionRules.name_of(node.id), "NumberLabel"))
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.evo.reached") if reached else I18n.t("ui.evo.branch." + node.branch), "SoftLabel")))
	var line: HBoxContainer = UiKit.row(10)
	line.add_child(Glyph.new("sword" if node.branch == "assault" else "shield", node.accent.darkened(0.2), 36))
	line.add_child(info)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var cell: Button = UiKit.cell(line, _pick.bind(node.id), chosen, 10)
	cell.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	cell.accessibility_name = EvolutionRules.name_of(node.id)
	cell.disabled = settled and not chosen
	return cell


func _pick(id: String) -> void:
	_picked = id
	_after = true
	_window.render()


# ── Chọn và bắt đầu ─────────────────────────────────────────────────────────

func _offer(main: VBoxContainer, dragon: DragonState, node: Catalog.Evolution, state: IslandState) -> void:
	var content: VBoxContainer = UiKit.column(12)
	var needs: VBoxContainer = UiKit.column(4)
	needs.add_child(UiKit.label(I18n.t("ui.evo.needs"), "HeadingLabel"))
	var list: GridContainer = _pairs()
	needs.add_child(list)
	for need: EvolutionRules.Need in EvolutionRules.needs(dragon, node, state):
		# Câu dài đứng riêng cả hàng dưới bảng hai cột.
		(needs if need.id == "lineage" else list as Container).add_child(_need_line(need))
	content.add_child(UiKit.panel("CardPanel", needs))
	_add_gifts(content, node, state)
	content.add_child(gains(node, dragon))
	main.add_child(_window.keep_scroll("evolve", content))
	var reason: String = EvolutionRules.reason(dragon, node, state)
	if not reason.is_empty():
		main.add_child(UiKit.paragraph(reason, "ErrorLabel"))
	var line: HBoxContainer = UiKit.row(10)
	line.alignment = BoxContainer.ALIGNMENT_END
	var cost: Dictionary[String, int] = EvolutionRules.cost(node)
	var price: HBoxContainer = _price(node, cost, state)
	# Ba loại tài nguyên trở lên không còn chỗ đứng cạnh nút.
	var stacked: bool = Settings.is_large_text() or cost.size() > 2
	(main if stacked else line as Container).add_child(price)
	line.add_child(UiKit.label(I18n.duration(EvolutionRules.seconds(node)), "NumberLabel"))
	var waits: bool = EvolutionRules.must_wait(state)
	if waits and reason.is_empty():
		main.add_child(UiKit.paragraph(I18n.t("ui.evo.queue_places", {"a": str(state.evolution_queue.size()), "b": str(EvolutionRules.queue_capacity(state))}), "SoftLabel"))
	var action: Button = _step(dragon, node, state)
	if action == null:
		action = UiKit.button(I18n.t("ui.queue.add" if waits else "ui.evo.start"), _ask.bind(dragon, node), "PrimaryButton")
		action.disabled = not EvolutionRules.can_start(dragon, node, state)
	line.add_child(UiKit.flexible(action, 120))
	main.add_child(line)


## Việc phải làm trước khi tiến hóa được, đứng vào chỗ nút bắt đầu đang khóa. Null nếu không có lối nào.
func _step(dragon: DragonState, node: Catalog.Evolution, state: IslandState) -> Button:
	if not EvolutionRules.must_wait(state) and WorkRules.can_recall(dragon):
		return UiKit.button(I18n.t("ui.work.recall"), Session.send.bind(WorkRules.REST, dragon.id, ""), "PrimaryButton")
	var blocked: bool = false
	for need: EvolutionRules.Need in EvolutionRules.needs(dragon, node, state):
		if need.met == EvolutionRules.Met.NO and need.id == "level":
			return UiKit.button(I18n.t("ui.hatch.go_pve"), Router.open.bind("pve"), "PrimaryButton")
		if need.met == EvolutionRules.Met.NO and need.id == "skill":
			return UiKit.button(I18n.t("ui.dprof.tab.skills"), _window.select_tab.bind("skills"), "PrimaryButton")
		blocked = blocked or need.met == EvolutionRules.Met.NO
	if blocked:
		return null
	# Chỉ còn thiếu tài nguyên: nói thiếu bao nhiêu và kiếm ở đâu.
	var cost: Dictionary[String, int] = EvolutionRules.cost(node)
	var short: String = EvolutionRules.shortage(node, state)
	if not short.is_empty() and EvolutionRules.reason(dragon, node, state) == short:
		return ShortageView.button(cost, _window, EvolutionRules.items(node))
	return null


## Tài nguyên rồi vật phẩm. [param state] có thì món còn thiếu hiện màu đỏ.
static func _price(node: Catalog.Evolution, cost: Dictionary[String, int], state: IslandState = null) -> HBoxContainer:
	var line: HBoxContainer = UiKit.amounts(cost, state)
	var items: Dictionary[String, int] = EvolutionRules.items(node)
	for id: String in items:
		var pair: HBoxContainer = UiKit.row(5)
		pair.add_child(UiKit.item(Catalog.p1().item(id), 32))
		pair.add_child(UiKit.label(str(items[id]), "ErrorLabel" if state != null and state.item_count(id) < items[id] else "NumberLabel"))
		line.add_child(pair)
	return line


static func _need_line(need: EvolutionRules.Need) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	match need.met:
		EvolutionRules.Met.YES: line.add_child(Glyph.new("check", Palette.MOSS, 26))
		EvolutionRules.Met.NO: line.add_child(Glyph.new("close", Palette.HUNGER, 26))
		_: line.add_child(UiKit.label("?", "NumberLabel"))
	var text: Label = UiKit.paragraph(need.text, "SoftLabel" if need.met == EvolutionRules.Met.YES else "NumberLabel")
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(text)
	return line


## Thứ tăng thêm, trước và sau nếu biết con rồng nào sắp tiến hóa, rồi dòng cố định về thứ giữ nguyên (S38 §4: luôn thấy trước khi xác nhận).
static func gains(node: Catalog.Evolution, dragon: DragonState = null) -> Control:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t("ui.evo.gains"), "HeadingLabel"))
	var grid: GridContainer = _pairs()
	var facts: Dictionary[String, String] = {}
	for stat: String in node.gains:
		var after: int = -1 if dragon == null else StatRules.evolved(dragon, node, stat)
		facts[I18n.t("ui.stat." + stat)] = "+%d%%" % node.gains[stat] if after < 0 else "%s → %s%s" % [
				I18n.number(StatRules.total(dragon.stats, stat)), "" if StatRules.is_exact(dragon, stat) else "≈ ", I18n.number(after)]
	var next: bool = dragon != null and dragon.form == node.from
	var cap: int = EvolutionRules.level_cap(dragon) if next else 0
	facts[I18n.t("ui.evo.cap")] = "%d → %d" % [cap, cap + EvolutionRules.cap_bonus()] if next else "+%d" % EvolutionRules.cap_bonus()
	if next and MasteryRules.is_open(Session.state):
		facts[I18n.t("ui.evo.mastery_cap")] = "%d → %d" % [MasteryRules.cap(dragon), MasteryRules.cap(dragon) + 1]
	for title: String in facts:
		var fact: HBoxContainer = UiKit.fact(title, facts[title])
		fact.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		grid.add_child(fact)
	column.add_child(grid)
	column.add_child(UiKit.paragraph(I18n.t(_keep(node, Session.state)), "SoftLabel"))
	return UiKit.panel("CardPanel", column)


## Có quà EXP thì cấp và EXP sẽ tăng chứ không đứng yên.
static func _keep(node: Catalog.Evolution, state: IslandState) -> String:
	return "ui.evo.keep" if EvolutionRules.gifts(node, state).is_empty() else "ui.evo.keep_gift"


## Quà đang chờ cho lần đầu có hình này; không có thì không thêm gì.
static func _add_gifts(content: VBoxContainer, node: Catalog.Evolution, state: IslandState) -> void:
	var list: Array[Reward] = EvolutionRules.gifts(node, state)
	if not list.is_empty():
		content.add_child(gift_card(list))


static func gift_card(list: Array[Reward]) -> Control:
	var column: VBoxContainer = UiKit.column(6)
	column.add_child(UiKit.label(I18n.t("ui.evo.gifts"), "HeadingLabel"))
	column.add_child(UiKit.rewards(list))
	return UiKit.panel("CardPanel", column)


static func _pairs() -> GridContainer:
	var grid: GridContainer = GridContainer.new()
	grid.columns = UiKit.columns(2)
	grid.add_theme_constant_override("h_separation", 24)
	grid.add_theme_constant_override("v_separation", 4)
	return grid


func _ask(dragon: DragonState, node: Catalog.Evolution) -> void:
	_window.confirm(I18n.t("ui.evo.ask", {"name": EvolutionRules.name_of(node.id)}), func(column: VBoxContainer) -> void:
		var price: HBoxContainer = _price(node, EvolutionRules.cost(node), Session.state)
		price.alignment = BoxContainer.ALIGNMENT_CENTER
		price.add_child(UiKit.label(I18n.duration(EvolutionRules.seconds(node)), "NumberLabel"))
		column.add_child(price)
		column.add_child(UiKit.centred(I18n.t(_keep(node, Session.state))))
		column.add_child(UiKit.centred(I18n.t("ui.evo.queue_note" if EvolutionRules.must_wait(Session.state) else "ui.evo.no_speedup"), "SoftLabel")),
		I18n.t("ui.queue.add" if EvolutionRules.must_wait(Session.state) else "ui.evo.start"), _begin.bind(dragon.id, node.id))


static func _begin(dragon_id: String, node_id: String) -> bool:
	if not Session.send(EvolutionRules.QUEUE if EvolutionRules.must_wait(Session.state) else EvolutionRules.START, dragon_id, "node=" + node_id):
		return false
	AudioManager.play(AudioManager.Cue.EGG_START)
	return true


## Đã trả giá và giữ chỗ: vẫn sống như thường, tới lượt thì tự bắt đầu.
func _waiting(main: VBoxContainer, dragon: DragonState, node: Catalog.Evolution, place: int) -> void:
	var info: VBoxContainer = UiKit.column(10)
	info.add_child(UiKit.label(I18n.t("ui.evo.waiting", {"n": str(place + 1)}), "HeadingLabel"))
	info.add_child(UiKit.paragraph(I18n.t("ui.evo.queue_note"), "SoftLabel"))
	var content: VBoxContainer = UiKit.column(12)
	content.add_child(UiKit.panel("CardPanel", info))
	_add_gifts(content, node, Session.state)
	content.add_child(gains(node, dragon))
	main.add_child(_window.keep_scroll("evolve", content))
	var line: HBoxContainer = UiKit.row()
	line.alignment = BoxContainer.ALIGNMENT_END
	line.add_child(UiKit.button(I18n.t("ui.queue.remove"), Session.send.bind(EvolutionRules.UNQUEUE, dragon.id, "")))
	main.add_child(line)


# ── Đang đổi hình ───────────────────────────────────────────────────────────

func _running(main: VBoxContainer, dragon: DragonState, node: Catalog.Evolution, running: EvolutionRules.Running) -> void:
	var ready: bool = running.end_at <= Session.server_now()
	var info: VBoxContainer = UiKit.column(10)
	info.add_child(UiKit.label(I18n.t("ui.evo.ready") if ready else I18n.t("ui.evo.running", {"name": EvolutionRules.name_of(node.id)}), "HeadingLabel"))
	if not ready:
		var bar: ProgressBar = UiKit.bar(0.0, " ")
		var caption: Label = bar.get_child(0)
		info.add_child(bar)
		_window.count_down(running.end_at, func(left: int) -> void:
			bar.value = 1.0 - float(left) / EvolutionRules.seconds(node)
			caption.text = I18n.t("ui.evo.time", {"t": I18n.countdown(left)}))
		info.add_child(UiKit.paragraph(I18n.t("ui.evo.frozen"), "SoftLabel"))
	var content: VBoxContainer = UiKit.column(12)
	content.add_child(UiKit.panel("ReadyPanel" if ready else "CardPanel", info))
	_add_gifts(content, node, Session.state)
	content.add_child(gains(node, dragon))
	main.add_child(_window.keep_scroll("evolve", content))
	var line: HBoxContainer = UiKit.row()
	line.alignment = BoxContainer.ALIGNMENT_END
	if ready:
		line.add_child(WriteLock.guard(UiKit.button(I18n.t("ui.evo.claim"), _claim.bind(dragon.id, node.id), "PrimaryButton")))
	else:
		line.add_child(UiKit.button(I18n.t("ui.evo.cancel"), _ask_cancel.bind(dragon.id, node)))
	main.add_child(line)


func _ask_cancel(dragon_id: String, node: Catalog.Evolution) -> void:
	var dragon: DragonState = Session.state.dragon(dragon_id)
	_window.confirm(I18n.t("ui.evo.cancel.ask", {"name": dragon.display_name(I18n.locale)}), func(column: VBoxContainer) -> void:
		var back: HBoxContainer = _price(node, EvolutionRules.refund(node))
		back.alignment = BoxContainer.ALIGNMENT_CENTER
		column.add_child(back)
		column.add_child(UiKit.centred(I18n.t("ui.evo.cancel.back" if EvolutionRules.items(node).is_empty() else "ui.evo.cancel.back_items"))),
		I18n.t("ui.evo.cancel"), Session.send.bind(EvolutionRules.CANCEL, dragon_id, ""))


func _claim(dragon_id: String, node_id: String) -> void:
	if Session.send(EvolutionRules.CLAIM, dragon_id, ""):
		_window.celebrate_form(node_id)

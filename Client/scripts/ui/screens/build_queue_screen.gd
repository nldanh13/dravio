class_name BuildQueueScreen
extends GameWindow
## Bên trái là việc thợ đang làm, bên phải là các cấp chờ thợ theo thứ tự sẽ làm.


func _init() -> void:
	super("ui.queue.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var columns: HBoxContainer = UiKit.row(16)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var left: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(left, 50))
	left.add_child(UiKit.section(I18n.t("ui.queue.working"), "%d/%d" % [state.busy_builders(), state.account.builders_owned]))
	if not state.jobs.any(func(job: JobState) -> bool: return job.is_construction()):
		left.add_child(UiKit.empty(UiKit.image(Art.hud("build"), 110), I18n.t("ui.queue.all_free")))
	else:
		var working: VBoxContainer = UiKit.column(8)
		for job: JobState in state.jobs:
			if job.is_construction():
				working.add_child(_working(job, state))
		left.add_child(keep_scroll("working", working))
	var right: VBoxContainer = UiKit.column(10)
	columns.add_child(UiKit.share(right, 50))
	right.add_child(UiKit.section(I18n.t("ui.queue.waiting"), "%d/%d" % [state.build_orders.size(), BuildRules.queue_capacity(state)]))
	if state.build_orders.is_empty():
		right.add_child(UiKit.empty(Glyph.new("clock", Palette.PLANK, 110), I18n.t("ui.queue.empty")))
		return
	var waiting: VBoxContainer = UiKit.column(8)
	var starts: Array[int] = BuildRules.queue_starts(state, Session.server_now())
	for i: int in state.build_orders.size():
		waiting.add_child(_waiting(i, starts[i], state))
	right.add_child(keep_scroll("waiting", waiting))
	right.add_child(UiKit.paragraph(I18n.t("ui.queue.held"), "SoftLabel", 200))


func _working(job: JobState, state: IslandState) -> Control:
	var bar: ProgressBar = UiKit.bar(0.0, " ")
	var caption: Label = bar.get_child(0)
	var pause: WorkPause = state.work_pauses.get(job.target_id)
	if pause != null:
		bar.value = pause.done(job)
		caption.text = I18n.t("ui.crew.paused", {"t": I18n.countdown(pause.left)})
		var still: HBoxContainer = _line(state.building(job.target_id), job.target_level, bar)
		var resume: Button = UiKit.button(I18n.t("ui.crew.resume"), WorkRules.resume(job.target_id))
		resume.disabled = state.free_builders() < 1
		still.add_child(resume)
		return _card(still)
	var span: int = maxi(1, job.end_at - job.start_at)
	count_down(job.end_at, func(left: int) -> void:
		bar.value = 1.0 - float(left) / span
		caption.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
	var line: HBoxContainer = _line(state.building(job.target_id), job.target_level, bar)
	var free_at: int = job.end_at - SpecRules.free_seconds(state)
	if free_at <= Session.server_now():
		line.add_child(UiKit.button(I18n.t("ui.spec.finish"), Session.send.bind(SpecRules.FINISH, job.target_id, "")))
	else:
		count_down(free_at, func(_left: int) -> void: pass) # tới lúc đó màn dựng lại và có nút
	return _card(line)


func _waiting(index: int, start_at: int, state: IslandState) -> Control:
	var order: BuildOrder = state.build_orders[index]
	var detail: VBoxContainer = UiKit.column(0)
	detail.add_child(UiKit.amounts(order.cost))
	var when: Label = UiKit.paragraph(I18n.t("ui.queue.after_pause"), "SoftLabel", 120)
	detail.add_child(when)
	if start_at > 0:
		count_down(start_at, func(left: int) -> void:
			when.text = I18n.t("ui.queue.starts", {"t": I18n.countdown(left)}) if left > 0 else I18n.t("ui.queue.soon"))
	var line: HBoxContainer = _line(state.building(order.building_id), order.level, detail)
	# Các cấp của cùng công trình phải theo thứ tự nên không đổi chỗ cho nhau được.
	if index > 0 and state.build_orders[index - 1].building_id != order.building_id:
		line.add_child(UiKit.glyph_button("up", "ui.queue.raise", Session.send.bind(BuildRules.RAISE, order.building_id, BuildRules.order_payload(index))))
	line.add_child(UiKit.glyph_button("close", "ui.queue.remove", Session.send.bind(BuildRules.UNQUEUE, order.building_id, BuildRules.order_payload(index))))
	return _card(line)


static func _card(line: HBoxContainer) -> Control:
	for part: Node in line.get_children():
		if part is Button:
			(part as Button).size_flags_vertical = Control.SIZE_SHRINK_CENTER
	var card: PanelContainer = UiKit.panel("CardPanel", line)
	card.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	return card


static func _line(building: BuildingState, level: int, detail: Control) -> HBoxContainer:
	var line: HBoxContainer = UiKit.row(12)
	line.add_child(UiKit.image(Art.building(building.type_id), 64))
	line.add_child(UiKit.caption(I18n.t("ui.bld.title", {"name": I18n.name_of(Catalog.p1().building(building.type_id).name), "n": str(level)}), detail))
	# Tên dài xuống dòng thay vì mất số cấp ở cuối.
	var title: Label = line.get_child(1).get_child(0)
	title.text_overrun_behavior = TextServer.OVERRUN_NO_TRIMMING
	title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	title.resized.connect(UiKit.fit_words.bind(title))
	return line

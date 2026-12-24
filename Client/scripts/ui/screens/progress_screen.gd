class_name ProgressScreen
extends GameWindow
## Tiến trình (S54): bên trái là Nhà chính cấp kế còn thiếu gì, bên phải là những gì cấp đó mở ra.

signal building_wanted(id: String)


func _init() -> void:
	super("ui.progress.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var level: int = ProgressRules.next_level(state)
	if level == 0:
		body.add_child(UiKit.empty(UiKit.image(Art.building(IslandState.HQ), 160), I18n.t("ui.progress.max")))
		return
	var columns: HBoxContainer = UiKit.row(16)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", _next(level, state)), 46))
	var gains: VBoxContainer = UiKit.column(10)
	gains.add_child(UiKit.label(I18n.t("ui.progress.unlocks", {"n": str(level)}), "HeadingLabel"))
	var list: VBoxContainer = UiKit.column(10)
	for unlock: ProgressRules.Unlock in ProgressRules.unlocks(level, state):
		list.add_child(_gain(unlock))
	gains.add_child(keep_scroll("unlocks", list))
	columns.add_child(UiKit.share(UiKit.panel("CardPanel", gains), 54))


func _next(level: int, state: IslandState) -> Control:
	var side: VBoxContainer = UiKit.column(12)
	var top: HBoxContainer = UiKit.row(16)
	top.add_child(UiKit.image(Art.building(IslandState.HQ), 110))
	var title: Label = UiKit.paragraph(I18n.t("ui.progress.next", {"n": str(level)}), "HeadingLabel")
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	title.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	top.add_child(title)
	side.add_child(top)
	var facts: VBoxContainer = UiKit.column(10)
	var job: JobState = ProgressRules.job(state)
	if job != null:
		facts.add_child(_running(job, state))
	else:
		var step: Catalog.BuildingLevel = ProgressRules.step(level)
		facts.add_child(_costs(step.cost, state))
		facts.add_child(UiKit.label(I18n.t("ui.bld.time", {"t": I18n.countdown(ResearchRules.build_seconds(step.seconds, state))}), "SoftLabel"))
		for need: ProgressRules.Need in ProgressRules.needs(state):
			facts.add_child(_need(need))
	side.add_child(keep_scroll("needs", facts))
	var hall: String = state.building_of_type(IslandState.HQ).id
	side.add_child(UiKit.button(I18n.t("ui.progress.go_hq"), func() -> void: building_wanted.emit(hall), "PrimaryButton"))
	return side


func _running(job: JobState, state: IslandState) -> Control:
	var pause: WorkPause = state.work_pauses.get(job.target_id)
	if pause != null:
		return UiKit.bar(pause.done(job), I18n.t("ui.crew.paused", {"t": I18n.countdown(pause.left)}))
	var bar: ProgressBar = UiKit.bar(0.0, " ")
	var caption: Label = bar.get_child(0)
	var span: int = maxi(1, job.end_at - job.start_at)
	count_down(job.end_at, func(left: int) -> void:
		bar.value = clampf(1.0 - float(left) / span, 0.0, 1.0)
		caption.text = I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
	return bar


## Giá xuống dòng được, vì cấp cao cần tới bốn loại tài nguyên.
static func _costs(cost: Dictionary[String, int], state: IslandState) -> Control:
	var flow: HFlowContainer = HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 16)
	flow.add_theme_constant_override("v_separation", 8)
	for resource: String in cost:
		var one: Dictionary[String, int] = {resource: cost[resource]}
		flow.add_child(UiKit.amounts(one, state))
	return flow


static func _need(need: ProgressRules.Need) -> Control:
	var line: HBoxContainer = UiKit.row(8)
	line.add_child(Glyph.new("check", Palette.MOSS, 26) if need.met else Glyph.new("close", Palette.HUNGER, 26))
	var text: Label = UiKit.paragraph(need.text, "SoftLabel" if need.met else "NumberLabel")
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(text)
	return line


static func _gain(unlock: ProgressRules.Unlock) -> Control:
	var line: HBoxContainer = UiKit.row(14)
	line.add_child(UiKit.image(Art.hud(unlock.icon) if unlock.target.is_empty() else Art.building(unlock.target), 52))
	var text: Label = UiKit.paragraph(unlock.text, "NumberLabel")
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	text.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(text)
	return line

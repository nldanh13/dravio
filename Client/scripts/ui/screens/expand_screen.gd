class_name ExpandScreen
extends SmallWindow
## Bảng mở rộng đảo (S20 §5.2): đảo rộng thêm bao nhiêu, giá, thời gian; đang mở rộng thì hiện giờ còn lại.

var _tick: Timer = Timer.new()


func _init() -> void:
	super("ui.land.title")
	_tick.timeout.connect(render)
	add_child(_tick)


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var step: Catalog.LandStep = LandRules.next(state)
	if step == null:
		Router.back.call_deferred()
		return
	var now: int = LandRules.grid(state)
	body.add_child(UiKit.label("%d × %d → %d × %d" % [now, now, step.grid, step.grid], "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	body.add_child(UiKit.paragraph(I18n.t("ui.land.gain", {"n": I18n.number(step.grid * step.grid - now * now)}), "SoftLabel"))
	if state.land_ends_at > 0:
		var left: int = maxi(0, state.land_ends_at - Session.server_now())
		body.add_child(UiKit.bar(1.0 - float(left) / step.seconds, I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)})))
		body.add_child(UiKit.paragraph(I18n.t("ui.land.working"), "SoftLabel"))
		if _tick.is_inside_tree():
			_tick.start(1.0)
		else:
			_tick.autostart = true
		return
	_tick.stop()
	var line: HBoxContainer = UiKit.amounts(step.cost, state)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(UiKit.label(I18n.t("ui.bld.time", {"t": I18n.countdown(step.seconds)}), "SoftLabel"))
	body.add_child(line)
	body.add_child(UiKit.paragraph(I18n.t("ui.land.builder"), "SoftLabel"))
	var error: String = LandRules.error(state)
	if not error.is_empty():
		body.add_child(UiKit.paragraph(BuildRules.missing_text(step.cost, state) if error == "INSUFFICIENT" else I18n.error_text(error), "ErrorLabel"))
	if error == "INSUFFICIENT":
		var short: Button = ShortageView.button(step.cost)
		short.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
		body.add_child(short)
		return
	var confirm: Button = UiKit.button(I18n.t("ui.land.expand"), Session.send.bind(LandRules.EXPAND, "", ""), "PrimaryButton")
	confirm.disabled = not error.is_empty()
	confirm.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	body.add_child(confirm)

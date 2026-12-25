class_name CancelBuildScreen
extends SmallWindow
## Hỏi lại trước khi hủy một việc đang xây hoặc nâng: nhận lại một nửa, không lấy lại được giờ đã chờ.


func _init() -> void:
	super("ui.bld.cancel.ask")


func _draw_body(body: VBoxContainer, state: IslandState) -> void:
	var building: BuildingState = state.building(str(args.get("id", "")))
	var job: JobState = state.construction_job(building.id) if building != null else null
	if job == null:
		Router.back.call_deferred()
		return
	var fresh: bool = job.kind == JobState.Kind.BUILD
	body.add_child(UiKit.paragraph(I18n.t("ui.bld.cancel.title_build" if fresh else "ui.bld.cancel.title", {"name": I18n.name_of(Catalog.p1().building(building.type_id).name)}), "NumberLabel"))
	body.add_child(UiKit.paragraph(I18n.t("ui.bld.cancel.body"), "SoftLabel"))
	var back: Dictionary[String, int] = BuildRules.refund(job)
	if not back.is_empty():
		body.add_child(UiKit.amounts(back))
	var held: Dictionary[String, int] = BuildRules.released_orders(job, state)
	if not held.is_empty():
		body.add_child(UiKit.paragraph(I18n.t("ui.queue.held"), "SoftLabel"))
		body.add_child(UiKit.amounts(held))
	var line: HBoxContainer = UiKit.row(20)
	line.alignment = BoxContainer.ALIGNMENT_CENTER
	line.add_child(WriteLock.guard(UiKit.button(I18n.t("ui.bld.cancel.confirm_build" if fresh else "ui.bld.cancel.confirm"), func() -> void:
		if Session.send(BuildRules.CANCEL, "", "job_id=%s&preview_id=local" % job.id):
			Router.back())))
	line.add_child(UiKit.button(I18n.t("ui.btn.keep"), Router.back, "PrimaryButton"))
	body.add_child(line)

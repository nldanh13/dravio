class_name JobSitesScreen
extends GameWindow
## Giao việc cho một con rồng: bên trái là nó, bên phải mọi chỗ nó giúp được và phần được thêm (S32 §1).
## Ngược với [HelperScreen], nơi chọn rồng cho một công trình. Tham số: `id` rồng.

var _picked: String = ""


func _init() -> void:
	super("ui.work.sites")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var dragon: DragonState = state.dragon(str(args.get("id", "")))
	if dragon == null or dragon.task != null:
		Router.back.call_deferred() # vừa nhận việc, hoặc không còn trên đảo
		return
	var sites: Array[WorkRules.Site] = WorkRules.sites(dragon, state, Session.server_now())
	if sites.is_empty():
		body.add_child(UiKit.empty(Glyph.new("clock", Palette.PLANK, 110), I18n.t("ui.work.empty")))
		return
	var chosen: WorkRules.Site = null
	for site: WorkRules.Site in sites:
		if site.block.is_empty() and (site.key() == _picked or chosen == null and site.helper.is_empty()):
			chosen = site
	_picked = chosen.key() if chosen != null else ""
	var line: HBoxContainer = UiKit.row(20)
	line.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(line)
	line.add_child(UiKit.share(_worker(dragon, chosen), 36))
	var list: VBoxContainer = UiKit.column(10)
	for site: WorkRules.Site in sites:
		list.add_child(_card(site, dragon, state))
	line.add_child(UiKit.share(keep_scroll("sites", list), 64))


func _worker(dragon: DragonState, chosen: WorkRules.Site) -> Control:
	var side: VBoxContainer = UiKit.column(10)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	var face: Control = UiKit.dragon(dragon, 120)
	face.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	side.add_child(face)
	side.add_child(UiKit.centred(dragon.display_name(I18n.locale), "HeadingLabel"))
	side.add_child(UiKit.stat_bar("energy", dragon.energy / 100.0, "%d%%" % dragon.energy))
	for gene: String in ["build", "production"]:
		var skill: HBoxContainer = UiKit.row(8)
		var caption: Label = UiKit.label(GeneRules.name_of(gene), "SoftLabel")
		caption.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		skill.add_child(UiKit.trimmed(caption))
		if GeneRules.is_guess(dragon, gene, Session.state):
			skill.add_child(UiKit.label("~", "NumberLabel"))
		skill.add_child(HelperScreen.stars(GeneRules.work_stars(dragon, gene), 24))
		side.add_child(skill)
	var block: String = WorkRules.block(dragon)
	if not block.is_empty():
		side.add_child(UiKit.centred(I18n.t(block, {"n": str(WorkRules.MIN_ENERGY)}), "ErrorLabel"))
	var ok: Button = UiKit.button(I18n.t("ui.work.start" if chosen == null or chosen.helper.is_empty() else "ui.work.swap"), _assign.bind(dragon.id, chosen), "PrimaryButton")
	ok.disabled = chosen == null
	side.add_child(ok)
	return side


func _card(site: WorkRules.Site, dragon: DragonState, state: IslandState) -> Control:
	var content: HBoxContainer = UiKit.row(14)
	content.add_child(UiKit.image(Art.building(site.building.type_id), 84))
	var info: VBoxContainer = UiKit.column(4)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	var title: String = I18n.t("ui.bld.title", {"name": I18n.name_of(Catalog.p1().building(site.building.type_id).name), "n": str(site.building.level)})
	info.add_child(UiKit.trimmed(UiKit.label(title, "HeadingLabel")))
	var gain: Label = UiKit.trimmed(UiKit.label("", "NumberLabel"))
	info.add_child(gain)
	if site.job != null:
		count_down(site.job.end_at, func(left: int) -> void:
			var now: int = Session.server_now()
			gain.text = I18n.t("ui.work.sooner", {"a": I18n.countdown(left), "b": I18n.countdown(WorkRules.end_with(site.job, dragon, now, state) - now)}) if site.block.is_empty() and site.helper.is_empty() else \
				I18n.t("ui.godot.time_left", {"t": I18n.countdown(left)}))
	else:
		var post: WorkPost = state.work_posts.get(site.building.id)
		gain.text = I18n.t("ui.spec.unit.hour", {"a": I18n.number(WorkRules.rate(site.building, post.bonus if post != null else 0, state)), "b": I18n.number(WorkRules.rate(site.building, WorkRules.bonus(dragon, state), state))})
	var note: String = ""
	if not site.block.is_empty():
		note = I18n.t(site.block, {"n": str(WorkRules.MIN_ENERGY)})
	elif not site.helper.is_empty():
		note = HelperScreen.helper_text((state.work_posts if site.job == null else state.work_projects)[site.building.id], state)
	if not note.is_empty():
		info.add_child(UiKit.paragraph(note, "SoftLabel", 160))
	content.add_child(info)
	var extra: int = WorkRules.bonus(dragon, state) if site.job == null else WorkRules.build_bonus(dragon, state, site.job.kind == JobState.Kind.BUILD)
	content.add_child(UiKit.label(WorkRules.percent_text(extra), "HeadingLabel", HORIZONTAL_ALIGNMENT_RIGHT))
	var cell: Button = UiKit.cell(content, _pick.bind(site.key()), site.key() == _picked)
	cell.disabled = not site.block.is_empty()
	cell.accessibility_name = title
	return cell


func _pick(key: String) -> void:
	_picked = key
	render()


func _assign(dragon_id: String, site: WorkRules.Site) -> void:
	if site.job != null:
		Session.send(WorkRules.HELP, site.building.id, "dragon=" + dragon_id)
	else:
		Session.send(WorkRules.ASSIGN, dragon_id, WorkRules.payload(site.building.id))

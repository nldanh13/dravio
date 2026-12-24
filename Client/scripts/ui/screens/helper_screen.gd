class_name HelperScreen
extends GameWindow
## Chọn một con rồng giúp công trình sản xuất: bên trái công trình và sản lượng, bên phải đàn rồng (S32 §2.2, D11.19–23).
## Tham số: `id` công trình.

var _picked: String = ""


func _init() -> void:
	super("ui.work.title")


func _building() -> BuildingState:
	return Session.state.building(str(args.get("id", "")))


func _title_text() -> String:
	var building: BuildingState = _building()
	return super() if building == null else "%s · %s" % [super(), I18n.name_of(Catalog.p1().building(building.type_id).name)]


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var building: BuildingState = _building()
	if building == null or not WorkRules.is_open(building, state):
		body.add_child(UiKit.empty(Glyph.new("clock", Palette.PLANK, 110), I18n.t("error.FEATURE_LOCKED")))
		return
	var post: WorkPost = state.work_posts.get(building.id)
	var dragons: Array[DragonState] = WorkRules.candidates(building.id, state)
	var picked: DragonState = state.dragon(_picked)
	if picked == null or not WorkRules.block(picked).is_empty():
		# Chỗ đang trống thì gợi ý sẵn con giúp được nhiều nhất.
		picked = dragons[0] if post == null and not dragons.is_empty() and WorkRules.block(dragons[0]).is_empty() else null
	_picked = picked.id if picked != null else ""
	var line: HBoxContainer = UiKit.row(20)
	line.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(line)
	line.add_child(UiKit.share(_place(building, post, picked, state), 40))
	if dragons.is_empty():
		line.add_child(UiKit.share(UiKit.empty(UiKit.image(Art.hud("dragons"), 130), I18n.t("ui.work.nobody")), 60))
		return
	var list: VBoxContainer = UiKit.column(10)
	for dragon: DragonState in dragons:
		list.add_child(_card(dragon))
	line.add_child(UiKit.share(keep_scroll("helpers", list), 60))


func _place(building: BuildingState, post: WorkPost, picked: DragonState, state: IslandState) -> Control:
	var side: VBoxContainer = UiKit.column(10)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	var art: TextureRect = UiKit.image(Art.building(building.type_id), 120)
	art.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	side.add_child(art)
	var now: int = post.bonus if post != null else 0
	var text: String = I18n.t("ui.bld.rate_value", {"n": I18n.number(WorkRules.rate(building, now, state))})
	if picked != null:
		text = I18n.t("ui.spec.unit.hour", {"a": I18n.number(WorkRules.rate(building, now, state)), "b": I18n.number(WorkRules.rate(building, WorkRules.bonus(picked), state))})
	side.add_child(UiKit.centred(text, "NumberLabel"))
	if post != null:
		side.add_child(UiKit.centred(helper_text(post, state), "SoftLabel"))
	side.add_child(UiKit.centred(I18n.t("ui.work.rule"), "SoftLabel"))
	var actions: HBoxContainer = UiKit.row()
	if post != null:
		actions.add_child(UiKit.flexible(UiKit.button(I18n.t("ui.work.recall"), Session.send.bind(WorkRules.REST, "", WorkRules.payload(building.id)))))
	if post == null or picked != null:
		var ok: Button = UiKit.button(I18n.t("ui.work.start" if post == null else "ui.work.swap"), _assign.bind(building.id), "PrimaryButton")
		ok.disabled = picked == null
		actions.add_child(UiKit.flexible(ok))
	side.add_child(actions)
	return side


## "Lá Non đang giúp +30%", đang nghỉ vì kho đầy, hoặc đang đợi con nào đó khỏe lại.
static func helper_text(post: WorkPost, state: IslandState) -> String:
	var dragon: DragonState = state.dragon(post.dragon_id)
	if dragon == null:
		return I18n.t("ui.work.vacant", {"n": str(60)})
	var facts: Dictionary[String, String] = {"name": dragon.display_name(I18n.locale), "p": WorkRules.percent_text(post.bonus)}
	return I18n.t("ui.work.full" if WorkRules.is_waiting(dragon.task) else "ui.work.helping", facts)


func _card(dragon: DragonState) -> Control:
	var block: String = WorkRules.block(dragon)
	var content: HBoxContainer = UiKit.row(14)
	content.add_child(UiKit.portrait(dragon.species_id, dragon.rarity, 84))
	var info: VBoxContainer = UiKit.column(6)
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.add_child(UiKit.trimmed(UiKit.label(dragon.display_name(I18n.locale), "HeadingLabel")))
	info.add_child(UiKit.stat_bar("energy", dragon.energy / 100.0, "%d%%" % dragon.energy) if block.is_empty() else UiKit.paragraph(I18n.t(block, {"n": str(WorkRules.MIN_ENERGY)}), "SoftLabel", 160) as Control)
	content.add_child(info)
	var gain: VBoxContainer = UiKit.column(4)
	gain.alignment = BoxContainer.ALIGNMENT_CENTER
	gain.add_child(UiKit.label(WorkRules.percent_text(WorkRules.bonus(dragon)), "HeadingLabel", HORIZONTAL_ALIGNMENT_RIGHT))
	gain.add_child(stars(Catalog.p1().species(dragon.species_id).work, 24))
	content.add_child(gain)
	var cell: Button = UiKit.cell(content, _pick.bind(dragon.id), dragon.id == _picked)
	cell.disabled = not block.is_empty()
	cell.accessibility_name = dragon.display_name(I18n.locale)
	return cell


static func stars(count: int, side: float) -> HBoxContainer:
	var line: HBoxContainer = UiKit.row(2)
	line.alignment = BoxContainer.ALIGNMENT_END
	for i: int in count:
		line.add_child(Glyph.new("star", Palette.HUNGER, side))
	return line


func _pick(id: String) -> void:
	_picked = id
	render()


func _assign(building_id: String) -> void:
	var picked: String = _picked
	_picked = ""
	Session.send(WorkRules.ASSIGN, picked, WorkRules.payload(building_id))

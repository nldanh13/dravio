class_name LeaderScreen
extends GameWindow
## Hồ sơ thủ lĩnh (S26): cấp, bốn con số về đảo, mã người chơi và tiến độ thành tựu.

const TABS: Array[String] = ["profile", "achievements"]
const ICONS: Dictionary[String, String] = {
	"owned_species_discovered": "codex", "breed_eggs": "dragons", "build_steps": "build", "pve_first_wins": "pve",
}

var _tab: String = "profile"


func _init() -> void:
	super("ui.leader.title")


func _render(state: IslandState) -> void:
	UiKit.clear(body)
	var captions: PackedStringArray = [I18n.t("ui.leader.tab.profile"), I18n.t("ui.bag.src.achievement")]
	var head: HBoxContainer = UiKit.tabs(TABS, captions, _tab, _select, 200)
	body.add_child(head)
	if _tab == "achievements":
		var note: Label = UiKit.paragraph(I18n.t("ui.godot.ach.note"), "SoftLabel", 200)
		note.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		head.add_child(note)
	if _tab == "profile":
		_profile(state)
	else:
		_achievements(state)


func _select(tab: String) -> void:
	_tab = tab
	render()


func _profile(state: IslandState) -> void:
	var account: AccountState = state.account
	var columns: HBoxContainer = UiKit.row(20)
	columns.size_flags_vertical = Control.SIZE_EXPAND_FILL
	body.add_child(columns)
	var side: VBoxContainer = UiKit.column(6)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	columns.add_child(UiKit.share(side, 36))
	var portrait: TextureRect = UiKit.image(Art.texture("portrait.leader." + ("m" if account.leader_model == "m" else "f")), 300)
	portrait.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	side.add_child(portrait)
	side.add_child(UiKit.trimmed(UiKit.label(account.leader_name, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER)))

	var main: VBoxContainer = UiKit.column(14)
	var level: VBoxContainer = UiKit.column(8)
	level.add_child(UiKit.label(I18n.t("ui.hud.level", {"n": str(account.leader_level)}), "HeadingLabel"))
	var xp: String = "XP %s / %s" % [I18n.number(account.leader_exp), I18n.number(account.leader_next_xp)] if account.leader_next_xp > 0 else I18n.t("ui.leader.max")
	level.add_child(UiKit.stat_bar("xp", account.leader_xp_ratio(), xp))
	level.add_child(UiKit.paragraph(I18n.t("ui.leader.note"), "SoftLabel", 200))
	main.add_child(UiKit.panel("CardPanel", level))
	var facts: VBoxContainer = UiKit.column(8)
	facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.dragons"), I18n.number(state.owned_count())))
	var friend: DragonState = state.dragon(RosterRules.representative(state))
	if friend != null:
		facts.add_child(UiKit.fact(I18n.t("ui.represent.chip"), friend.display_name(I18n.locale)))
	facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.hq"), I18n.t("ui.hud.level", {"n": str(account.hq_level)})))
	facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.codex"), "%d/%d" % [CodexRules.opened_count(state), Catalog.p1().species_list.size()]))
	if account.created_at > 0:
		var days: int = maxi(0, Session.server_now() - account.created_at) / 86400 + 1
		facts.add_child(UiKit.fact(I18n.t("ui.leader.stat.days"), I18n.t("ui.leader.days", {"n": I18n.number(days)})))
	main.add_child(UiKit.panel("CardPanel", facts))
	var id_line: HBoxContainer = UiKit.row()
	var id_text: Label = UiKit.trimmed(UiKit.label(I18n.t("ui.leader.uid", {"id": short_uid(account.uid)}), "SoftLabel"))
	id_text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	id_line.add_child(id_text)
	var copy: Button = UiKit.button(I18n.t("ui.leader.copy"), func() -> void: DisplayServer.clipboard_set(account.uid))
	copy.pressed.connect(func() -> void: Hint.above(copy, I18n.t("ui.leader.copied")))
	id_line.add_child(copy)
	main.add_child(id_line)
	columns.add_child(UiKit.share(keep_scroll("profile", main), 64))


static func short_uid(uid: String) -> String:
	return uid if uid.length() <= 13 else uid.left(8) + "…" + uid.right(4)


func _achievements(state: IslandState) -> void:
	var list: VBoxContainer = UiKit.column()
	for series: Catalog.Achievement in Catalog.p1().achievements:
		list.add_child(_series(series, state))
	body.add_child(keep_scroll("achievements", list))


func _series(series: Catalog.Achievement, state: IslandState) -> Control:
	var steps: int = series.steps.size()
	var reached: int = AchievementRules.reached(series, state)
	var goal: int = series.steps[mini(reached, steps - 1)]
	var have: int = mini(AchievementRules.progress(series.event, state), goal)
	var content: HBoxContainer = UiKit.row(18)
	content.add_child(UiKit.image(Art.hud(ICONS[series.event]), 64))
	var info: VBoxContainer = UiKit.column(4)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.godot.ach." + series.event), "HeadingLabel")))
	info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.godot.ach.goal." + series.event, {"n": I18n.number(goal)}), "SoftLabel")))
	content.add_child(info)
	var side: VBoxContainer = UiKit.column(4)
	side.alignment = BoxContainer.ALIGNMENT_CENTER
	side.custom_minimum_size.x = 260
	side.add_child(UiKit.label(I18n.t("ui.godot.ach.step", {"a": str(reached), "b": str(steps)}), "NumberLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var text: String = I18n.t("ui.leader.ready") if reached == steps else "%s / %s" % [I18n.number(have), I18n.number(goal)]
	side.add_child(UiKit.bar(float(have) / goal, text))
	content.add_child(side)
	return UiKit.panel("CardPanel", content)

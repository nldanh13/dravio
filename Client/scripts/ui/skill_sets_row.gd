class_name SkillSetsRow
extends RefCounted
## Hàng hai bộ kỹ năng dưới các ô trang bị: chạm một lần để dùng bộ, nút cuối để lưu các ô đang dùng.

const ICONS: Dictionary[String, String] = {"combat": "pve", "work": "build"}


static func draw(main: VBoxContainer, window: GameWindow, dragon: DragonState, state: IslandState) -> void:
	if not SkillSetRules.is_open(state):
		return
	var busy: bool = SkillRules.busy(dragon, Session.server_now(), false)
	var line: HBoxContainer = UiKit.row(8)
	for name: String in SkillSetRules.NAMES:
		var used: bool = SkillSetRules.in_use(dragon, name, state)
		var empty: bool = SkillSetRules.saved(dragon, name, state).is_empty()
		var title: String = I18n.t("ui.skills.ctx." + name)
		var note: String = I18n.t("ui.skill_set.empty" if empty else "ui.skill_set.used" if used else "ui.skill_set.use")
		var content: HBoxContainer = UiKit.row(10)
		if not Settings.is_large_text():
			content.add_child(UiKit.image(Art.hud(ICONS[name]), 40))
		content.add_child(UiKit.caption(title, UiKit.trimmed(UiKit.label(note, "SoftLabel"))))
		var ask: Callable = window.open_dialog.bind(_draw_save.bind(window, dragon.id))
		var node: Button = UiKit.cell(content, ask if used else Session.send.bind(SkillSetRules.APPLY, dragon.id, SkillSetRules.apply_payload(name)), used, 8)
		node.accessibility_name = "%s, %s" % [title, note]
		node.disabled = empty or busy
		node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		line.add_child(node)
	line.add_child(UiKit.button(I18n.t("ui.skill_set.save"), window.open_dialog.bind(_draw_save.bind(window, dragon.id))))
	main.add_child(line)


## Chọn bộ để ghi các ô đang dùng vào, thấy luôn bộ cũ sẽ bị thay.
static func _draw_save(column: VBoxContainer, window: GameWindow, dragon_id: String) -> void:
	var state: IslandState = Session.state
	var dragon: DragonState = state.dragon(dragon_id)
	if dragon == null:
		window.close_dialog()
		return
	var now: String = SkillSetRules.names(SkillSetRules.current(dragon))
	column.add_child(UiKit.label(I18n.t("ui.skill_set.save_title"), "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	column.add_child(UiKit.paragraph(now if not now.is_empty() else I18n.t("ui.skill_set.no_skill"), "NumberLabel", 600))
	for name: String in SkillSetRules.NAMES:
		var old: PackedStringArray = SkillSetRules.saved(dragon, name, state)
		var about: VBoxContainer = UiKit.column(0)
		about.add_child(UiKit.label(I18n.t("ui.skill_set.save_to", {"name": I18n.t("ui.skills.ctx." + name)}), "NumberLabel"))
		about.add_child(UiKit.paragraph(I18n.t("ui.skill_set.empty") if old.is_empty() else I18n.t("ui.skill_set.old", {"list": SkillSetRules.names(old)}), "SoftLabel", 560))
		var choice: Button = WriteLock.guard(UiKit.cell(about, _save.bind(window, dragon_id, name)))
		choice.accessibility_name = I18n.t("ui.skill_set.save_to", {"name": I18n.t("ui.skills.ctx." + name)})
		choice.disabled = now.is_empty() or SkillSetRules.in_use(dragon, name, state)
		column.add_child(choice)
	column.add_child(UiKit.paragraph(I18n.t("ui.skill_set.note"), "SoftLabel", 600))
	column.add_child(UiKit.button(I18n.t("ui.btn.cancel"), window.close_dialog))


static func _save(window: GameWindow, dragon_id: String, name: String) -> void:
	if Session.send(SkillSetRules.SAVE, dragon_id, SkillSetRules.save_payload(Session.state.dragon(dragon_id), name)):
		window.close_dialog()

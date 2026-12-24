class_name PlayerCard
## Thẻ công khai của một người chơi (S84 §3, D01-Detail §9). Chỉ có tên, ảnh, mỹ phẩm, cấp, danh hiệu, thời đại và Nhà chính;
## không bao giờ thêm tài nguyên, rồng, cây nghiên cứu hay mã người chơi vào đây.


static func draw(state: IslandState) -> HBoxContainer:
	var account: AccountState = state.account
	var line: HBoxContainer = UiKit.row(20)
	line.add_child(LeaderScreen._leader(state, 180))
	var info: VBoxContainer = UiKit.column(6)
	info.alignment = BoxContainer.ALIGNMENT_CENTER
	info.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info.add_child(UiKit.trimmed(UiKit.label(account.leader_name, "TitleLabel")))
	info.add_child(UiKit.trimmed(UiKit.label(level_title(state), "NumberLabel")))
	if state.research.enabled:
		info.add_child(UiKit.trimmed(UiKit.label(I18n.t("ui.research.era.%d" % ResearchRules.era(state)))))
	info.add_child(UiKit.fact(I18n.t("ui.leader.stat.hq"), I18n.t("ui.hud.level", {"n": str(account.hq_level)})))
	line.add_child(info)
	return line


## Không đeo danh hiệu thì chỉ ghi cấp.
static func level_title(state: IslandState) -> String:
	var level: String = I18n.t("ui.hud.level", {"n": str(state.account.leader_level)})
	var title: String = AchievementRules.title_of(state.account.equipped_title) if state.achievements_enabled else ""
	return level if title.is_empty() else "%s · %s" % [level, title]

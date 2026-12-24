class_name ScrollRules
extends RefCounted
## Cuộn kỹ năng (D10-Detail §2): quà một lần của màn đã thắng, một cuộn tự chọn mỗi tuần,
## và phần kỹ năng thám hiểm góp cho đoàn. Máy chủ kiểm lại khi nhận.

const GIFT: String = "scroll.claim"
const CHOOSE: String = "scroll.choose"
const FILTERS: Array[String] = ["all", "fight", "work", "explore"]

enum Status { GIFT, OPEN, LOCKED }


static func _weekly() -> Dictionary:
	return Catalog.p1().scrolls["weekly"]


static func is_open(state: IslandState) -> bool:
	return state.scrolls_enabled and state.account.tutorial_done


## Màn mà thắng lần đầu thì cuộn này được mở.
static func stage_of(skill: Catalog.Skill) -> int:
	for source: Catalog.ItemSource in Catalog.p1().item(skill.scroll).sources:
		if source.stage > 0:
			return source.stage
	return 0


static func gift_id(skill: Catalog.Skill) -> String:
	return str((Catalog.p1().scrolls["gifts"] as Dictionary).get(skill.scroll, ""))


static func status(skill: Catalog.Skill, state: IslandState) -> Status:
	if not state.pve.first_wins.has("PVE_%03d" % stage_of(skill)):
		return Status.LOCKED
	var gift: String = gift_id(skill)
	return Status.OPEN if gift.is_empty() or state.quests.claimed.has(gift) else Status.GIFT


static func weekly_wins() -> int:
	return int(_weekly()["wins"])


static func wins(state: IslandState) -> int:
	return mini(weekly_wins(), state.quests.weekly.get(str(_weekly()["event"]), 0))


static func is_chosen(state: IslandState) -> bool:
	return state.quests.claimed.has("%s@%d" % [_weekly()["id"], state.quests.week_id])


static func can_choose(state: IslandState) -> bool:
	return is_open(state) and not is_chosen(state) and wins(state) >= weekly_wins()


static func filter_of(skill: Catalog.Skill) -> String:
	var group: String = SkillRules.group(skill)
	return group if FILTERS.has(group) else "fight"


## Quà đang chờ đứng đầu, rồi cuộn đã mở, rồi cuộn còn khóa theo thứ tự màn.
static func ordered(filter: String, state: IslandState) -> Array[Catalog.Skill]:
	var out: Array[Catalog.Skill] = []
	for skill: Catalog.Skill in Catalog.p1().skills:
		if filter == "all" or filter_of(skill) == filter:
			out.append(skill)
	out.sort_custom(func(a: Catalog.Skill, b: Catalog.Skill) -> bool:
		var first: Status = status(a, state)
		var second: Status = status(b, state)
		if first != second:
			return first < second
		return stage_of(a) < stage_of(b) if stage_of(a) != stage_of(b) else a.id < b.id)
	return out


## Số cuộn nhận được ngay: quà của màn đã thắng, cộng một nếu tuần này còn quyền chọn.
static func waiting_count(state: IslandState) -> int:
	if not is_open(state):
		return 0
	var count: int = 1 if can_choose(state) else 0
	for skill: Catalog.Skill in Catalog.p1().skills:
		if status(skill, state) == Status.GIFT:
			count += 1
	return count


## Mỗi dòng một kỹ năng đang giúp chuyến này. Bay về nhanh chỉ tính con giỏi nhất.
static func team_lines(team: PackedStringArray, resource: String, state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	var guide: String = ""
	var best: float = 0.0
	for id: String in team:
		var dragon: DragonState = state.dragon(id)
		if dragon == null:
			continue
		for known: DragonState.Skill in dragon.skills:
			var skill: Catalog.Skill = Catalog.p1().skill(known.id)
			if known.slot == 0 or skill == null or SkillRules.group(skill) != "explore":
				continue
			var line: String = I18n.t("ui.scroll.team", {
				"dragon": dragon.display_name(I18n.locale), "skill": I18n.name_of(skill.name), "fx": DragonSkillsTab.effect_text(skill, known.level),
			})
			if skill.effect == "travel_speed_pct":
				if skill.values[known.level - 1] > best:
					best = skill.values[known.level - 1]
					guide = line
			elif not resource.is_empty() and (skill.only.is_empty() or skill.only == resource):
				out.append(line)
	if not guide.is_empty():
		out.append(guide)
	return out

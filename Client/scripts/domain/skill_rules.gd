class_name SkillRules
extends RefCounted
## Học, nâng và xếp ô kỹ năng. Luôn thành công khi đủ điều kiện; máy chủ kiểm lại.

const LEARN: String = "UI_skills_learn"
const EQUIP: String = "UI_skills_equip"
const UPGRADE: String = "UI_skills_upgrade"
const BOOK: String = "ITM_001"
## Sách cần để lên cấp 2, 3, 4, 5 (CURRENT §3, Skill / D10).
const BOOKS: Array[int] = [1, 2, 3, 5]
## Hiệu ứng máy chủ chưa áp dụng; phải nói rõ trước khi người chơi tốn cuộn hoặc sách.
const NOT_APPLIED: Array[String] = ["build_bonus_pct", "production_bonus_pct", "slow_duration", "accuracy_pct"]


static func learned_max() -> int:
	return int(_rules()["learned_max"])


static func slots_at(level: int) -> int:
	var out: int = 0
	for row: Array in _rules()["slot_unlocks"]:
		if level >= int(row[0]):
			out = int(row[1])
	return out


static func slot_max() -> int:
	var rows: Array = _rules()["slot_unlocks"]
	return int(rows[-1][1])


static func unlock_level(slot: int) -> int:
	for row: Array in _rules()["slot_unlocks"]:
		if int(row[1]) >= slot:
			return int(row[0])
	return 0


static func max_level() -> int:
	return BOOKS.size() + 1


static func books_for(target_level: int) -> int:
	return BOOKS[target_level - 2]


static func find(dragon: DragonState, skill_id: String) -> DragonState.Skill:
	for skill: DragonState.Skill in dragon.skills:
		if skill.id == skill_id:
			return skill
	return null


static func in_slot(dragon: DragonState, slot: int) -> DragonState.Skill:
	for skill: DragonState.Skill in dragon.skills:
		if skill.slot == slot:
			return skill
	return null


## Học cần rồng rảnh hẳn; đổi ô và nâng chỉ bị chặn khi rồng đang đi trận hoặc đi xa.
static func busy(dragon: DragonState, now: int, learning: bool) -> bool:
	if dragon.evolving:
		return true
	if dragon.task == null or (dragon.task.end_at > 0 and dragon.task.end_at <= now):
		return false
	return learning or dragon.task.kind in ["battle", "battle_reserved", "expedition", "core", "away_mission"]


## Danh sách ô mới khi đặt kỹ năng vào [param slot] (từ 1), hoặc tháo ra khi [param slot] là 0.
## Đặt vào ô đang có kỹ năng khác thì hai bên đổi chỗ; kỹ năng bị thay vẫn được giữ.
static func slots_after(dragon: DragonState, skill_id: String, slot: int) -> PackedStringArray:
	var out: PackedStringArray = []
	out.resize(slots_at(dragon.level))
	for skill: DragonState.Skill in dragon.skills:
		if skill.slot >= 1 and skill.slot <= out.size():
			out[skill.slot - 1] = skill.id
	var from: int = out.find(skill_id)
	if slot == 0:
		if from >= 0:
			out[from] = ""
		return out
	if from >= 0:
		out[from] = out[slot - 1]
	out[slot - 1] = skill_id
	return out


static func equip_payload(dragon: DragonState, slots: PackedStringArray) -> String:
	return "dragon_id=%s&skill_ids=%s" % [dragon.id, ",".join(slots)]


static func learn_payload(dragon: DragonState, skill: Catalog.Skill) -> String:
	return "dragon_id=%s&skill_id=%s&scroll_id=%s" % [dragon.id, skill.id, skill.scroll]


static func upgrade_payload(dragon: DragonState, skill: DragonState.Skill) -> String:
	return "dragon_id=%s&skill_id=%s&target_level=%d" % [dragon.id, skill.id, skill.level + 1]


## Cuộn đang có trong túi, theo thứ tự mã.
static func scrolls(state: IslandState) -> Array[Catalog.Skill]:
	var out: Array[Catalog.Skill] = []
	for item: Catalog.Item in Catalog.p1().items:
		var skill: Catalog.Skill = Catalog.p1().skill_of_scroll(item.id)
		if skill != null and state.item_count(item.id) > 0:
			out.append(skill)
	return out


static func _rules() -> Dictionary:
	return Catalog.p1().rules["skills"]

class_name SkillRules
extends RefCounted
## Học, nâng và xếp ô kỹ năng. Luôn thành công khi đủ điều kiện; máy chủ kiểm lại.

const LEARN: String = "UI_skills_learn"
const TEACH: String = "UI_skills_teach"
const EQUIP: String = "UI_skills_equip"
const UPGRADE: String = "UI_skills_upgrade"
const BOOK: String = "ITM_001"
## Sách cần để lên cấp 2, 3, 4, 5 (CURRENT §3, Skill / D10).
const BOOKS: Array[int] = [1, 2, 3, 5]
## Thợ khéo chỉ giúp nâng cấp, không giúp xây mới.
const UPGRADES_ONLY: String = "SKL_047"
## Nhóm kỹ năng để chọn hình cuộn; hiệu ứng không có ở đây là phòng thủ.
const GROUPS: Dictionary[String, String] = {
	"attack": "attack", "attack_pct": "attack", "attack_speed_pct": "attack", "atk_buff_pct": "attack", "accuracy_pct": "attack", "reflect_damage_pct": "attack",
	"heal_max_hp_pct": "heal", "hp_pct": "heal", "slow_duration": "slow", "production_bonus_pct": "work", "build_bonus_pct": "work",
	"cargo_bonus_pct": "explore", "gather_speed_pct": "explore", "travel_speed_pct": "explore",
}
## Hiệu ứng máy chủ chưa áp dụng; phải nói rõ trước khi người chơi tốn cuộn hoặc sách.
const NOT_APPLIED: Array[String] = ["slow_duration", "accuracy_pct"]


static func group(def: Catalog.Skill) -> String:
	return GROUPS.get(def.effect, "guard")


## Kỹ năng lao động có tác dụng khi rồng làm việc hoặc đi xa, không phải trong trận.
static func is_work(def: Catalog.Skill) -> bool:
	return group(def) in ["work", "explore"]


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


## Rồng cùng họ biết kỹ năng này từ cấp 3, con đang rảnh đứng trước (D10-Detail §2).
static func teachers(dragon: DragonState, skill_id: String, state: IslandState, now: int) -> Array[DragonState]:
	var family: String = Catalog.p1().species(dragon.species_id).family
	var free: Array[DragonState] = []
	var working: Array[DragonState] = []
	for other: DragonState in state.dragons:
		var skill: DragonState.Skill = find(other, skill_id)
		if other.id == dragon.id or skill == null or skill.level < int(_teaching()["level"]) or Catalog.p1().species(other.species_id).family != family:
			continue
		if busy(other, now, true):
			working.append(other)
		else:
			free.append(other)
	free.append_array(working)
	return free


## Kỹ năng chưa biết mà học được ngay: có cuộn trong túi, hoặc có rồng cùng họ dạy.
static func lessons(dragon: DragonState, state: IslandState, now: int) -> Array[Catalog.Skill]:
	var out: Array[Catalog.Skill] = []
	for skill: Catalog.Skill in Catalog.p1().skills:
		if find(dragon, skill.id) == null and (state.item_count(skill.scroll) > 0 or not teachers(dragon, skill.id, state, now).is_empty()):
			out.append(skill)
	return out


static func teach_price(state: IslandState) -> int:
	var eras: Array = _teaching()["eras"]
	return int(float(_teaching()["gold"]) * float(eras[ResearchRules.era(state) - 1]))


static func teach_payload(dragon: DragonState, skill: Catalog.Skill, teacher: DragonState) -> String:
	return "dragon_id=%s&skill_id=%s&teacher_id=%s" % [dragon.id, skill.id, teacher.id]


## Phần kỹ năng lao động đang trang bị thêm vào, tính bằng phần trăm của một phần trăm.
static func work_bonus(dragon: DragonState, effect: String, fresh: bool = false, resource: String = "") -> int:
	var total: int = 0
	for skill: DragonState.Skill in dragon.skills:
		if skill.slot == 0 or (fresh and skill.id == UPGRADES_ONLY):
			continue
		var def: Catalog.Skill = Catalog.p1().skill(skill.id)
		if def != null and def.effect == effect and (def.only.is_empty() or def.only == resource):
			total += roundi(def.values[skill.level - 1] * 100)
	return total


static func _teaching() -> Dictionary:
	return _rules()["teaching"]


static func _rules() -> Dictionary:
	return Catalog.p1().rules["skills"]

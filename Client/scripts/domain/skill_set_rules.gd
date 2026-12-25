class_name SkillSetRules
extends RefCounted
## Hai bộ kỹ năng lưu sẵn của mỗi rồng (S34, D10.29). Chỉ các ô đang dùng có tác dụng; máy chủ kiểm lại.

const SAVE: String = "skill.template_save"
const APPLY: String = "skill.template_apply"
const NAMES: Array[String] = ["combat", "work"]


static func is_open(state: IslandState) -> bool:
	return state.skill_sets_enabled and state.account.tutorial_done


## Bộ đã lưu, rỗng khi chưa lưu.
static func saved(dragon: DragonState, name: String, state: IslandState) -> PackedStringArray:
	return state.skill_sets.get("%s/%s" % [name, dragon.id], PackedStringArray())


## Các ô đang dùng, đủ số ô đã mở.
static func current(dragon: DragonState) -> PackedStringArray:
	var out: PackedStringArray = []
	out.resize(SkillRules.slots_at(dragon.level))
	for skill: DragonState.Skill in dragon.skills:
		if skill.slot >= 1 and skill.slot <= out.size():
			out[skill.slot - 1] = skill.id
	return out


## Các ô đang dùng giống hệt bộ này; ô mở thêm sau khi lưu thì phải còn trống.
static func in_use(dragon: DragonState, name: String, state: IslandState) -> bool:
	var ids: PackedStringArray = saved(dragon, name, state)
	if ids.is_empty():
		return false
	ids.resize(SkillRules.slots_at(dragon.level))
	return ids == current(dragon)


static func save_payload(dragon: DragonState, name: String) -> String:
	return "template=%s&skill_ids=%s" % [name, ",".join(current(dragon))]


static func apply_payload(name: String) -> String:
	return "template=" + name


## Tên các kỹ năng trong bộ, theo thứ tự ô.
static func names(ids: PackedStringArray) -> String:
	var out: PackedStringArray = []
	for id: String in ids:
		if not id.is_empty():
			out.append(I18n.name_of(Catalog.p1().skill(id).name))
	return " · ".join(out)

class_name MasteryRules
extends RefCounted
## Thành thạo nguyên tố (D09-Detail §4) và hiệp đồng của đội cùng nguyên tố (§7). Cả hai chỉ cộng vào phần sát thương
## nguyên tố của đòn đánh. Máy chủ tính; ở đây chỉ đọc lại để người chơi hiểu.


class Synergy extends RefCounted:
	var element: String
	var count: int
	var percent: int


static func is_open(state: IslandState) -> bool:
	return state.mastery_enabled


static func experience(dragon: DragonState, state: IslandState) -> int:
	return state.mastery.get(dragon.id, 0)


static func cap(dragon: DragonState) -> int:
	var rules: Dictionary = Catalog.p1().mastery
	return mini(int(rules["max"]), int(rules["base"]) + (0 if dragon.form.is_empty() else 1))


static func level_at(points: int) -> int:
	var level: int = 0
	for needed: float in Catalog.p1().mastery["exp"]:
		if points < needed:
			break
		level += 1
	return level


static func level(dragon: DragonState, state: IslandState) -> int:
	return mini(cap(dragon), level_at(experience(dragon, state)))


## Phần trăm cộng vào phần sát thương nguyên tố ở một bậc.
static func bonus(at: int) -> int:
	return int(Catalog.p1().mastery["bonus"][at])


## Kinh nghiệm cần có để lên bậc [param at], tính từ 0.
static func needed(at: int) -> int:
	return int(Catalog.p1().mastery["exp"][at - 1])


## Mỗi trận thắng hoặc thua cho bao nhiêu.
static func gain(win: bool) -> int:
	return int(Catalog.p1().mastery["win" if win else "loss"])


## Các nhóm cùng nguyên tố chủ đạo trong đội, mỗi nhóm được cộng riêng.
static func synergies(team: Array[DragonState]) -> Array[Synergy]:
	var out: Array[Synergy] = []
	for dragon: DragonState in team:
		var group: Synergy = null
		for known: Synergy in out:
			if known.element == dragon.element:
				group = known
		if group == null:
			group = Synergy.new()
			group.element = dragon.element
			out.append(group)
		group.count += 1
		group.percent = int(Catalog.p1().mastery["synergy"][group.count])
	return out.filter(func(group: Synergy) -> bool: return group.percent > 0)

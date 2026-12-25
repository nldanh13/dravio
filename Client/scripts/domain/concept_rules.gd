class_name ConceptRules
extends RefCounted
## Bảy khái niệm về rồng, giải thích đúng lúc người chơi gặp (DRAGON_DISCLOSURE_V1 §2). Chỉ để đọc, không mở khóa gì.

const ALL: Array[String] = ["level", "age", "element", "skill", "rarity", "potential", "evolution"]


## Khái niệm hợp với màn [param place], cái nên nói trước đứng đầu. [param dragon] là rồng đang xem, null nếu không có.
static func around(place: String, tab: String, dragon: DragonState, state: IslandState) -> Array[String]:
	if not state.account.tutorial_done:
		return []
	match place:
		"pve_prep":
			return ["element"]
		"breed":
			return ["potential"]
		"dragons":
			return ["rarity"] if state.dragons.size() + state.preserved.size() > 1 else []
		"dragon":
			if dragon == null or state.dragon(dragon.id) == null:
				return []
			match tab:
				"skills":
					return ["skill"]
				"genes":
					return ["potential"]
				"evo":
					return ["evolution"]
				"overview":
					var out: Array[String] = ["level"]
					if dragon.age != DragonState.Age.ADULT:
						out.append("age")
					return out
	return []

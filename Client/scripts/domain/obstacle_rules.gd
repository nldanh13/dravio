class_name ObstacleRules
extends RefCounted
## Dọn chướng ngại (D03-Detail §2): tốn vàng và chút thời gian, không cần thợ, dọn nhiều cái cùng lúc được.

const CLEAR: String = "island.clear_obstacle"


static func gold(def: Catalog.ObstacleKind, state: IslandState) -> int:
	return int(def.gold * def.era_factors[ResearchRules.era(state) - 1])


## Phần nhận được: đã chốt lúc bắt đầu dọn, trước đó tính theo thời đại hiện tại.
static func reward(obstacle: ObstacleState, state: IslandState) -> int:
	var def: Catalog.ObstacleKind = Catalog.p1().obstacle(obstacle.type_id)
	return obstacle.reward if obstacle.clear_at > 0 else int(def.amount * def.era_factors[ResearchRules.era(state) - 1])


static func name_of(type_id: String) -> String:
	return I18n.t("ui.obs.name." + type_id)


static func footprint(obstacle: ObstacleState) -> Rect2i:
	return Rect2i(obstacle.cell, Vector2i.ONE * Catalog.p1().obstacle(obstacle.type_id).size)


static func covers(state: IslandState, area: Rect2i) -> bool:
	for obstacle: ObstacleState in state.wild.values():
		if area.intersects(footprint(obstacle)):
			return true
	return false


## Tài nguyên từ những thứ vừa dọn xong giữa hai bản đảo.
static func collected(before: IslandState, after: IslandState) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for id: String in before.wild:
		var gone: ObstacleState = before.wild[id]
		if gone.clear_at > 0 and not after.wild.has(id):
			var resource: String = Catalog.p1().obstacle(gone.type_id).resource
			out[resource] = out.get(resource, 0) + gone.reward
	return out

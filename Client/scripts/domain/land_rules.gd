class_name LandRules
extends RefCounted
## Mở rộng đảo (D03-Detail §1) để hiển thị trước. Máy chủ quyết định cuối cùng.

const EXPAND: String = "island.expand"


## Lần mở rộng kế tiếp, null khi đảo đã rộng nhất.
static func next(state: IslandState) -> Catalog.LandStep:
	var steps: Array[Catalog.LandStep] = Catalog.p1().land_steps
	return steps[state.land_step + 1] if state.land_step + 1 < steps.size() else null


static func grid(state: IslandState) -> int:
	return Catalog.p1().land_steps[state.land_step].grid


static func area(state: IslandState) -> Rect2i:
	return square(grid(state))


static func square(size: int) -> Rect2i:
	var low: int = (Catalog.ISLAND_SIZE - size) / 2
	return Rect2i(low, low, size, size)


## Biển báo ở bãi biển hiện khi đủ cấp Nhà chính, và trong lúc đang mở rộng.
static func has_sign(state: IslandState) -> bool:
	return state.account.tutorial_done and next(state) != null and state.account.hq_level >= next(state).hq


## Khóa lỗi `error.*`, rỗng nếu mở rộng được.
static func error(state: IslandState) -> String:
	if state.land_ends_at > 0:
		return "BUSY"
	if state.account.hq_level < next(state).hq:
		return "HQ_LOCKED"
	if state.free_builders() < 1:
		return "NO_BUILDER"
	for resource: String in next(state).cost:
		if state.balance(resource) < next(state).cost[resource]:
			return "INSUFFICIENT"
	return ""

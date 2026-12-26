class_name JourneyRules
extends RefCounted
## Hành trình đầu tiên (S04 §5): mười mục tiêu sau phần hướng dẫn, mỗi lần một mục tiêu.
## Máy chủ ghi cờ hoàn thành và cộng thưởng, kể cả khi làm trước; ở đây chỉ đọc cờ.

const ROAD: String = "island.place_road"
const TREE: String = "island.clear_obstacle"
const PRICE: int = 50
const STARTER_PATH: String = "road_and_obstacle"
const SECOND_EGG: String = "second_egg_started"
const BUILDINGS: Dictionary[String, String] = {
	"farm_second_collect": "BLD_004", "woodshop_built": "BLD_005", "stone_mine_built": "BLD_006", "warehouse_built": "BLD_008",
	"hq2": IslandState.HQ, "hq3": IslandState.HQ, "hq4": IslandState.HQ,
}
const _PAVED: String = "TUT_018.road5"
const _CLEARING: String = "TUT_018.tree_due"
const _CLEARED: String = "fallen_tree_cleared"
const _TILE: String = "road:"
const _TREE_CELL: String = "OBS_002:"


## Mục tiêu hiện tại, null khi chưa xong hướng dẫn hoặc đã đi hết.
static func current(state: IslandState) -> Catalog.JourneyStep:
	if not state.account.tutorial_done:
		return null
	for step: Catalog.JourneyStep in Catalog.p1().journey:
		if not state.account.tutorial_flags.has(step.event):
			return step
	return null


## Các bước vừa xong giữa hai bản đảo.
static func finished(before: IslandState, after: IslandState) -> Array[Catalog.JourneyStep]:
	var out: Array[Catalog.JourneyStep] = []
	if before.account.tutorial_done:
		for step: Catalog.JourneyStep in Catalog.p1().journey:
			if after.account.tutorial_flags.has(step.event) and not before.account.tutorial_flags.has(step.event):
				out.append(step)
	return out


static func goal(step: Catalog.JourneyStep) -> String:
	return I18n.t("ui.journey.goal." + step.id)


static func title(step: Catalog.JourneyStep) -> String:
	return I18n.t("ui.journey.step", {"n": str(step.number), "total": str(Catalog.p1().journey.size()), "goal": goal(step)})


## Lệnh của bước lát đường và dọn cây; rỗng ở bước khác hoặc khi cây đang được dọn.
static func starter_action(step: Catalog.JourneyStep, state: IslandState) -> String:
	if step.event != STARTER_PATH or clearing_until(state) > 0:
		return ""
	return TREE if state.account.tutorial_flags.has(_PAVED) else ROAD


## Lúc dọn xong cây đổ, 0 nếu không dọn.
static func clearing_until(state: IslandState) -> int:
	return state.quests.lifetime.get(_CLEARING, 0)


## Dòng phụ dưới tên bước: giá và việc phải làm của bước hai.
static func detail(step: Catalog.JourneyStep, state: IslandState) -> String:
	if step.event != STARTER_PATH:
		return ""
	match starter_action(step, state):
		ROAD: return I18n.t("ui.journey.road")
		TREE: return I18n.t("ui.journey.tree")
	return I18n.t("ui.journey.clearing")


static func road_cells(state: IslandState) -> Array[Vector2i]:
	return _cells(state, _TILE)


## Ô có cây đổ chưa dọn, (-1, -1) nếu không có.
static func tree_cell(state: IslandState) -> Vector2i:
	if state.account.tutorial_flags.has(_CLEARED):
		return Vector2i(-1, -1)
	var cells: Array[Vector2i] = _cells(state, _TREE_CELL)
	return cells[0] if not cells.is_empty() else Vector2i(-1, -1)


static func _cells(state: IslandState, prefix: String) -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	for flag: String in state.account.tutorial_flags:
		if flag.begins_with(prefix):
			var parts: PackedStringArray = flag.split(":")
			out.append(Vector2i(parts[1].to_int(), parts[2].to_int()))
	return out

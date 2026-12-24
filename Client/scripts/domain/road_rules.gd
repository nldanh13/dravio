class_name RoadRules
extends RefCounted
## Lát và gỡ đường (D03-Detail §3): trả vàng cho ô mới, ô đã gỡ lát lại miễn phí, đổi vật liệu cũ tốn nửa giá.

const LAY: String = "island.place_road"
const LIFT: String = "island.remove_road"
const MAX_CELLS: int = 64


class Quote extends RefCounted:
	## Ô mới, tính cả ô lấy lại từ kho.
	var added: int = 0
	var from_store: int = 0
	var renewed: int = 0
	var gold: int = 0


static func is_open(state: IslandState) -> bool:
	return state.account.tutorial_done and state.account.tutorial_flags.has(JourneyRules.STARTER_PATH)


## Thời đại của vật liệu ở mỗi ô, gồm cả năm ô của Hành trình đầu tiên.
static func tiles(state: IslandState) -> Dictionary[Vector2i, int]:
	var out: Dictionary[Vector2i, int] = state.roads.duplicate()
	for cell: Vector2i in JourneyRules.road_cells(state):
		out[cell] = 1
	return out


static func can_lay(cell: Vector2i, state: IslandState) -> bool:
	var laid: Dictionary[Vector2i, int] = tiles(state)
	if laid.has(cell):
		return laid[cell] < ResearchRules.era(state)
	return BuildRules.is_free(Rect2i(cell, Vector2i.ONE), state)


static func quote(cells: Array[Vector2i], state: IslandState) -> Quote:
	var laid: Dictionary[Vector2i, int] = tiles(state)
	var out: Quote = Quote.new()
	for cell: Vector2i in cells:
		if laid.has(cell):
			out.renewed += 1
		else:
			out.added += 1
	out.from_store = mini(out.added, state.roads_kept)
	out.gold = ((out.added - out.from_store) * 2 + out.renewed) * Catalog.p1().road_prices[ResearchRules.era(state) - 1] / 2
	return out


static func payload(cells: Array[Vector2i]) -> String:
	return ";".join(cells.map(func(cell: Vector2i) -> String: return "%d,%d" % [cell.x, cell.y]))


static func name_of(era: int) -> String:
	return I18n.t("ui.road.name.%d" % era)


## Các ô từ sau [param from] tới [param to], mỗi bước sang một ô kề cạnh.
static func line(from: Vector2i, to: Vector2i) -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	var at: Vector2i = from
	var way: Vector2i = (to - from).abs()
	var step: Vector2i = (to - from).sign()
	var gone: Vector2i = Vector2i.ZERO
	while at != to:
		if (gone.x * 2 + 1) * way.y < (gone.y * 2 + 1) * way.x:
			at.x += step.x
			gone.x += 1
		else:
			at.y += step.y
			gone.y += 1
		out.append(at)
	return out

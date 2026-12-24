class_name DecorRules
extends RefCounted
## Trang trí (D03.27–29): chỉ để ngắm. Trả vàng một lần cho mỗi món, món đã cất đặt lại miễn phí.

const PLACE: String = "decor.place"
const MOVE: String = "decor.move"
const STORE: String = "decor.store"
## Năm bộ, theo thứ tự món trong GameData.
const SETS: Array[String] = ["grove", "river", "mountain", "wind", "mist"]
const PER_SET: int = 6


## Máy chủ đang bán, hoặc người chơi đã có món từ trước.
static func is_open(state: IslandState) -> bool:
	return RoadRules.is_open(state) and (state.decor_enabled or not state.decor.is_empty() or not state.decor_kept.is_empty())


static func error(kind: Catalog.DecorKind, state: IslandState) -> String:
	if state.decor_kept.has(kind.id):
		return ""
	if not state.decor_enabled:
		return "FEATURE_LOCKED"
	if state.account.hq_level < kind.hq:
		return "HQ_LOCKED"
	return "INSUFFICIENT" if state.balance("gold") < kind.gold else ""


static func area(item: Decoration) -> Rect2i:
	return Rect2i(item.cell, Vector2i.ONE * Catalog.p1().decoration(item.type_id).size)


static func covers(state: IslandState, wanted: Rect2i, moving: String = "") -> bool:
	for item: Decoration in state.decor.values():
		if item.id != moving and wanted.intersects(area(item)):
			return true
	return false


## Mã của món đứng ở ô này, rỗng nếu không có.
static func at(state: IslandState, cell: Vector2i) -> String:
	for item: Decoration in state.decor.values():
		if area(item).has_point(cell):
			return item.id
	return ""


## Tên loại không kèm tên bộ.
static func kind_name(type_id: String) -> String:
	return I18n.t("ui.decor.kind.%d" % ((type_id.trim_prefix("DEC_").to_int() - 1) % PER_SET + 1))


static func name_of(type_id: String) -> String:
	return I18n.t("ui.decor.name." + type_id)

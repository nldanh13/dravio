class_name FeedRules
extends RefCounted
## Điều kiện cho ăn và cài đặt tự ăn (D06-Detail §2.4). Máy chủ quyết toán.

const SETTINGS: String = "dragon.autofeed_settings"
const MIN_BELOW: int = 10
const MAX_BELOW: int = 50
const MIN_TO: int = 50
const MAX_TO: int = 100
const STEP: int = 5


## Cùng điều kiện với DragonPresenter.Reserved. Rồng đang sản xuất vẫn được ăn.
static func reserved(dragon: DragonState) -> bool:
	return dragon.task != null and dragon.task.kind in ["expedition", "core"]


## Cho ăn riêng cần đủ thức ăn cho cả phần còn thiếu (H04, dpanel.feed).
static func manual_block(state: IslandState, dragon: DragonState) -> String:
	if reserved(dragon):
		return "ui.reason.busy"
	if dragon.satiety >= 100:
		return "ui.reason.full"
	return "ui.reason.no_food" if state.balance("food") < dragon.feed_cost() else ""


## Giữ báo giá lúc vẽ nút, kể cả khi gửi lại sau khi rồng đã lớn (DragonPresenter.GrowthFeedQuote).
static func manual_action(dragon: DragonState) -> Callable:
	var age: String = ["Baby", "Juvenile", "Adult"][dragon.age]
	var quote: String = "age=%s&food=%d" % [age, dragon.feed_cost()]
	return Session.send.bind("UI_dragon_profile_feed", dragon.id, quote)


## Bồi dưỡng: 1 thức ăn là 1 EXP, kể cả khi đã no, dừng ở trần cấp (D05-Detail §3.3).
static func nourish_block(dragon: DragonState) -> String:
	if reserved(dragon) or dragon.evolving:
		return "ui.reason.busy"
	return "ui.dprof.level_max" if dragon.next_xp <= 0 else ""


## Thức ăn cần để lên thêm [param levels] cấp, tính cả EXP đang có.
static func nourish_cost(dragon: DragonState, levels: int) -> int:
	var food: int = dragon.next_xp - dragon.xp
	for level: int in range(dragon.level + 1, dragon.level + levels):
		food += floori(100 * pow(level, 1.35)) # cùng đường EXP với DemoBattleXp.Plan
	return food


## Lên 1 cấp, và lên 5 cấp hoặc tới trần nếu gần hơn.
static func nourish_steps(dragon: DragonState) -> Array[int]:
	var most: int = mini(5, EvolutionRules.level_cap(dragon) - dragon.level)
	return [1, most] if most > 1 else [1]


static func nourish(dragon: DragonState, food: int) -> Callable:
	return Session.send.bind("UI_dragon_profile_feed", dragon.id, "nourish=%d" % food)


static func payload(enabled: bool, below: int, to: int) -> String:
	return "enabled=%d&below=%d&to=%d" % [int(enabled), below, to]


## Mức ăn tới luôn cao hơn mức bắt đầu ít nhất một nấc.
static func least_to(below: int) -> int:
	return maxi(MIN_TO, below + STEP)


## Thức ăn mà đàn rồng không bao giờ tự đụng tới: một phần của ngưỡng bảo vệ.
static func reserve(state: IslandState) -> int:
	var rules: Dictionary = Catalog.p1().rules["auto_feed"]
	var kept: int = int(rules["protection_base"])
	var by_level: Array = rules["protection_by_level"]
	for building: BuildingState in state.buildings:
		if building.type_id == str(rules["protection_building"]) and building.level > 0:
			kept += int(by_level[building.level - 1])
	return kept * int(rules["reserve_percent"]) / 100

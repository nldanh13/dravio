class_name FeedRules
extends RefCounted
## Đàn rồng tự ăn khi đói (D06-Detail §2.4). Máy chủ cho ăn; ở đây chỉ hiện và gửi cài đặt.

const SETTINGS: String = "dragon.autofeed_settings"
const MIN_BELOW: int = 10
const MAX_BELOW: int = 50
const MIN_TO: int = 50
const MAX_TO: int = 100
const STEP: int = 5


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

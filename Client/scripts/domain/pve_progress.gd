class_name PveProgress
extends RefCounted

const REPEAT_CAP_PER_DAY: int = 3
const TEAM_MAX: int = 5

var first_wins: Dictionary[String, bool] = {}
var repeat_used: int = 0
var repeat_day: int = 0
var last_stage: String = ""
var last_lineup: PackedStringArray = []
var tactics: String = "nearest"
var history: Array[BattleRecord] = []
## Máy chủ bỏ lịch sử khỏi gói cập nhật thường; client giữ bản đang có.
var history_omitted: bool = false


## Lượt thưởng lặp làm mới lúc 0 giờ UTC.
static func renews_in(now: int) -> int:
	return 86400 - posmod(now, 86400)


func repeat_left(now: int) -> int:
	return maxi(0, REPEAT_CAP_PER_DAY - repeat_used) if now / 86400 == repeat_day else REPEAT_CAP_PER_DAY

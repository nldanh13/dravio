class_name BuildingState
extends RefCounted
## Một công trình trên lưới đảo. (x, y) là ô góc dưới trái.

var id: String = ""
var type_id: String = ""
var level: int = 0
var step: int = 0
var x: int = 0
var y: int = 0
var rotation: int = 0
var rate_per_hour_milli: int = 0
var buffer_cap: int = 0
var last_settled_at: int = 0
var carry_milli: int = 0


func is_producer() -> bool:
	return rate_per_hour_milli > 0 and buffer_cap > 0


## Đệm hiện tại (H02 §4.1): min(cap, floor((carry + rate × Δt / 3600) / 1000)). Chỉ để hiển thị, máy chủ chốt số thật.
func buffer_at(now: int) -> int:
	if not is_producer():
		return 0
	return mini(buffer_cap, _accrued_milli(now) / 1000)


## Thời điểm đệm có đủ [param amount], hoặc -1 nếu không bao giờ đạt.
func reaches_at(amount: int, now: int) -> int:
	if not is_producer() or amount > buffer_cap:
		return -1
	# Tính từ lần chốt để phần lẻ của giây đang chạy không bị làm tròn hai lần.
	var missing: int = amount * 1000 - carry_milli
	if missing <= 0:
		return now
	var seconds: int = (missing * 3600 + rate_per_hour_milli - 1) / rate_per_hour_milli
	return maxi(now, last_settled_at + seconds)


func _accrued_milli(now: int) -> int:
	return carry_milli + rate_per_hour_milli * maxi(0, now - last_settled_at) / 3600

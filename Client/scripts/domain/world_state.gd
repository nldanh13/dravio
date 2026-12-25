class_name WorldState
extends RefCounted
## Tiến độ quần đảo do máy chủ gửi: nơi đã tới, mỏ còn lại và các đoàn.

const MISSION_LIMIT: int = 7

## Một chuyến đi, hoặc lời báo trước của chuyến chưa gửi. Đường và bốn mốc giờ do máy chủ chốt.
class Flight extends RefCounted:
	var id: String = ""
	var poi_id: String = ""
	## Có khi đi khai thác.
	var resource: String = ""
	## Có khi đi đánh tập.
	var stage_id: String = ""
	var dragon_ids: PackedStringArray = []
	var path: PackedStringArray = []
	var start_at: int = 0
	var arrive_at: int = 0
	var return_at: int = 0
	var home_at: int = 0
	var energy_cost: int = 0
	var rate_tenths: int = 0
	var cargo: int = 0
	var arrived: bool = false
	var loaded: bool = false
	## Chỉ có ở chuyến vừa về, khi máy chủ gửi kèm lịch sử trận.
	var battle: BattleState = null
	var won: bool = false
	## Quà đã nhận ở chuyến này, ngoài hàng chở về: lần đầu tới nơi hoặc lần đầu thắng một cấp di tích.
	var gift_id: String = ""
	var gift: int = 0

	func phase(now: int) -> String:
		if now >= home_at:
			return "completed"
		if now >= return_at:
			return "returning"
		return "outbound" if now < arrive_at else "working"

	func gathered(now: int) -> int:
		return cargo if now >= return_at else mini(cargo, maxi(0, now - arrive_at) * rate_tenths / 36000)

	## Phần đường đã đi tính từ bến, 0 đến 1. Đoàn bị gọi về giữa đường quay đầu tại chỗ.
	func progress(now: int) -> float:
		var elapsed: int = now - start_at if now < return_at else home_at - now
		return clampf(float(elapsed) / maxi(1, arrive_at - start_at), 0.0, 1.0)

var enabled: bool = false
var discovered: Dictionary[String, bool] = {}
## Ải của các cấp di tích đã thắng và nhận thưởng.
var cleared: Dictionary[String, bool] = {}
## Mỏ đã khai thác còn lại bao nhiêu; mỏ chưa đụng tới không có ở đây.
var remaining: Dictionary[String, int] = {}
var respawn_at: Dictionary[String, int] = {}
var preview: Flight = null
var last_return: Flight = null
var missions: Array[Flight] = []


func mission(id: String) -> Flight:
	for flight: Flight in missions:
		if flight.id == id:
			return flight
	return null


func stock(poi: WorldCatalog.Poi, now: int) -> int:
	var amount: int = poi.stock
	if remaining.has(poi.id) and refill_at(poi.id, now) >= 0:
		amount = remaining[poi.id]
	for flight: Flight in missions:
		if flight.poi_id == poi.id and not flight.loaded:
			amount -= flight.gathered(now)
	return maxi(0, amount)


## Giờ mỏ đầy lại; 0 nếu mỏ chưa cạn, -1 nếu giờ đó đã qua.
func refill_at(poi_id: String, now: int) -> int:
	if not respawn_at.has(poi_id):
		return 0
	return respawn_at[poi_id] if respawn_at[poi_id] > now else -1

class_name BuildOrder
extends RefCounted
## Một cấp nâng đang chờ thợ. Tài nguyên đã giữ từ lúc xếp hàng.

var building_id: String = ""
## Cấp đạt được khi xong.
var level: int = 0
var cost: Dictionary[String, int] = {}

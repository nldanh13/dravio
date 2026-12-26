class_name ResearchState
extends RefCounted
## Tiến độ nghiên cứu do máy chủ gửi.

class Slot extends RefCounted:
	## Rỗng nếu không có cấp nào đang chạy.
	var tech_id: String = ""
	var level: int = 0
	var start_at: int = 0
	var end_at: int = 0
	## Nút đặt trước, rỗng nếu không có.
	var queued_id: String = ""
	var queued_level: int = 0

	func is_idle() -> bool:
		return tech_id.is_empty() and queued_id.is_empty()

## Máy chủ có mở Học viện cho đảo này không.
var enabled: bool = false
var levels: Dictionary[String, int] = {}
## Máy chủ chỉ gửi các ô đã từng dùng; đọc qua [method ResearchRules.slots].
var used_slots: Array[Slot] = []


func level_of(id: String) -> int:
	return levels.get(id, 0)

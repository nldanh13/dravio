class_name BuildingSpec
extends RefCounted
## Chuyên môn đang chạy của một công trình, và chuyên môn sắp thay nếu đang đổi.

var id: String = ""
## Rỗng khi không đổi gì.
var next_id: String = ""
var start_at: int = 0
var end_at: int = 0
var cost: Dictionary[String, int] = {}

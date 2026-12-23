class_name QuestProgress
extends RefCounted
## Bộ đếm nhiệm vụ do máy chủ ghi. Kỳ ngày theo UTC, kỳ tuần bắt đầu thứ Hai UTC.

var lifetime: Dictionary[String, int] = {}
var daily: Dictionary[String, int] = {}
var weekly: Dictionary[String, int] = {}
## Khóa quyền lợi → thời điểm nhận.
var claimed: Dictionary[String, int] = {}
var day_id: int = 0
var week_id: int = 0

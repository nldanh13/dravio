class_name CoreState
extends RefCounted
## Lõi Đảo và đợt bão đang diễn ra, do máy chủ gửi. Các mốc giờ bằng 0 nghĩa là không có.

var enabled: bool = false
var tended: int = 0
var defended: int = 0
var sheltered: int = 0
var missed: int = 0
var tend_ends_at: int = 0
var storm_at: int = 0
var ends_at: int = 0
var next_at: int = 0
## Rỗng khi thủ lĩnh tự chăm lõi.
var tender_id: String = ""
var stage_id: String = ""
var last_id: String = ""
## won, lost, sheltered, missed; rỗng nếu chưa có đợt nào.
var last_result: String = ""
var last_battle: BattleState = null

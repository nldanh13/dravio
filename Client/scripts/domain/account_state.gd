class_name AccountState
extends RefCounted
## Tài khoản và thủ lĩnh. Mốc thời gian là giây unix; -1 nghĩa là không có.

var uid: String = ""
var created_at: int = 0
var region: String = "vn"
var leader_name: String = ""
## Mẫu thủ lĩnh: "m" hoặc "f".
var leader_model: String = ""
var leader_level: int = 1
var leader_exp: int = 0
var leader_next_xp: int = -1
var hq_level: int = 1
var builders_owned: int = 0
var tutorial_done: bool = false
var tutorial_flags: Dictionary[String, bool] = {}
var titles_owned: Dictionary[String, bool] = {}
var equipped_title: String = ""
var representative_dragon_id: String = ""
var linked_provider: String = ""
var linked_email: String = ""


func leader_xp_ratio() -> float:
	if leader_next_xp <= 0:
		return 1.0
	return clampf(float(leader_exp) / float(leader_next_xp), 0.0, 1.0)

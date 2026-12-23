class_name CommandReceipt
extends RefCounted
## Biên nhận của một lệnh. Số dư mới luôn đọc từ ảnh chụp đi kèm; các trường ở đây chỉ để phản hồi hình và tiếng.

var request_id: String = ""
var accepted: bool = false
var error_code: String = ""
var settled_at: int = 0
var pending: bool = false
var retry_after_ms: int = 0
var battle_id: String = ""
var balance_delta: Dictionary[String, int] = {}
var satiety_after: Dictionary[String, int] = {}
var buildings_collected: int = 0
var started_job: JobState = null
var new_building: BuildingState = null
var quest_claim_key: String = ""
var quest_rewards: Array[Reward] = []
var item_delta: Dictionary[String, int] = {}
var leader_xp: int = 0
var new_eggs: Array[EggState] = []
var new_dragon: DragonState = null
var battle: BattleState = null
var tutorial_event: String = ""
var tutorial_completed: bool = false
var level_up_dragon: String = ""
var level_up_to: int = 0

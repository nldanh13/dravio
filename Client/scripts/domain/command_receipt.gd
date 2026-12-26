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
## Rồng vừa nở vào thẳng Khu bảo tồn vì đàn trên đảo đã đầy.
var hatch_preserved: bool = false
var codex_first: bool = false
var roster_dragon: String = ""
## `active` hoặc `preserved`.
var roster_destination: String = ""
var skill_learned: String = ""
var skill_upgraded: String = ""
var skill_level: int = 0
var mail_claimed: PackedStringArray = []
var mail_skipped: int = 0
var gear_enhanced: String = ""
var gear_enhance_ok: bool = false
var gear_level: int = 0
var craft_recipe: String = ""
var craft_qty: int = 0
var battle: BattleState = null
## Mã rồng → EXP vừa nhận.
var dragon_xp: Dictionary[String, int] = {}
var tutorial_event: String = ""
var tutorial_completed: bool = false
var level_up_dragon: String = ""
var level_up_to: int = 0
## Chỉ có khi đánh thử đội hình.
var trial_runs: int = 0
var trial_wins: int = 0

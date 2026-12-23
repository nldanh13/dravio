class_name EggState
extends RefCounted

var id: String = ""
## Rỗng khi trứng lai chưa rõ loài; máy chủ giữ kín tới lúc nhận.
var species_id: String = ""
var rarity: String = "Common"
var source: String = ""
var received_at: int = 0
var parent_ids: PackedStringArray = []
var hatch_seconds: int = 0

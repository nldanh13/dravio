class_name MailState
extends RefCounted

var id: String = ""
var kind: String = ""
var title: Text2 = Text2.new()
var body: Text2 = Text2.new()
var created_at: int = 0
var expires_at: int = -1
var read_at: int = -1
var claimed_at: int = -1
var waiting_reason: String = ""
var needs_choice: bool = false
var rewards: Array[Reward] = []


func claimable(now: int) -> bool:
	return not rewards.is_empty() and claimed_at < 0 and waiting_reason.is_empty() and (expires_at < 0 or now < expires_at)

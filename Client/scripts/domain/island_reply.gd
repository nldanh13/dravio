class_name IslandReply
extends RefCounted
## Một gói trả lời đã giải mã. [member error] khác rỗng thì các trường còn lại không có giá trị.

var error: String = ""
var now: int = 0
var saved_at: int = 0
var last_visit_at: int = 0
var sequence: int = 0
var finished_while_away: int = 0
var grown_while_away: int = 0
var state: IslandState = null
var receipt: CommandReceipt = null


static func failed(code: String) -> IslandReply:
	var reply: IslandReply = IslandReply.new()
	reply.error = code
	return reply

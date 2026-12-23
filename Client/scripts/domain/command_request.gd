class_name CommandRequest
extends RefCounted
## Một lệnh gửi tới IslandServer. Đối tượng rỗng (không id) là lượt đọc.

var sequence: int = 0
var id: String = ""
var uid: String = ""
var endpoint: String = ""
var target: String = ""
var payload: String = ""


func is_read() -> bool:
	return id.is_empty()


func to_dictionary() -> Dictionary[String, String]:
	return {
		"sequence": str(sequence), "id": id, "uid": uid,
		"endpoint": endpoint, "target": target, "payload": payload,
	}


static func from_dictionary(source: Dictionary) -> CommandRequest:
	var request: CommandRequest = CommandRequest.new()
	request.sequence = str(source.get("sequence", "0")).to_int()
	request.id = str(source.get("id", ""))
	request.uid = str(source.get("uid", ""))
	request.endpoint = str(source.get("endpoint", ""))
	request.target = str(source.get("target", ""))
	request.payload = str(source.get("payload", ""))
	return request if request.sequence > 0 and not request.id.is_empty() and not request.endpoint.is_empty() else null

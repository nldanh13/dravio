class_name IslandSocket
extends Node
## Kênh Colyseus 0.17 hoặc 0.18 tới Backend/Realtime: xin chỗ qua HTTP, rồi JOIN_ROOM và ROOM_DATA_BYTES qua WebSocket.
## Mỗi lúc chỉ một lệnh. Lỗi nào cũng đóng kênh; không bao giờ tự xin chỗ thứ hai cho cùng một lượt.

signal replied(reply: IslandReply)
signal pushed(reply: IslandReply)
signal closed
## Đã xong thêm một bước mở kênh: có chỗ, rồi vào được phòng.
signal advanced(phase: Phase)

const ROOM: String = "island_p1"
const JOIN: int = 10
const DATA: int = 17
const REQUEST: int = 1
const REPLY: int = 2
const PUSH: int = 3
const REQUEST_LIMIT: int = 24 * 1024
const INBOUND_BUFFER: int = 4 * 1024 * 1024
const EXCHANGE_SECONDS: float = 15.0
## Khi còn địa chỉ dự phòng, mỗi địa chỉ chỉ được chờ chừng này.
const ATTEMPT_SECONDS: float = 5.0
const IDLE_SECONDS: float = 35.0

enum Phase { CLOSED, SEATING, CONNECTING, GREETING, OPEN }

var _config: ServerConfig
var _phase: Phase = Phase.CLOSED
var _http: HTTPRequest
var _socket: WebSocketPeer
var _waiting: CommandRequest
var _deadline_ms: int = 0
var _idle_ms: int = 0
var _attempt: int = 0
var _preferred: int = 0


func _init(config: ServerConfig) -> void:
	_config = config


func _ready() -> void:
	_http = HTTPRequest.new()
	_http.max_redirects = 0
	_http.body_size_limit = 8192
	_http.request_completed.connect(_on_seat)
	add_child(_http)
	set_process(false)


func is_open() -> bool:
	return _phase == Phase.OPEN


func is_busy() -> bool:
	return _waiting != null


## Lượt đọc được phép mở kênh. Lệnh ghi chỉ đi trên kênh đã mở và đã đồng bộ.
func exchange(request: CommandRequest) -> void:
	assert(_waiting == null, "Request still in flight")
	_waiting = request
	_deadline_ms = Time.get_ticks_msec() + int(EXCHANGE_SECONDS * 1000.0)
	set_process(true)
	if _phase == Phase.OPEN:
		_send(request)
	elif _phase == Phase.CLOSED and request.is_read():
		_attempt = 0
		_request_seat()
	else:
		_fail("DISCONNECTED")


func close() -> void:
	var was_open: bool = _phase != Phase.CLOSED
	_phase = Phase.CLOSED
	_waiting = null
	if _http != null:
		_http.cancel_request()
	if _socket != null:
		_socket.close()
		_socket = null
	set_process(false)
	if was_open:
		closed.emit()


func _origin() -> String:
	return _config.origins[(_preferred + _attempt) % _config.origins.size()]


func _request_seat() -> void:
	_phase = Phase.SEATING
	var last: bool = _attempt == _config.origins.size() - 1
	_http.timeout = EXCHANGE_SECONDS if last else ATTEMPT_SECONDS
	var body: String = JSON.stringify({"token": _config.token, "p1_alpha": 1})
	var error: Error = _http.request(_origin() + "/matchmake/create/" + ROOM,
		PackedStringArray(["Content-Type: application/json"]), HTTPClient.METHOD_POST, body)
	if error != OK:
		_next_origin()


func _next_origin() -> void:
	_attempt += 1
	if _attempt < _config.origins.size():
		_request_seat()
	else:
		_fail("DISCONNECTED")


func _on_seat(result: int, status: int, _headers: PackedStringArray, body: PackedByteArray) -> void:
	if _phase != Phase.SEATING:
		return
	if result != HTTPRequest.RESULT_SUCCESS:
		# Máy chủ chưa trả lời gì thì mới được thử địa chỉ khác.
		_next_origin()
		return
	var json: JSON = JSON.new()
	var parsed: bool = json.parse(body.get_string_from_utf8()) == OK and json.data is Dictionary
	var fields: Dictionary = json.data if parsed else {}
	if status != 200:
		_fail(admission_error(status, int(str(fields.get("code", 0)).to_float()), str(fields.get("error", ""))))
		return
	var room_id: String = str(fields.get("roomId", ""))
	var process_id: String = str(fields.get("processId", ""))
	var session_id: String = str(fields.get("sessionId", ""))
	if str(fields.get("name", "")) != ROOM or not (_valid_id(room_id) and _valid_id(process_id) and _valid_id(session_id)):
		_fail("DISCONNECTED")
		return
	# Luôn dùng chính origin đã cấu hình, không theo địa chỉ nào trong phản hồi.
	_socket = WebSocketPeer.new()
	_socket.inbound_buffer_size = INBOUND_BUFFER
	_socket.max_queued_packets = 256
	var address: String = "%s/%s/%s?sessionId=%s" % [_origin().replace("http", "ws"), process_id, room_id, session_id]
	_phase = Phase.CONNECTING
	advanced.emit(_phase)
	if _socket.connect_to_url(address) != OK:
		_fail("DISCONNECTED")


static func admission_error(status: int, code: int, error: String) -> String:
	if status == 426 or (code == 426 and error == "CLIENT_UPDATE_REQUIRED"):
		return "CLIENT_UPDATE_REQUIRED"
	if code == 409 and error == "Island in use":
		return "SESSION_IN_USE"
	if code == 525 and error == "onAuth failed":
		return "AUTH_REQUIRED"
	if status == 429 or status == 503 or code == 429 or code == 503:
		return "SERVER_BUSY"
	return "DISCONNECTED"


static func _valid_id(value: String) -> bool:
	if value.is_empty() or value.length() > 128:
		return false
	for i: int in value.length():
		var c: int = value.unicode_at(i)
		if not ((c >= 97 and c <= 122) or (c >= 65 and c <= 90) or (c >= 48 and c <= 57) or c == 95 or c == 45):
			return false
	return true


func _process(_delta: float) -> void:
	if _socket != null:
		_socket.poll()
		match _socket.get_ready_state():
			WebSocketPeer.STATE_OPEN:
				if _phase == Phase.CONNECTING:
					_phase = Phase.GREETING
				while _socket != null and _socket.get_available_packet_count() > 0:
					_receive(_socket.get_packet())
			WebSocketPeer.STATE_CLOSED:
				_fail("DISCONNECTED")
				return
	var now: int = Time.get_ticks_msec()
	if (_waiting != null and now > _deadline_ms) or (_phase == Phase.OPEN and now > _idle_ms):
		_fail("DISCONNECTED")


## Lời chào khi vào phòng: mã nối lại, rồi tên bộ đồng bộ trạng thái "none".
## Từ Colyseus 0.18, máy chủ ghi thêm độ dài trạng thái ở cuối. Phòng này không có trạng thái nên byte đó là 0.
static func is_greeting(packet: PackedByteArray) -> bool:
	if packet.size() < 2 or packet[0] != JOIN or packet[1] == 0:
		return false
	var end: int = packet[1] + 7
	if packet.size() != end and not (packet.size() == end + 1 and packet[end] == 0):
		return false
	return packet[end - 5] == 4 and packet.slice(end - 4, end).get_string_from_ascii() == "none"


func _receive(packet: PackedByteArray) -> void:
	if _socket.was_string_packet() or packet.size() < 2:
		_fail("DISCONNECTED")
		return
	if _phase == Phase.GREETING:
		if not is_greeting(packet):
			_fail("DISCONNECTED")
			return
		_socket.send(PackedByteArray([JOIN]))
		_phase = Phase.OPEN
		advanced.emit(_phase)
		_preferred = (_preferred + _attempt) % _config.origins.size()
		_attempt = 0
		_idle_ms = Time.get_ticks_msec() + int(IDLE_SECONDS * 1000.0)
		_send(_waiting)
		return
	var tag: int = packet[1]
	if packet[0] != DATA or (tag != REPLY and tag != PUSH):
		_fail("DISCONNECTED")
		return
	var reply: IslandReply = IslandCodec.decode_reply(packet, 2)
	if reply == null:
		_fail("DISCONNECTED")
		return
	_idle_ms = Time.get_ticks_msec() + int(IDLE_SECONDS * 1000.0)
	if tag == PUSH:
		if not reply.error.is_empty() or reply.receipt != null:
			_fail("DISCONNECTED" if reply.error.is_empty() else reply.error)
			return
		pushed.emit(reply)
		return
	if _waiting == null or not _matches(_waiting, reply):
		_fail("DISCONNECTED")
		return
	if not reply.error.is_empty():
		_fail(reply.error)
		return
	_waiting = null
	replied.emit(reply)


static func _matches(request: CommandRequest, reply: IslandReply) -> bool:
	if not reply.error.is_empty():
		return true
	if request.is_read():
		return reply.receipt == null
	return reply.receipt != null and reply.receipt.request_id == request.id and reply.state.account.uid == request.uid


func _send(request: CommandRequest) -> void:
	var packet: PackedByteArray = PackedByteArray([DATA, REQUEST])
	packet.append_array(IslandCodec.encode_request(request))
	if packet.size() > REQUEST_LIMIT or _socket.send(packet) != OK:
		_fail("DISCONNECTED")


func _fail(code: String) -> void:
	var was_waiting: bool = _waiting != null
	if _phase == Phase.CONNECTING or _phase == Phase.GREETING:
		# Chỗ vừa xin có thể còn được giữ. Lượt sau mới đổi địa chỉ.
		_preferred = (_preferred + _attempt + 1) % _config.origins.size()
	close()
	if was_waiting:
		replied.emit(IslandReply.failed(code))

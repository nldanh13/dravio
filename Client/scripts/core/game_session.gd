extends Node
## Autoload `Session`: phiên chơi, đồng hồ máy chủ và hàng lệnh. Nơi duy nhất nói chuyện với IslandServer.
## Màn hình chỉ nghe signal và gọi [method send]; không màn nào tự sửa [member state].

signal state_changed(state: IslandState)
signal receipt_received(receipt: CommandReceipt)
signal command_rejected(code: String)
signal link_changed(link: Link, code: String)
signal busy_changed(busy: bool)
## Bước mở kênh vừa xong, cho thanh tải của màn khởi động.
signal advanced(phase: IslandSocket.Phase)

enum Link { IDLE, CONNECTING, ONLINE, RECONNECTING, BLOCKED }

## Chỉ các lệnh máy chủ có và client này thật sự dùng: P1 và nghiên cứu.
const ENDPOINTS: Array[String] = [
	LayoutRules.SAVE, LayoutRules.ACTIVATE, LayoutRules.EDIT, DecorRules.PLACE, DecorRules.MOVE, DecorRules.STORE, GeneRules.STUDY, EvolutionRules.START, EvolutionRules.CANCEL, EvolutionRules.CLAIM, EvolutionRules.QUEUE, EvolutionRules.UNQUEUE, EvolutionRules.SWITCH, EvolutionRules.EXTEND,
	"intro.complete_or_skip", "leader.create", "tutorial.find_egg", "tutorial.place_egg", "tutorial.hatch_complete",
	"tutorial.dragon_seen", "tutorial.build_farm", "tutorial.feed", "tutorial.complete",
	"UI_building_collect", "UI_building_build", "UI_building_upgrade", TodoRules.HARVEST_ALL,
	"UI_dragon_profile_feed", TodoRules.FEED_ALL, "UI_quest_claim", StoryRules.CLAIM, AchievementRules.CLAIM, AchievementRules.DISPLAY,
	HatchRules.START, HatchRules.CLAIM, BreedRules.CONFIRM, RosterRules.MOVE, RosterRules.RELEASE, RosterRules.REPRESENT, JourneyRules.ROAD, JourneyRules.TREE, RoadRules.LIFT, LandRules.EXPAND, FeedRules.SETTINGS, "visit_dragon_profile",
	SkillRules.LEARN, SkillRules.TEACH, SkillRules.EQUIP, SkillRules.UPGRADE, SkillSetRules.SAVE, SkillSetRules.APPLY, ScrollRules.GIFT, ScrollRules.CHOOSE, FestivalRules.CLAIM, FestivalRules.WEAR,
	GearRules.EQUIP, GearRules.UNEQUIP, GearRules.PRESET, GearRules.ENHANCE, ForgeRules.SOCKET, ForgeRules.UNSOCKET, ForgeRules.UPGRADE, ForgeRules.UNLOCK, ForgeRules.CLAIM,
	CraftRules.CONFIRM, BagRules.USE, MailRules.CLAIM, MailRules.CLAIM_ALL,
	"UI_pve_resolve", PveRules.TRIAL,
	ResearchRules.START, ResearchRules.QUEUE, ResearchRules.CANCEL, ResearchRules.UNQUEUE, ResearchRules.FINISH,
	ExpeditionRules.PREVIEW, ExpeditionRules.START, ExpeditionRules.RECALL,
	CoreRules.TEND, CoreRules.SHELTER, CoreRules.DEFEND,
	BuildRules.CANCEL, BuildRules.MOVE, BuildRules.QUEUE, BuildRules.UNQUEUE, BuildRules.RAISE,
	WorkRules.ASSIGN, WorkRules.HELP, WorkRules.CREW, WorkRules.REST, WorkRules.RENAME,
	RosterRules.FAVORITE, MailRules.TIDY,
	SpecRules.CHOOSE, SpecRules.CANCEL, SpecRules.FINISH,
]
const RETRY_SECONDS: Array[float] = [2.0, 4.0, 8.0]
const TRANSIENT_ERRORS: Array[String] = ["DISCONNECTED", "SERVER_BUSY"]
## Quá chừng này thì thôi tự thử và chờ người chơi bấm Thử lại.
const GIVE_UP_SECONDS: float = 30.0
const REVISION: String = "expected_revision="

var state: IslandState = null
var link: Link = Link.IDLE
var link_code: String = ""

var _config: ServerConfig
var _socket: IslandSocket
var _pending_store: PendingStore = PendingStore.new()
var _sequence: int = 0
var _write: CommandRequest = null
## Lệnh vừa rồi là lần gửi lại vì đảo đã sang bản mới; không gửi lại lần thứ ba.
var _resent: bool = false
var _retry: Timer
var _paused: bool = false
var _retry_on_resume: bool = false
var _retry_count: int = 0
var _lost_at_ms: int = -1
var _clock_base: int = 0
var _clock_ticks_ms: int = 0


func _ready() -> void:
	_retry = Timer.new()
	_retry.one_shot = true
	_retry.timeout.connect(_sync)
	add_child(_retry)


func _notification(what: int) -> void:
	match what:
		NOTIFICATION_APPLICATION_PAUSED:
			# Không giữ socket dưới nền; lệnh đang chờ vẫn nằm trong PendingStore.
			_paused = true
			if _socket != null:
				_socket.close()
			_retry.stop()
		NOTIFICATION_APPLICATION_RESUMED:
			# Nếu đang gửi lại lệnh, một lần nối lại thừa sẽ kẹt ở RECONNECTING
			# vì biên nhận chỉ hoàn tất lệnh chứ không đổi trạng thái kết nối.
			if not _paused:
				return
			_paused = false
			var deferred_retry := _retry_on_resume and link_code in TRANSIENT_ERRORS
			_retry_on_resume = false
			if _socket != null and link != Link.IDLE and (link != Link.BLOCKED or deferred_retry):
				retry_now()


func start(config: ServerConfig) -> void:
	stop()
	_config = config
	_socket = IslandSocket.new(config)
	_socket.replied.connect(_on_replied)
	_socket.pushed.connect(_on_pushed)
	_socket.closed.connect(_on_closed)
	_socket.advanced.connect(advanced.emit)
	add_child(_socket)
	_write = _pending_store.load_for(config.scope())
	_set_link(Link.CONNECTING, "")
	_sync()


func stop() -> void:
	_retry.stop()
	_retry_on_resume = false
	if _socket != null:
		_socket.closed.disconnect(_on_closed)
		_socket.close()
		_socket.queue_free()
		_socket = null
	state = null
	_write = null
	_sequence = 0
	_retry_count = 0
	_lost_at_ms = -1
	_set_link(Link.IDLE, "")


func retry_now() -> void:
	# Bộ đếm của hộp mất mạng chạy riêng với bộ đếm của Session.
	if _paused:
		_retry_on_resume = true
		return
	_retry_count = 0
	_lost_at_ms = -1
	_set_link(Link.RECONNECTING if state != null else Link.CONNECTING, "")
	_sync()


## Giờ máy chủ (giây unix). Dùng để hiển thị, không bao giờ để tính thưởng.
func server_now() -> int:
	return _clock_base + (Time.get_ticks_msec() - _clock_ticks_ms) / 1000


func is_busy() -> bool:
	return _write != null


## Gửi một lệnh. Trả false nếu đang mất mạng, đang đồng bộ hoặc còn lệnh trước chưa có biên nhận.
func send(endpoint: String, target: String = "", payload: String = "") -> bool:
	if not ENDPOINTS.has(endpoint):
		push_error("Endpoint is outside the contract: " + endpoint)
		return false
	if state == null or link != Link.ONLINE:
		command_rejected.emit("DISCONNECTED")
		return false
	if _write != null or _socket.is_busy():
		return false
	var request: CommandRequest = CommandRequest.new()
	request.sequence = _sequence + 1
	request.id = _new_id()
	request.uid = state.account.uid
	request.endpoint = endpoint
	request.target = target
	request.payload = payload
	if not _pending_store.save(_config.scope(), request):
		_set_link(Link.BLOCKED, "PENDING_STORAGE")
		return false
	_write = request
	busy_changed.emit(true)
	_socket.exchange(request)
	return true


static func _new_id() -> String:
	var bytes: PackedByteArray = Crypto.new().generate_random_bytes(16)
	bytes[6] = (bytes[6] & 0x0f) | 0x40
	bytes[8] = (bytes[8] & 0x3f) | 0x80
	return bytes.hex_encode()


func _sync() -> void:
	if not _paused and _socket != null and not _socket.is_busy():
		_socket.exchange(CommandRequest.new())


func _on_replied(reply: IslandReply) -> void:
	if not reply.error.is_empty():
		_on_lost(reply.error)
		return
	if not _accept(reply):
		return
	if reply.receipt != null:
		_finish(reply.receipt)
		return
	_lost_at_ms = -1
	_retry_count = 0
	_set_link(Link.ONLINE, "")
	_resume_write()


func _on_pushed(reply: IslandReply) -> void:
	if reply.sequence < _sequence:
		return
	_accept(reply)


func _on_closed() -> void:
	if link == Link.ONLINE:
		_on_lost("DISCONNECTED")


func _accept(reply: IslandReply) -> bool:
	_clock_base = reply.now
	_clock_ticks_ms = Time.get_ticks_msec()
	_sequence = reply.sequence
	var previous: IslandState = state
	state = reply.state
	if previous != null and previous.account.uid == state.account.uid and state.pve.history_omitted:
		state.pve.history = previous.pve.history
		if previous.core.last_id == state.core.last_id:
			state.core.last_battle = previous.core.last_battle
		var trip: WorldState.Flight = state.world.last_return
		if trip != null and previous.world.last_return != null and previous.world.last_return.id == trip.id:
			trip.battle = previous.world.last_return.battle
	state_changed.emit(state)
	return true


## Sau khi đồng bộ lại: gửi đúng lệnh cũ. Nếu máy chủ đã xử lý, nó trả lại biên nhận cũ.
func _resume_write() -> void:
	if _write == null:
		return
	if _write.uid != state.account.uid or _write.sequence < _sequence or _write.sequence > _sequence + 1:
		_write = null
		_pending_store.clear()
		busy_changed.emit(false)
		command_rejected.emit("PENDING_SUPERSEDED")
		return
	busy_changed.emit(true)
	_socket.exchange(_write)


func _finish(receipt: CommandReceipt) -> void:
	var sent: CommandRequest = _write
	_write = null
	_pending_store.clear()
	busy_changed.emit(false)
	var again: bool = not _resent and not receipt.accepted and receipt.error_code == "VERSION_MISMATCH" and sent != null and sent.payload.contains(REVISION)
	_resent = again
	if receipt.accepted:
		receipt_received.emit(receipt)
	elif again and send(sent.endpoint, sent.target, with_revision(sent.payload, state.revision)):
		pass # Đảo vừa sang giây mới đúng lúc bấm, không phải lỗi của người chơi: gửi lại một lần theo bản vừa nhận.
	else:
		command_rejected.emit(receipt.error_code)


static func with_revision(payload: String, revision: int) -> String:
	var parts: PackedStringArray = payload.split("&")
	for i: int in parts.size():
		if parts[i].begins_with(REVISION):
			parts[i] = REVISION + str(revision)
	return "&".join(parts)


func _on_lost(code: String) -> void:
	if link == Link.BLOCKED:
		return
	var now: int = Time.get_ticks_msec()
	if _lost_at_ms < 0:
		_lost_at_ms = now
	# Điện thoại vừa đổi mạng thì máy chủ còn tưởng đường cũ của chính mình đang sống, vài giây sau mới nhả đảo.
	var own_ghost: bool = code == "SESSION_IN_USE" and state != null
	var transient: bool = code in TRANSIENT_ERRORS or own_ghost
	if not transient or now - _lost_at_ms > int(GIVE_UP_SECONDS * 1000.0):
		# IslandSocket báo đóng trước khi trả lỗi của lệnh. Hủy lần thử do _on_closed đã hẹn.
		_retry.stop()
		_set_link(Link.BLOCKED, code)
		return
	_set_link(Link.RECONNECTING if state != null else Link.CONNECTING, code)
	if not _paused and _retry.is_stopped():
		# Máy chủ sắp nhả đảo nên cứ hỏi đều, không giãn ra.
		_retry.start(RETRY_SECONDS[0 if own_ghost else mini(_retry_count, RETRY_SECONDS.size() - 1)])
		_retry_count += 1


func _set_link(next: Link, code: String) -> void:
	if link == next and link_code == code:
		return
	link = next
	link_code = code
	link_changed.emit(next, code)

extends Node
## Mô phỏng chuyển ứng dụng sau khi gửi lệnh nhưng trước khi đọc biên nhận.

var _receipts: PackedStringArray = []
var _failed: bool = false


func _ready() -> void:
	get_tree().create_timer(45.0).timeout.connect(get_tree().quit.bind(1))
	var config: ServerConfig = ServerConfig.load_config()
	if not config.ready() or OS.get_environment("P1_RESUME_RESULT").is_empty():
		printerr("Run with node Client/tools/check-pause-resume.mjs")
		get_tree().quit(1)
		return
	Session.receipt_received.connect(func(receipt: CommandReceipt) -> void: _receipts.append(receipt.request_id))
	# Chưa tải được đảo thì mã này có thể là một phiên chơi thật ở nơi khác.
	Session._on_lost("SESSION_IN_USE")
	_check(Session.link == Session.Link.BLOCKED and Session._retry.is_stopped(), "no retry on a fresh login conflict")
	Session.start(config)
	await _exercise(config)
	Session.stop()
	if not _failed:
		var result: FileAccess = FileAccess.open(OS.get_environment("P1_RESUME_RESULT"), FileAccess.WRITE)
		result.store_string("OK")
		result.close()
	get_tree().quit(1 if _failed else 0)


func _exercise(config: ServerConfig) -> void:
	if not await _online():
		return
	var uid: String = Session.state.account.uid
	var sequence: int = Session._sequence
	var step: TutorialFlow.Step = TutorialFlow.current(Session.state)
	if not _check(step != null and step.id == "TUT_002", "fresh island"):
		return
	if not _check(Session.send(step.endpoint, "", TutorialFlow.payload(step, Session.state)), "request sent"):
		return
	var pending: CommandRequest = PendingStore.new().load_for(config.scope())
	if not _check(pending != null and pending.uid == uid and pending.sequence == sequence + 1, "pending request saved"):
		return
	Session.notification(NOTIFICATION_APPLICATION_PAUSED)
	_check(Session._retry.is_stopped(), "no retry timer while paused")
	# Cho bộ đếm thử lại qua mốc đầu dù ứng dụng vẫn xử lý khung hình.
	await get_tree().create_timer(Session.RETRY_SECONDS[0] + 0.8).timeout
	_check(not Session._socket.is_open() and not Session._socket.is_busy(), "socket remains closed")
	var saved: CommandRequest = PendingStore.new().load_for(config.scope())
	_check(saved != null and saved.id == pending.id and _receipts.is_empty(), "no settlement in background")
	Session.notification(NOTIFICATION_APPLICATION_RESUMED)
	# Bắt đúng lúc đồng bộ xong và lệnh cũ vừa được gửi lại, trước biên nhận.
	while Session.link == Session.Link.RECONNECTING:
		await Session._socket.replied
	if not _check(Session.is_busy() and Session._socket.is_busy(), "pending request replayed on resume"):
		return
	Session.notification(NOTIFICATION_APPLICATION_RESUMED)
	if not _check(Session.link == Session.Link.ONLINE, "duplicate resume keeps replay online"):
		return
	if not await _online():
		return
	_check(Session.state.account.uid == uid, "resumed the same island")
	_check(Session._sequence == sequence + 1 and _receipts == PackedStringArray([pending.id]), "one matching receipt")
	_check(not FileAccess.file_exists(PendingStore.PATH), "pending record cleared after receipt")
	await _switch_network(uid)
	if not _failed:
		await _late_retry(uid)


func _switch_network(uid: String) -> void:
	# Đổi mạng giữa phiên. Đường cũ chưa được máy chủ nhả khi đã thử nối lại.
	Session._socket.close()
	Session._retry.stop()
	Session._on_lost("SESSION_IN_USE")
	_check(Session.link == Session.Link.RECONNECTING and not Session._retry.is_stopped()
		and is_equal_approx(Session._retry.wait_time, Session.RETRY_SECONDS[0]), "retry the old connection after two seconds")
	Session.notification(NOTIFICATION_APPLICATION_PAUSED)
	Session._on_lost("SESSION_IN_USE")
	_check(Session.link == Session.Link.RECONNECTING and Session._retry.is_stopped(), "late session conflict cannot retry in background")
	Session.notification(NOTIFICATION_APPLICATION_RESUMED)
	if await _online():
		_check(Session.state.account.uid == uid and _receipts.size() == 1, "network switch keeps the island and receipt count")


func _late_retry(uid: String) -> void:
	# Mất mạng đủ lâu để Main hiện hộp mất kết nối và hẹn thử lại sau 30 giây.
	Session._socket.close()
	Session._retry.stop()
	Session._set_link(Session.Link.BLOCKED, "DISCONNECTED")
	Session.notification(NOTIFICATION_APPLICATION_PAUSED)
	Session.retry_now() # Main._retry_quietly khi bộ đếm hết giờ trong lúc ở nền.
	_check(not Session._socket.is_busy() and not Session._socket.is_open(), "late retry cannot open a socket in background")
	_check(Session.link == Session.Link.BLOCKED, "keep offline state until resume")
	Session.notification(NOTIFICATION_APPLICATION_RESUMED)
	if not await _online():
		return
	_check(Session.state.account.uid == uid and _receipts.size() == 1, "deferred retry restores the same island once")

	# Lệnh đang chờ khi kênh đóng. Lỗi lưu của máy chủ đến sau tín hiệu mất mạng.
	if not _check(Session.send("leader.create", "", "template=f&name=Mộc Lan"), "second request sent"):
		return
	var pending_id: String = Session._write.id
	Session._socket._fail("SAVE_UNAVAILABLE")
	if not _check(Session.link == Session.Link.BLOCKED and Session.link_code == "SAVE_UNAVAILABLE"
		and Session._retry.is_stopped(), "save error cancels the automatic retry"):
		return
	Session.retry_now()
	if not await _online():
		return
	_check(Session.state.account.uid == uid and _receipts.size() == 2 and _receipts[1] == pending_id,
		"manual retry settles the same request once")

	# Trạng thái cần người chơi xử lý không được tự đổi thành một lần thử mới.
	Session._set_link(Session.Link.BLOCKED, "AUTH_REQUIRED")
	Session.notification(NOTIFICATION_APPLICATION_PAUSED)
	_check(not Session._socket.is_open(), "pause closes the blocked channel")
	Session.retry_now()
	Session.notification(NOTIFICATION_APPLICATION_RESUMED)
	_check(Session.link == Session.Link.BLOCKED and Session.link_code == "AUTH_REQUIRED" and not Session._socket.is_busy(), "resume respects the authentication block")


func _online() -> bool:
	while Session.link != Session.Link.ONLINE or Session.is_busy():
		if Session.link == Session.Link.BLOCKED:
			return _check(false, "blocked: " + Session.link_code)
		await get_tree().process_frame
	return true


func _check(ok: bool, message: String) -> bool:
	if ok:
		print("ok   ", message)
	else:
		_failed = true
		printerr("FAIL ", message)
	return ok

extends Node
## Phát lại những gì bot của máy chủ (LateFuzzTests) gửi về, vừa mở màn vừa bấm nút ngẫu nhiên. Chạy bằng Client/tools/check-monkey.mjs.
## Tham số đầu là `live` thì chơi trên máy chủ thật: nút nào sáng mà bấm vào bị từ chối là luật của client lệch với máy chủ.

const SCREENS: Array[String] = [
	"build", "dragons", "herd_show", "quests", "story", "progress", "pve", "pve_prep", "pve_history", "dragon", "hatch", "breed", "craft",
	"research", "world", "queue", "specialize", "helper", "job_sites", "rename_dragon", "expand", "auto_feed", "core", "expedition", "bag",
	"mail", "codex", "layouts", "layout_edit", "leader", "ledger", "event", "scroll", "cancel_build",
]

var _rand: RandomNumberGenerator = RandomNumberGenerator.new()
var _island: IslandScene
var _round: String = ""
## Lỗi bố cục đã báo, bỏ qua số và tên riêng để mỗi chỗ chỉ hiện một lần.
var _seen: Dictionary[String, bool] = {}
var _sent: CommandRequest
var _count: int = 0
var _kinds: Dictionary[String, int] = {}
var _refused: int = 0


func _ready() -> void:
	var args: PackedStringArray = OS.get_cmdline_user_args()
	_rand.seed = int(args[1]) if args.size() > 1 else 1
	Settings.reduced_motion = true
	# Không có màn hình thì cửa sổ mặc định chỉ 64 × 64.
	var wide: PackedStringArray = OS.get_environment("DRAVIO_MONKEY_SIZE").split("x")
	get_window().size = Vector2i(int(wide[0]), int(wide[1])) if wide.size() == 2 else Vector2i(1280, 720)
	if OS.has_environment("DRAVIO_MONKEY_LANG"):
		I18n.locale = OS.get_environment("DRAVIO_MONKEY_LANG")
	if args.size() > 2:
		Settings.text_scale = float(args[2])
	ConceptTip.left = 0
	if args[0] == "live":
		await _live(int(args[3]) if args.size() > 3 else 600)
		return
	for file: String in DirAccess.get_files_at(args[0]):
		var reply: IslandReply = IslandCodec.decode_reply(FileAccess.get_file_as_bytes(args[0].path_join(file)))
		if reply == null or reply.state == null:
			printerr("FAIL the client cannot read " + file)
			get_tree().quit(1)
			return
		if file.get_slice("-", 0) != _round:
			await _land(reply, file.get_slice("-", 0))
		var doing: String = "%s on %s" % [file, Router.current()]
		print("AT ", doing)
		Session._accept(reply)
		if reply.receipt != null:
			Session._finish(reply.receipt)
		await get_tree().process_frame
		if _rand.randi() % 3 == 0:
			_visit(reply.state)
			await get_tree().process_frame
			await _look()
		for i: int in _rand.randi() % 4:
			_poke()
			await get_tree().process_frame
			await _look()
	print("PASS replay" if _seen.is_empty() else "FAIL %d layout faults" % _seen.size())
	get_tree().quit(0 if _seen.is_empty() else 1)


func _live(presses: int) -> void:
	PendingStore.new().clear()
	Session.start(ServerConfig.load_config())
	while Session.link != Session.Link.ONLINE:
		await get_tree().process_frame
	var first: IslandReply = IslandReply.new()
	first.state = Session.state
	_sent = CommandRequest.new()
	await _land(first, "live")
	Session.busy_changed.connect(func(busy: bool) -> void:
		if busy and Session._write != null:
			_sent = Session._write
			_count += 1
			_kinds[_sent.endpoint] = _kinds.get(_sent.endpoint, 0) + 1)
	Session.command_rejected.connect(func(code: String) -> void:
		_refused += 1
		printerr("REFUSED %s %s target=%s payload=%s" % [code, _sent.endpoint, _sent.target, _sent.payload]))
	for i: int in presses:
		match _rand.randi() % 8:
			0, 1: _visit(Session.state)
			2:
				Router.clear()
				_island._show_building(_one(Session.state.buildings).id)
			3:
				Router.clear()
				_island._card.show_dragon(_one(Session.state.dragons).id)
			_: _poke()
		await get_tree().process_frame
		var wait_until: int = Time.get_ticks_msec() + 15000
		while (Session.is_busy() or Session.link != Session.Link.ONLINE) and Time.get_ticks_msec() < wait_until:
			await get_tree().process_frame
		if Session.link != Session.Link.ONLINE:
			printerr("FAIL lost the server: " + Session.link_code)
			get_tree().quit(1)
			return
	print("%s live: %d commands of %d kinds, %d refused" % ["PASS" if _refused == 0 else "FAIL", _count, _kinds.size(), _refused])
	print("SENT ", _kinds)
	Session.stop()
	get_tree().quit(0 if _refused == 0 else 1)


## Các hộp chứa cần vài khung hình mới xếp xong, nên lỗi nào còn sau nửa giây mới tính.
func _look() -> void:
	# Dòng báo còn đang trượt vào thì chưa ở chỗ của nó.
	_island._notice.hide()
	await get_tree().process_frame
	if _fresh().is_empty():
		return
	await get_tree().create_timer(0.5).timeout
	_island._notice.hide()
	var found: PackedStringArray = _fresh()
	for flaw: String in found:
		_seen[_kind(flaw)] = true
		printerr("LAYOUT ", flaw)
	if not found.is_empty() and OS.get_cmdline_user_args().size() > 3:
		await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png("%s/%03d.png" % [OS.get_cmdline_user_args()[3], _seen.size()])


func _fresh() -> PackedStringArray:
	var found: PackedStringArray = []
	for flaw: String in LayoutAudit.flaws(_island, Router.current()):
		if not _seen.has(_kind(flaw)):
			found.append(flaw)
	return found


static func _kind(flaw: String) -> String:
	return RegEx.create_from_string("[0-9.]+").sub(flaw, "#", true)


## Mỗi vòng của bot là một đảo khác.
func _land(reply: IslandReply, round_name: String) -> void:
	_round = round_name
	if _island != null:
		Router.clear()
		_island.queue_free()
		await get_tree().process_frame
	Session.state = reply.state
	_island = (load("res://scenes/IslandScene.tscn") as PackedScene).instantiate()
	add_child(_island)
	await get_tree().process_frame


func _visit(state: IslandState) -> void:
	var id: String = SCREENS[_rand.randi() % SCREENS.size()]
	var args: Dictionary = {}
	match id:
		"dragon", "breed", "job_sites", "rename_dragon":
			args["id"] = _one(state.dragons).id
		"specialize", "helper", "cancel_build":
			args["id"] = _one(state.buildings).id
		"layout_edit":
			if state.layout_plans.is_empty():
				return
			args["slot"] = _one(state.layout_plans.keys())
		"expedition":
			# Bản đồ chỉ cho chọn đội ở nơi có việc để làm.
			var places: Array = WorldCatalog.p2().pois.filter(func(poi: WorldCatalog.Poi) -> bool: return not ExpeditionRules.job_at(poi, state).is_empty() and ExpeditionRules.block(poi, state, Session.server_now()).is_empty())
			if places.is_empty():
				return
			args["poi"] = _one(places).id
	print("OPEN ", id, " ", args)
	Router.open(id, args)


func _poke() -> void:
	var buttons: Array[Node] = (Router.top() if Router.top() != null else _island as Node).find_children("*", "BaseButton", true, false)
	buttons = buttons.filter(func(node: Node) -> bool: return (node as BaseButton).is_visible_in_tree() and not (node as BaseButton).disabled and not node is LinkButton)
	if buttons.is_empty():
		return
	# Chơi thật thì ưu tiên nút gửi lệnh, nếu không phần lớn cú bấm chỉ là mở và đóng màn.
	var writes: Array[Node] = buttons.filter(func(node: Node) -> bool: return node.is_in_group(WriteLock.GROUP))
	if _sent != null and _rand.randi() % 2 == 0 and not writes.is_empty():
		buttons = writes
	var button: BaseButton = _one(buttons)
	print("PRESS ", Router.current(), " ", button.get("text"), " ", button.name)
	if button.toggle_mode:
		button.button_pressed = not button.button_pressed
	button.pressed.emit()


func _one(list: Array) -> Variant:
	return list[_rand.randi() % list.size()]

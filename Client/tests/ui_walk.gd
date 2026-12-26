extends Node
## Mở Main.tscn thật và chơi chỉ bằng cú chạm, như người chơi. Chạy qua tools/check-live.mjs --ui, --pve, --research, --expedition hoặc --storm [thư mục ảnh].

const LONG_NAME: String = LayoutAudit.LONG_NAME
const LIMIT_SECONDS: float = 150.0

var _main: Node
var _shots: String = ""
var _failed: bool = false
## Lỗi bố cục không chặn lượt chơi, để một lần chạy thấy hết.
var _flaws: int = 0


func _ready() -> void:
	var args: PackedStringArray = OS.get_cmdline_user_args()
	for arg: String in args:
		match arg.get_slice("=", 0):
			"lang":
				I18n.set_language(arg.get_slice("=", 1))
			"cutout":
				SafeArea.simulated_left = arg.get_slice("=", 1).to_float()
			"stretch":
				I18n.stretch = arg.get_slice("=", 1).to_float()
			"text":
				Settings.set_text_scale(arg.get_slice("=", 1).to_float())
				if not is_equal_approx(Settings.text_scale, arg.get_slice("=", 1).to_float()):
					_fail("The settings have no text size " + arg.get_slice("=", 1))
			"shots":
				_shots = arg.get_slice("=", 1)
	# Lời giải thích khái niệm chỉ hiện trong đoạn thử của nó, để không che thứ đang đo ở các màn khác.
	ConceptTip.left = 0
	# Ảnh chụp luôn dưới trời sáng, chạy lúc nào cũng như nhau.
	DayLight.fixed = 0
	# Lượt này kiểm cả động tác vuốt rồng và tiếng chân tới tổ. Máy chạy thử có thể đang giảm chuyển động.
	if not args.is_empty() and args[0] == "specialize":
		Settings.reduced_motion = false
	get_tree().create_timer(LIMIT_SECONDS).timeout.connect(_fail.bind("Timed out"))
	Session.command_rejected.connect(func(code: String) -> void: _fail("Rejected: " + code))
	_main = (load("res://scenes/Main.tscn") as PackedScene).instantiate()
	add_child(_main)
	# Khung chứa chỉ xếp chỗ xong ở cuối khung hình đầu.
	await get_tree().process_frame
	await get_tree().process_frame
	await _shot("boot")
	while Session.state == null and not _failed:
		await get_tree().process_frame
	await _wait(0.6)
	if args.size() > 0 and args[0] == "pve":
		await _pve()
	elif args.size() > 0 and args[0] == "research":
		await _research()
	elif args.size() > 0 and args[0] == "expedition":
		await _expedition()
	elif args.size() > 0 and args[0] == "specialize":
		await _specialize()
	elif args.size() > 0 and args[0] == "evolve":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _evolve()
	elif args.size() > 0 and args[0] == "forge":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _forge()
	elif args.size() > 0 and args[0] == "scroll":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _scrolls()
	elif args.size() > 0 and args[0] == "herd":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _herd()
	elif args.size() > 0 and args[0] == "team":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _team()
	elif args.size() > 0 and args[0] == "keep":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _keepsakes()
	elif args.size() > 0 and args[0] == "grow":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _grow()
	elif args.size() > 0 and args[0] == "hurry":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _hurry()
	elif args.size() > 0 and args[0] == "festival":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _festival()
	elif args.size() > 0 and args[0] == "layout":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _layouts()
	elif args.size() > 0 and args[0] == "ruin":
		await _wait(1.0)
		Router.clear()
		await _wait(0.3)
		await _ruin()
	elif args.size() > 0 and args[0] == "storm":
		await _storm()
	else:
		await _tutorial()
		await _screens()
		await _concepts()
		await _shortage()
		await _last_seconds()
		await _weary_dragon()
		await _gains()
		await _offline()
		await _build()
	Session.stop()
	if _flaws > 0:
		_fail("%d layout problems" % _flaws)
	print("ui_walk: ", "FAIL" if _failed else "OK")
	get_tree().quit(1 if _failed else 0)


func _tutorial() -> void:
	while not _failed and not Session.state.account.tutorial_done:
		var step: TutorialFlow.Step = TutorialFlow.current(Session.state)
		await _wait(0.6)
		await _shot(step.id)
		match step.id:
			"TUT_002":
				await _press(I18n.t("ui.godot.start"))
			"TUT_003":
				await _press_named(I18n.t("ui.lc.model.f"))
				var field: LineEdit = _find(func(node: Node) -> bool: return node is LineEdit and (node as LineEdit).is_visible_in_tree())
				field.text = "Mộc Lan"
				field.text_changed.emit(field.text)
				# Đổi qua lại thứ tiếng thì mẫu và tên đang nhập vẫn còn.
				var spoken: String = I18n.locale
				for next: String in ["en" if spoken == "vi" else "vi", spoken]:
					await _press(I18n.t("ui.set.lang." + next))
					await _wait(0.2)
					if I18n.locale != next:
						_fail("The language did not change to " + next)
				field = _find(func(node: Node) -> bool: return node is LineEdit and (node as LineEdit).is_visible_in_tree())
				if field.text != "Mộc Lan":
					_fail("Changing the language lost the name")
				await _shot("TUT_003_ready")
				await _keyboard(field)
				await _press(I18n.t("ui.godot.start"))
			"TUT_011":
				await _press(I18n.t("ui.godot.done"))
			"TUT_006":
				pass
			_:
				var marker: Node3D = _find(func(node: Node) -> bool: return node is TutorialMarker)
				await _tap(get_viewport().get_camera_3d().unproject_position(marker.position + Vector3(0, 0.6, 0)))
		var patience: int = Time.get_ticks_msec() + 15000
		while not _failed and TutorialFlow.current(Session.state) == step:
			await get_tree().process_frame
			if Time.get_ticks_msec() > patience:
				_fail("Tapping did not finish " + step.id)
		if step.id == "TUT_006":
			# Rồng Mộc hiện ra rồi tự trả lại đảo.
			await _until(func() -> bool: return Router.current() == "reveal", "The first dragon hatched without its moment")
			await _wait(2.8)
			await _shot("TUT_006_reveal")
			await _until(func() -> bool: return Router.depth() == 0, "The first hatch did not give the island back")


## Bàn phím ảo che nửa dưới màn hình: ô tên phải trượt lên trên nó, rồi về chỗ cũ khi bàn phím đóng.
func _keyboard(field: LineEdit) -> void:
	var home: float = field.global_position.y
	field.grab_focus()
	KeyboardLift.simulated_height = DisplayServer.window_get_size().y / 2
	await _wait(0.3)
	await _shot("TUT_003_keyboard")
	if DisplayServer.window_get_size().y > 0 and field.get_global_rect().end.y > get_viewport().get_visible_rect().size.y / 2:
		_fail("The keyboard covers the name field")
	KeyboardLift.simulated_height = 0
	field.release_focus()
	await _wait(0.3)
	if absf(field.global_position.y - home) > 1.0:
		_fail("The window did not come back after the keyboard closed")


func _screens() -> void:
	await _wait(2.4)
	await _shot("island")
	if AudioManager.current_track().is_empty() or not AudioManager.is_music_playing():
		_fail("No island music")
	for id: String in ["quests", "dragons", "build", "pve", "settings", "bag", "mail", "codex", "hatch", "breed", "craft", "leader"]:
		Router.open(id)
		await _wait(0.2)
		await _shot("screen_" + id)
		if id == "settings":
			await _settings()
		if id == "quests":
			(_find(func(node: Node) -> bool: return node is QuestScreen) as QuestScreen)._select("main")
			await _wait(0.2)
			await _shot("screen_quests_ready")
			var claim: Button = _find(_is_button.bind(I18n.t("ui.quest.claim")))
			if claim == null:
				_fail("No claimable quest on screen")
				return
			var before: int = Session.state.quests.claimed.size()
			await _tap(claim.get_global_rect().get_center())
			await _wait(0.6)
			if Session.state.quests.claimed.size() != before + 1:
				_fail("Quest reward was not claimed")
			await _progress()
		Router.back()
		await _wait(0.1)
	await _profile()
	await _tap_view(IslandState.HQ)
	await _wait(0.3)
	await _shot("card_hq")
	var camera: IslandCamera = get_viewport().get_camera_3d()
	var from: Vector3 = camera.position
	await _drag(Vector2(640, 300), Vector2(420, 200))
	if camera.position.distance_to(from) < 1.0:
		_fail("Dragging did not move the camera")
	await _pinch()
	await _shot("zoomed")
	await _double_tap()


## Thẻ Còn thiếu: thu hoạch ngay trong thẻ thì số thiếu giảm theo, và Đi tới mở đúng màn.
func _shortage() -> void:
	Router.clear()
	var cost: Dictionary[String, int] = {"food": Session.state.balance("food") + 5000, "stone": Session.state.balance("stone") + 40}
	Router.open("shortage", {"cost": cost})
	await _wait(0.3)
	await _shot("shortage")
	var collect: Button = _find(_is_button.bind(I18n.t("ui.todo.harvest_all")))
	if collect != null:
		var food: int = Session.state.balance("food")
		await _press(I18n.t("ui.todo.harvest_all"))
		await _until(func() -> bool: return Session.state.balance("food") > food, "Collecting from the shortage card did nothing")
		await _wait(0.4)
		await _shot("shortage_collected")
	await _press(I18n.t("ui.quest.go"))
	await _wait(0.3)
	if Router.depth() != 2:
		_fail("Go did not open a screen above the shortage card")
	Router.clear()
	await _wait(0.2)
	await _broke()


## Nút chính của thẻ công trình chỉ chỗ kiếm khi đảo hết sạch tài nguyên.
func _broke() -> void:
	# Các bước trước có thể để camera lệch, Nhà chính nằm dưới nút của HUD.
	var hall: BuildingView = _find(func(node: Node) -> bool: return node is BuildingView and (node as BuildingView).type_id == IslandState.HQ)
	(_find(func(node: Node) -> bool: return node is IslandCamera) as IslandCamera).focus_on(hall.position, IslandCamera.START_DISTANCE)
	await _wait(0.8)
	var purse: Dictionary[String, int] = _empty_purse()
	await _tap_view(IslandState.HQ)
	await _wait(0.3)
	await _shot("broke_card")
	await _press(I18n.t("ui.short.open"))
	await _wait(0.3)
	await _shot("broke_card_short")
	if Router.current() != "shortage":
		_fail("The building card did not open the shortage card")
	Router.clear()
	Router.open("build")
	await _wait(0.3)
	await _shot("broke_build")
	await _press(I18n.t("ui.short.open"))
	await _wait(0.3)
	await _shot("broke_build_short")
	if Router.current() != "shortage" or Router.depth() != 2:
		_fail("The Build screen did not open the shortage card")
	Router.clear()
	Session.state.balances = purse
	await _wait(0.2)


## Trứng rung trong mấy giây cuối rồi sáng lên chờ nhận.
func _last_seconds() -> void:
	var job: JobState = JobState.new()
	job.id = "walk"
	job.kind = JobState.Kind.INCUBATE
	job.species_id = Session.state.dragons[0].species_id
	job.start_at = Session.server_now() - 60
	job.end_at = Session.server_now() + 3
	Session.state.jobs.append(job)
	Router.open("hatch")
	await _wait(1.2)
	await _shot("hatch_last_seconds")
	await _wait(3.0)
	await _shot("hatch_ready")
	Session.state.jobs.erase(job)
	Router.clear()
	await _new_species()


## Quà bật thành thẻ rồi tự tắt; trứng Sử thi thì mở bảng mừng. Biên nhận giả, máy chủ không đổi.
func _gains() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.balance_delta = {"gold": 1200, "food": 300, "wood": -50}
	receipt.item_delta = {"ITM_003": 2}
	var plain: EggState = EggState.new()
	plain.species_id = "DRG_002"
	receipt.new_eggs = [plain]
	Session.receipt_received.emit(receipt)
	await _wait(0.8)
	await _shot("gain_cards")
	var cards: GainCards = _find(func(node: Node) -> bool: return node is GainCards)
	if not cards.visible or cards.get_child_count() != 4:
		_fail("The gains did not pop up as cards")
	await _wait(1.8)
	if cards.visible:
		_fail("The gain cards stay on screen")
	var rare: EggState = EggState.new()
	rare.species_id = "DRG_008"
	rare.rarity = "Legendary"
	receipt.new_eggs = [plain, rare]
	Session.receipt_received.emit(receipt)
	await _wait(0.6)
	await _shot("rare_egg")
	if Router.current() != "reward":
		_fail("A rare egg did not get its window")
	await _press(I18n.t("ui.btn.claim"))
	await _wait(0.3)
	if Router.depth() != 0:
		_fail("The reward window did not close")


## Rồng đói có dấu trên đầu, chạm dấu thì mở thẻ rồng; no rồi thì dấu mất. Chỉ sửa ảnh chụp của client.
func _weary_dragon() -> void:
	var dragon: DragonState = Session.state.dragons[0]
	var was: int = dragon.satiety
	var id: String = dragon.id
	var view: DragonView = _find(func(node: Node) -> bool: return node is DragonView)
	var camera: IslandCamera = _find(func(node: Node) -> bool: return node is IslandCamera)
	camera.focus_on(view.position, IslandCamera.START_DISTANCE)
	await _wait(0.8)
	var mark: Sprite3D = null
	for attempt: int in 4:
		# Bản đảo mới của máy chủ có thể tới giữa chừng và xóa con số vừa sửa, nên thử lại trên bản đó.
		dragon = Session.state.dragon(id)
		dragon.satiety = 5
		Session.state_changed.emit(Session.state)
		await _wait(0.2)
		mark = _find(func(node: Node) -> bool: return node is Sprite3D and not node.is_queued_for_deletion(), view)
		if mark != null:
			break
	await _shot("dragon_hungry")
	if mark == null or not mark.visible:
		_fail("A starving dragon shows no sign")
		return
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	for attempt: int in 3:
		dragon = Session.state.dragon(id)
		dragon.satiety = 5
		Session.state_changed.emit(Session.state)
		await _wait(0.2)
		mark = _find(func(node: Node) -> bool: return node is Sprite3D and not node.is_queued_for_deletion(), view)
		if mark != null:
			await _tap(camera.unproject_position(mark.global_position))
			await _wait(0.4)
		if card.visible:
			break
	await _shot("dragon_hungry_card")
	if not card.visible:
		_fail("Tapping the sign did not open the dragon card")
	card.close()
	dragon.satiety = was
	Session.state_changed.emit(Session.state)
	await _wait(0.2)
	if _find(func(node: Node) -> bool: return node is Sprite3D and not node.is_queued_for_deletion(), view) != null:
		_fail("A fed dragon still shows the sign")


## Loài gặp lần đầu nở ra: bóng đen, lên màu, rồi thẻ thông tin. Biên nhận giả, máy chủ không đổi.
func _new_species() -> void:
	var receipt: CommandReceipt = CommandReceipt.new()
	receipt.new_dragon = IslandCodec.decode_reply(FileAccess.get_file_as_bytes("res://tests/fixtures/battle_reply.bin"), 0).state.dragons[0]
	receipt.new_dragon.species_id = "DRG_008"
	receipt.new_dragon.age = DragonState.Age.BABY
	receipt.new_dragon.rarity = "Mythic"
	receipt.codex_first = true
	Session.receipt_received.emit(receipt)
	await _wait(1.05)
	await _shot("reveal_crack")
	await _wait(0.8)
	await _shot("reveal_shadow")
	await _wait(2.0)
	await _shot("reveal_end")
	if Router.current() != "reveal":
		_fail("A hatchling did not get its moment")
	Router.clear()
	await _wait(0.2)
	# Sách rồng ngắm được loài đã nuôi ở cả ba tuổi.
	Router.open("codex")
	await _wait(0.4)
	await _press(I18n.t("ui.codex.age", {"a": I18n.t("age.adult")}))
	await _wait(0.5)
	await _shot("codex_hatchling")
	if (_find(func(node: Node) -> bool: return node is DragonStage) as DragonStage)._age != DragonState.Age.BABY:
		_fail("The Dragon Book does not show the hatchling")
	Router.clear()
	await _wait(0.2)


## Chỉ trong ảnh chụp của client, máy chủ không đổi. Trả về số cũ để đặt lại.
func _empty_purse() -> Dictionary[String, int]:
	var purse: Dictionary[String, int] = Session.state.balances
	Session.state.balances = {}
	return purse


## Mất mạng quá lâu: hộp báo đóng được, dải ở mép trên mở lại nó, và Thử lại đưa người chơi về đảo.
func _offline() -> void:
	# Lệnh gửi hơn một giây chưa có trả lời thì phải nói là đang gửi.
	var sending: Callable = func(node: Node) -> bool: return node is Label and (node as Label).text == I18n.t("ui.sys.sending") and (node as Label).is_visible_in_tree()
	Session.busy_changed.emit(true)
	await _until(func() -> bool: return _find(sending) != null, "A slow command said nothing", 3)
	await _shot("sending")
	Session.busy_changed.emit(false)
	await _wait(0.1)
	if _find(sending) != null:
		_fail("The sending strip stayed after the answer")
	# Vừa rớt thì im, quá hai giây rưỡi mới báo; nối lại được thì nói.
	var strip: Control = _main._link_strip
	Session._set_link(Session.Link.RECONNECTING, "DISCONNECTED")
	await _wait(1.0)
	if strip.visible:
		_fail("A short drop was announced")
	Session.retry_now()
	await _until(func() -> bool: return Session.link == Session.Link.ONLINE, "The short drop did not reconnect")
	if strip.visible:
		_fail("A short drop was announced once it was over")
	# Nút gửi lệnh khóa trong lúc đó, kể cả ở màn mới mở; nút chỉ xem thì không.
	var write: Button = WriteLock.guard(UiKit.button("Write", func() -> void: pass))
	var read: Button = UiKit.button("Read", func() -> void: pass)
	var row: HBoxContainer = UiKit.row()
	row.position.y = 200.0
	_main.add_child(row)
	row.add_child(write)
	Session._set_link(Session.Link.RECONNECTING, "DISCONNECTED")
	await _wait(0.2)
	if write.disabled:
		_fail("A short drop locked a button")
	await _until(func() -> bool: return strip.visible, "A long drop said nothing", 4)
	var late: Button = UiKit.button("Late", Session.send.bind(BuildRules.COLLECT, "none", ""))
	row.add_child(late)
	row.add_child(read)
	await _wait(0.1)
	for button: Button in [write, late]:
		if not button.disabled or button.text != I18n.t("ui.reason.offline"):
			_fail("A write button stayed open without a network: " + button.text)
	if read.disabled:
		_fail("A button that sends nothing was locked")
	await _shot("reconnecting")
	Session.retry_now()
	await _until(func() -> bool: return Session.link == Session.Link.ONLINE, "The long drop did not reconnect")
	if write.disabled or late.disabled or write.text != "Write" or late.text != "Late":
		_fail("The write buttons did not come back with the network")
	row.queue_free()
	Session._set_link(Session.Link.BLOCKED, "DISCONNECTED")
	await _wait(0.2)
	await _shot("offline")
	await _press(I18n.t("ui.btn.close"))
	await _wait(0.2)
	await _shot("offline_closed")
	await _press(I18n.t("ui.sys.offline_title"))
	await _wait(0.2)
	await _press(I18n.t("ui.btn.retry"))
	await _until(func() -> bool: return Session.link == Session.Link.ONLINE, "Retry did not reconnect")
	await _wait(0.2)
	await _shot("back_online")
	if _find(_is_button.bind(I18n.t("ui.btn.retry"))) != null:
		_fail("The offline box stayed open after reconnecting")


## Đổi mức hình bằng cú chạm phải tới được cảnh 3D ngay.
func _settings() -> void:
	for tab: String in SettingsScreen.TABS:
		await _press(I18n.t("ui.set.tab." + tab))
		await _wait(0.1)
		await _shot("screen_settings_" + tab)
		if tab == "display":
			await _press(I18n.t("ui.set.quality.low"))
			if not is_equal_approx(get_viewport().scaling_3d_scale, PaceKeeper.STEPS[-1]):
				_fail("Low quality did not reach the island view")
			await _press(I18n.t("ui.set.quality.auto"))
		if tab == "access":
			await _aids()
		if tab == "audio":
			var before: float = Settings.voice_volume
			var softer: Array[Node] = get_tree().root.find_children("*", "Button", true, false).filter(func(node: Button) -> bool: return node.is_visible_in_tree() and node.accessibility_name == I18n.t("ui.set.quieter"))
			await _tap((softer[-1] as Button).get_global_rect().get_center())
			await _wait(0.2)
			if not is_equal_approx(Settings.voice_volume, before - 0.1):
				_fail("The dragon voice slider did not move")
	await _press(I18n.t("ui.btn.open"))
	await _wait(0.2)
	await _press_named(I18n.t("ui.faq.q.repeat"))
	await _wait(0.2)
	await _shot("screen_faq")
	Router.back()
	await _wait(0.2)
	await _press(I18n.t("ui.btn.view"))
	await _wait(0.2)
	await _shot("screen_licenses")
	Router.back()
	await _wait(0.1)


## Bật tương phản cao và chế độ mù màu bằng công tắc, xem vài màn rồi tắt lại.
func _aids() -> void:
	await _flip("ui.set.high_contrast", false)
	await _flip("ui.set.colorblind", false)
	if not Settings.high_contrast or not Settings.colorblind:
		_fail("The aids did not switch on")
	await _shot("aids_settings")
	for id: String in ["quests", "dragons", "build", "leader", "bag"]:
		Router.open(id)
		await _wait(0.2)
		await _shot("aids_" + id)
		Router.back()
		await _wait(0.1)
	Router.clear()
	await _wait(0.2)
	await _shot("aids_island")
	Router.open("settings")
	await _wait(0.2)
	await _press(I18n.t("ui.set.tab.access"))
	await _wait(0.1)
	await _flip("ui.set.high_contrast", true)
	await _flip("ui.set.colorblind", true)
	if Settings.high_contrast or Settings.colorblind:
		_fail("The aids did not switch off")


func _flip(key: String, on: bool) -> void:
	var spoken: String = "%s: %s" % [I18n.t(key), I18n.t("ui.set.on" if on else "ui.set.off")]
	var is_switch: Callable = func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name == spoken
	var screen: SettingsScreen = _find(func(node: Node) -> bool: return node is SettingsScreen)
	await _until(func() -> bool: return _find(is_switch) != null, "No switch \"%s\" on tab %s" % [spoken, screen._tab if screen != null else "none"], 3)
	var button: Button = _find(is_switch)
	if button == null:
		return
	var parent: Node = button
	while not parent is ScrollContainer:
		parent = parent.get_parent()
	(parent as ScrollContainer).ensure_control_visible(button)
	await _wait(0.1)
	await _press_named(spoken)
	await _wait(0.1)


## Mở hồ sơ bằng cú chạm vào thẻ rồng. Máy chủ phải đếm lượt xem cho nhiệm vụ ngày.
func _profile() -> void:
	Router.open("dragons")
	await _wait(0.2)
	await _press_named(Session.state.dragons[0].display_name(I18n.locale))
	await _wait(0.6)
	await _shot("screen_dragon")
	if Router.current() != "dragon" or not Session.state.quests.daily.has(DragonScreen.VISIT):
		_fail("The dragon profile did not open")
	for tab: String in DragonScreen.TABS:
		await _press(I18n.t("ui.dprof.tab." + tab))
		await _wait(0.1)
	Router.back()
	if Router.current() != "dragons":
		_fail("Back did not return to the dragon list")
	Router.back()


## Trận đầu đã thành kỷ niệm; thêm vài mốc ở phía máy khách chỉ để xem hộp lúc đầy.
func _memories(dragon: DragonState) -> void:
	var state: IslandState = Session.state
	if state.battles_won.get(dragon.id, 0) < 1 or not state.memories.any(func(moment: DragonMoment) -> bool: return moment.dragon_id == dragon.id and moment.kind == "wins"):
		_fail("The first win was not remembered")
	await _press(I18n.t("ui.dprof.more"))
	await _wait(0.2)
	await _press_dialog(I18n.t("ui.memory.open"))
	await _wait(0.3)
	await _shot("memories")
	var kept: Array[DragonMoment] = state.memories.duplicate()
	var form: String = Catalog.p1().evolutions[0].id
	for fact: Array in [["grown", "", 0], ["evolved", form, 0], ["level", "", 20], ["wins", "", 100], ["child", "DRG_002", 0]]:
		var moment: DragonMoment = DragonMoment.new()
		moment.at = Session.server_now()
		moment.dragon_id = dragon.id
		moment.kind = fact[0]
		moment.subject = fact[1]
		moment.count = fact[2]
		state.memories.append(moment)
	var won: int = state.battles_won[dragon.id]
	state.battles_won[dragon.id] = 120
	(_find(func(node: Node) -> bool: return node is DragonScreen) as DragonScreen).render()
	await _wait(0.2)
	await _shot("memories_full")
	state.memories = kept
	state.battles_won[dragon.id] = won


## Mở hồ sơ rồng lần đầu thì nghe về cấp, một lần duy nhất, và chạm ra ngoài là đóng.
func _concepts() -> void:
	ConceptTip.left = ConceptTip.PER_SESSION
	var tip: ConceptTip = _find(func(node: Node) -> bool: return node is ConceptTip)
	var id: String = Session.state.dragons[0].id
	Router.open("dragon", {"id": id})
	await _until(func() -> bool: return tip.visible, "Nobody explains the level", 5)
	await _wait(0.4)
	await _shot("concept_level")
	var window: GameWindow = tip._screen
	var bar: Rect2 = window.title_room()
	var told: Rect2 = tip.get_global_rect()
	if told.intersects(window._close.get_global_rect()) or (not Settings.is_large_text() and told.end.y > bar.end.y + 16.0):
		_fail("The explanation covers the window: %s over %s" % [told, bar])
	# Khoảng trống dưới chân dung: không có nút nào ở đó.
	await _tap(Vector2(130, tip.get_viewport_rect().size.y - 60))
	if tip.visible or Router.current() != "dragon":
		_fail("Tapping elsewhere did not just close the explanation")
	await _press(I18n.t("ui.dprof.tab.skills"))
	await _until(func() -> bool: return tip.visible and tip._context.ends_with("skills"), "Nobody explains skills", 5)
	await _wait(0.4)
	await _shot("concept_skill")
	await _press(I18n.t("ui.concept.close"))
	if tip.visible:
		_fail("The explanation stayed after closing it")
	Router.clear()
	Router.open("pve_prep")
	await _wait(1.2)
	if tip.visible or ConceptTip.left != 0:
		_fail("Two explanations are enough for one session")
	ConceptTip.left = 1
	Router.clear()
	Router.open("dragon", {"id": id, "tab": "skills"})
	await _wait(1.2)
	if tip.visible:
		_fail("The same thing was explained twice")
	ConceptTip.left = 0
	Router.clear()
	await _wait(0.3)
	var sky: DayLight = _find(func(node: Node) -> bool: return node is DayLight)
	# Con rồng phải thức và ở trong khung hình thì mới diễn.
	var view: DragonView = _find(func(node: Node) -> bool: return node is DragonView)
	var eye: IslandCamera = _find(func(node: Node) -> bool: return node is IslandCamera)
	eye.focus_on(view.position)
	await _wait(0.6)
	view._model.rest = &"idle"
	# Hết giờ nghỉ đúng lúc này thì rồng có thể đi ngủ và không ngáp nữa.
	view._rest.stop()
	# Đang nhảy mừng hay ăn dở thì rồng làm xong mới nhận cử chỉ đổi buổi.
	await _until(func() -> bool: return not view._model._is_acting(), "The dragon never finishes its gesture", 10)
	HerdHours.spread = 0.1
	DayLight.fixed = 80 * 60
	sky.refresh()
	await _wait(0.6)
	if view._model._player.current_animation != "yawn":
		_fail("Nobody yawns at dusk")
	HerdHours.spread = HerdHours.SPREAD
	DayLight.fixed = 95 * 60
	sky.refresh()
	await _wait(0.3)
	await _shot("night")
	if not sky._pools.visible or sky._sun.light_color.get_luminance() > 0.7:
		_fail("The island stays bright at night")
	DayLight.fixed = 0
	sky.refresh()
	await _show_needs(view)


## Rồng đói thì xin ăn, vừa ăn xong thì vui một lúc.
func _show_needs(view: DragonView) -> void:
	var needs: HerdNeeds = _find(func(node: Node) -> bool: return node is HerdNeeds)
	var dragon: DragonState = Session.state.dragon(view.dragon_id)
	var satiety: int = dragon.satiety
	var eye: IslandCamera = _find(func(node: Node) -> bool: return node is IslandCamera)
	for other: DragonState in Session.state.dragons:
		needs._shown_at[other.id] = Time.get_ticks_msec()
	for step: Array in [["beg_food", 15], ["happy", 90]]:
		needs._fed_at[dragon.id] = Time.get_ticks_msec()
		var shown: bool = false
		# Con rồng có thể đang dạo ra khỏi khung hình: đi theo nó tới lúc nó đứng lại.
		for i: int in 40:
			eye.focus_on(view.position)
			await _wait(0.6)
			# Đảo mới từ máy chủ có thể tới giữa chừng và thay con rồng bằng bản có độ no thật.
			dragon = Session.state.dragon(view.dragon_id)
			dragon.satiety = step[1]
			needs._shown_at.erase(dragon.id)
			needs.tell()
			shown = needs._shown_at.has(dragon.id) and view._model._player.current_animation == step[0]
			if shown:
				break
		if not shown:
			_fail("A dragon in that mood should show %s" % step[0])
	dragon.satiety = satiety


func _build() -> void:
	Router.open("build")
	await _wait(0.2)
	await _press(I18n.t("ui.catalog.build"))
	await _wait(0.8)
	await _shot("placing")
	var before: int = Session.state.buildings.size()
	await _press(I18n.t("ui.catalog.build"))
	await _until(func() -> bool: return Session.state.buildings.size() > before, "Nothing was built")
	if _failed:
		return
	var id: String = Session.state.buildings[-1].id
	var view: BuildingView = _find(func(node: Node) -> bool: return node is BuildingView and (node as BuildingView).building_id == id)
	await _wait(IslandFx.LAND_TIME / 3)
	if is_equal_approx((view.get_child(0) as Node3D).scale.y, 1.0):
		_fail("The new building did not land")
	await _shot("landing")
	await _wait(0.8)
	if not is_equal_approx((view.get_child(0) as Node3D).scale.y, 1.0):
		_fail("The new building stayed squashed")
	await _shot("built")


## Đảo đã qua hướng dẫn và rồng đã lớn: thắng ải 1 qua giao diện, rồi đánh nhanh và xem lại từ lịch sử.
func _pve() -> void:
	Settings.battle_speed = 1
	await _leader()
	await _todo()
	await _story()
	await _journey()
	Router.open("pve")
	await _wait(0.4)
	await _shot("pve_map")
	var map: PveScreen = _find(func(node: Node) -> bool: return node is PveScreen)
	if not Settings.is_large_text() and map._info.size.y > (map._info.get_parent_control() as Control).size.y + 1.0:
		_fail("The stage card cuts off its rewards")
	await _press(I18n.t("ui.pve.prepare"))
	await _wait(0.4)
	await _shot("pve_prep")
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.prep.fight"))
	await _until(func() -> bool: return Router.current() == "battle", "The battle did not open")
	DayLight.fixed = 95 * 60
	var sky: DayLight = _find(func(node: Node) -> bool: return node is DayLight)
	sky.refresh()
	if sky._pools.visible or sky._sun.light_color.get_luminance() < 0.8:
		_fail("Battles should be fought by daylight")
	DayLight.fixed = 0
	await _wait(1.6)
	await _shot("pve_battle")
	await _press(I18n.t("ui.replay.skip"))
	await _wait(0.4)
	await _shot("pve_result")
	if not Session.state.pve.first_wins.has("PVE_001") or Session.state.balance("gold") <= gold:
		_fail("The first win was not recorded with its reward")
	await _press(I18n.t("ui.result.next"))
	await _wait(0.4)
	await _shot("pve_next")
	if Router.current() != "pve_prep" or Router.depth() != 2:
		_fail("The next stage did not open")
	Router.back()
	await _wait(0.2)
	await _press("1")
	await _wait(0.3)
	await _shot("pve_map_won")
	await _press(I18n.t("ui.pve.quick"))
	await _until(func() -> bool: return Router.current() == "battle", "Quick fight did not start")
	# Lần này xem hết trận ở tốc độ nhanh nhất thay vì bỏ qua.
	while Settings.battle_speed < 4:
		await _press_named("%d×" % Settings.battle_speed)
	await _wait(0.3)
	await _shot("pve_fast")
	await _until(func() -> bool: return _find(_is_button.bind(I18n.t("ui.result.home"))) != null, "The replay did not reach its result")
	await _wait(0.3)
	await _shot("pve_repeat")
	await _press(I18n.t("ui.result.home"))
	await _wait(0.3)
	await _shot("pve_home")
	# Hồ sơ ghi đúng máu tối đa mà con rồng vừa mang vào trận.
	var fighter: DragonState = Session.state.dragon(Session.state.pve.last_lineup[0])
	if fighter.stats == null or fighter.stats.hp <= 0:
		_fail("A fighting dragon shows no battle stats")
		return
	Router.open("dragon", {"id": fighter.id})
	await _wait(0.4)
	await _shot("pve_profile")
	await _memories(fighter)
	Router.clear()
	await _wait(0.2)
	if Router.depth() != 0 or not get_viewport().get_camera_3d() is IslandCamera:
		_fail("Going home did not return to the island")
	Router.open("pve_history")
	await _wait(0.3)
	await _shot("pve_history")
	if Session.state.pve.history.size() != 2:
		_fail("History should hold two battles, got %d" % Session.state.pve.history.size())
	var sequence: int = Session._sequence
	await _press(I18n.t("ui.replay.again"))
	await _wait(0.3)
	Router.back()
	await _wait(0.2)
	await _press(I18n.t("ui.btn.close"))
	if Router.current() != "pve_history" or Session._sequence != sequence:
		_fail("Watching a saved battle must change nothing")
	Router.clear()
	await _wait(0.3)
	var watched: int = BattleWatch._seen
	if watched == 0 or BattleWatch.pending(Session.state, Session.server_now()) != null:
		_fail("A battle that was watched is offered again")
	# Như thể ứng dụng bị tắt giữa trận gần nhất.
	BattleWatch._seen = watched - 1
	Router.open("quests")
	await _wait(0.4)
	await _shot("battle_left")
	await _press(I18n.t("ui.todo.watch"))
	await _wait(0.3)
	if Router.current() != "battle":
		_fail("The to-do list did not open the battle")
	Router.back()
	await _wait(0.4)
	await _shot("battle_left_result")
	await _press(I18n.t("ui.btn.close"))
	await _wait(0.3)
	if BattleWatch._seen != watched:
		_fail("The battle still counts as not watched")
	Router.clear()


## Chạm ảnh thủ lĩnh trên đảo phải mở hồ sơ và tiến độ thành tựu.
func _leader() -> void:
	await _press_named(I18n.t("ui.leader.title"))
	await _wait(0.3)
	if Router.current() != "leader":
		_fail("Tapping the portrait did not open the leader profile")
	await _shot("screen_leader_profile")
	await _press(I18n.t("ui.leader.view_public"))
	await _wait(0.3)
	await _shot("leader_public")
	await _press(I18n.t("ui.leader.view_self"))
	await _press(I18n.t("ui.bag.src.achievement"))
	await _wait(0.2)
	await _shot("achievements")
	Router.back()
	await _wait(0.2)


## Đảo vắng chủ ba ngày: kho đầy và rồng đói phải xử lý xong ngay trong danh sách, mỗi việc một chạm.
## Từ nhiệm vụ chính sang mốc Nhà chính kế tiếp, rồi tới đúng Nhà chính trên đảo.
func _progress() -> void:
	await _press(I18n.t("ui.progress.open"))
	await _wait(0.2)
	await _shot("screen_progress")
	if Router.current() != "progress":
		_fail("The next milestone did not open")
		return
	await _press(I18n.t("ui.progress.go_hq"))
	await _wait(0.6)
	await _shot("progress_hq")
	if not Router.current().is_empty():
		_fail("Going to the Main Hall left a window open")
	(_find(func(node: Node) -> bool: return node is BottomCard) as BottomCard).close()
	Router.open("quests")
	await _wait(0.1)


func _todo() -> void:
	await _shot("todo_island")
	await _welcome()
	Router.open("quests")
	await _wait(0.3)
	await _shot("todo")
	await _press(I18n.t("ui.todo.harvest_all"))
	await _until(func() -> bool: return _todo_item(TodoRules.Kind.HARVEST) == null, "Harvesting from the list did nothing")
	if _todo_item(TodoRules.Kind.FEED) != null:
		await _wait(0.2)
		await _press(I18n.t("ui.todo.feed_all"))
		await _until(func() -> bool: return _todo_item(TodoRules.Kind.FEED) == null, "Feeding from the list did nothing")
	await _wait(0.2)
	var quests: QuestScreen = _find(func(node: Node) -> bool: return node is QuestScreen)
	quests._select("main")
	await _wait(0.2)
	await _shot("todo_quests")
	var ready: int = QuestRules.claimable("main", Session.state).size()
	await _press(I18n.t("ui.quest.claim_all", {"n": str(ready)}))
	await _until(func() -> bool: return QuestRules.claimable("main", Session.state).is_empty(), "Claim all left rewards behind")
	await _wait(0.2)
	await _shot("todo_claimed")
	# Phần còn lại nhận thẳng ở "Việc cần làm", không vào từng tab.
	quests._select(QuestScreen.TODO)
	await _wait(0.2)
	await _press(I18n.t("ui.quest.claim" if QuestRules.claimable_count(Session.state) == 1 else "ui.mail.claim_all"))
	await _until(func() -> bool: return QuestRules.claimable_count(Session.state) == 0, "The to-do list left rewards behind")
	quests._select("daily")
	await _until(func() -> bool: return not QuestRules.claimed("daily", Session.state).is_empty(), "The daily reward was not claimed")
	await _wait(0.2)
	await _shot("todo_daily")
	quests._select("main")
	await _wait(0.2)
	await _press(I18n.t("ui.quest.go"))
	await _wait(0.8)
	await _shot("todo_go")
	Router.clear()
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	card.close()
	await _wait(0.2)


## Thu hoạch lúc nãy đã đủ nhiệm vụ cốt truyện đầu: nhận, nghe hết lời kết rồi sang nhiệm vụ sau.
func _story() -> void:
	await _meet_guest()
	Router.open("quests")
	await _wait(0.3)
	await _press("%s (1)" % I18n.t("ui.quest.tab.story"))
	await _wait(0.3)
	await _shot("story")
	await _press(I18n.t("ui.quest.claim"))
	await _until(func() -> bool: return Session.state.quests.claimed.has("STQ_001"), "The first story quest was not claimed")
	await _wait(0.2)
	await _shot("story_told")
	var screen: StoryScreen = _find(func(node: Node) -> bool: return node is StoryScreen)
	while screen._quest == "STQ_001":
		if screen._lines[screen._at].by_dragon:
			await _shot("story_dragon")
		await _press(I18n.t("ui.story.next"))
		await _wait(0.1)
	await _shot("story_next")
	await _press_named(I18n.name_of(StoryCatalog.load_once().chapters[4].name))
	await _wait(0.2)
	await _shot("story_last")
	Router.clear()
	await _wait(0.2)


## Bà Mây đứng trước Nhà chính với dấu chấm than vì có thưởng chờ; chạm vào thì mở Hành trình đảo.
func _meet_guest() -> void:
	Router.clear()
	await _wait(0.3)
	var guest: StoryGuest = _find(func(node: Node) -> bool: return node is StoryGuest)
	if guest.person == null or guest._mark == null:
		_fail("Nobody waits by the Main Hall with the story reward")
		return
	var camera: IslandCamera = _find(func(node: Node) -> bool: return node is IslandCamera)
	camera.focus_on(guest.person.position, IslandCamera.NEAR_DISTANCE)
	await _wait(0.9)
	guest._speak()
	await _wait(1.2)
	await _shot("guest_talks")
	await _tap(camera.unproject_position(guest.person.position + Vector3(0, 1.0, 0)))
	await _until(func() -> bool: return Router.is_open("story"), "Tapping the story character did not open the story")
	await _wait(0.3)
	Router.clear()
	camera.focus_on(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
	await _wait(0.5)
	await _shot("guest_island")


## Hành trình đầu tiên: thu hoạch đã xong bước một; lát đường rồi dọn cây đổ, thưởng về sau 30 giây.
func _journey() -> void:
	var step: Catalog.JourneyStep = JourneyRules.current(Session.state)
	if step.event != JourneyRules.STARTER_PATH:
		_fail("The journey should be at its second goal, not " + step.event)
		return
	Router.open("quests")
	await _wait(0.3)
	await _shot("journey_road")
	await _press(I18n.t("ui.journey.pave"))
	await _until(func() -> bool: return JourneyRules.road_cells(Session.state).size() == 5, "The road was not paved")
	var tree: Vector2i = JourneyRules.tree_cell(Session.state)
	var farm: Catalog.Building = Catalog.p1().building(IslandState.FARM)
	if BuildRules.can_place(farm, tree, Session.state) or BuildRules.can_place(farm, JourneyRules.road_cells(Session.state)[0], Session.state):
		_fail("Nothing can be built on the road or the fallen tree")
	Router.clear()
	get_viewport().get_camera_3d().call("focus_on", Vector3(tree.x - 2, 0, -tree.y), 26.0)
	await _wait(1.0)
	await _shot("journey_tree")
	Router.open("quests")
	await _wait(0.3)
	var wood: int = Session.state.balance("wood")
	await _press(I18n.t("ui.journey.clear"))
	await _until(func() -> bool: return JourneyRules.clearing_until(Session.state) > 0, "Nobody is clearing the tree")
	await _wait(0.3)
	await _shot("journey_clearing")
	await _wait(31.0)
	await _until(func() -> bool: return Session.state.account.tutorial_flags.has(JourneyRules.STARTER_PATH), "The tree is still there")
	if Session.state.balance("wood") != wood + 200:
		_fail("The tree and the goal should give 200 wood")
	await _wait(0.3)
	await _shot("journey_next")
	Router.clear()
	await _until(func() -> bool: return Session.state.wild.size() == 13, "Bushes and rocks should appear after the lesson")
	await _wait(0.6)
	await _shot("journey_done")
	await _clear_obstacles()


## Chạm một bụi rậm rồi dọn: tốn vàng, 30 giây sau có thức ăn và ô đất trống lại.
func _clear_obstacles() -> void:
	var camera: IslandCamera = get_viewport().get_camera_3d()
	camera.focus_on(Vector3(32, 0, -32), 60.0)
	await _wait(0.8)
	await _shot("wild_island")
	var bush: ObstacleState = Session.state.wild.values().filter(func(o: ObstacleState) -> bool: return o.type_id == "OBS_001")[0]
	var middle: Vector3 = Vector3(bush.cell.x + 0.5, 0.2, -(bush.cell.y + 0.5))
	camera.focus_on(middle, 26.0)
	await _wait(0.8)
	await _tap(camera.unproject_position(middle))
	await _wait(0.4)
	await _shot("wild_card")
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.journey.clear"))
	await _until(func() -> bool: return Session.state.wild[bush.id].clear_at > 0, "Nobody clears the bush")
	if Session.state.balance("gold") != gold - 50:
		_fail("Clearing a bush costs 50 gold")
	await _wait(0.4)
	await _shot("wild_clearing")
	var food: int = Session.state.balance("food")
	await _until(func() -> bool: return not Session.state.wild.has(bush.id), "The bush is still there", 40)
	if Session.state.balance("food") != food + 80:
		_fail("The bush should give 80 food")
	await _wait(0.4)
	await _shot("wild_cleared")
	await _roads()
	await _decorate()


## Mua hai món liền nhau, dời một món, cất rồi đặt lại miễn phí.
func _decorate() -> void:
	Router.open("build")
	await _wait(0.4)
	await _press(I18n.t("ui.catalog.tab.decor"))
	await _wait(0.6)
	await _shot("decor_shop")
	var gold: int = Session.state.balance("gold")
	await _press_named(DecorRules.name_of("DEC_004"))
	await _wait(0.6)
	await _shot("decor_place")
	await _press(I18n.t("ui.decor.buy"))
	await _until(func() -> bool: return Session.state.decor.size() == 1, "The statue was not placed")
	await _wait(0.3)
	await _press(I18n.t("ui.decor.buy"))
	await _until(func() -> bool: return Session.state.decor.size() == 2, "The second statue was not placed")
	if Session.state.balance("gold") != gold - 100:
		_fail("Two statues cost 100 gold")
	await _wait(0.4)
	await _shot("decor_again")
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.4)
	var item: Decoration = Session.state.decor.values()[0]
	var camera: IslandCamera = get_viewport().get_camera_3d()
	camera.focus_on(DecorView.middle(item.cell, 2), 34.0)
	await _wait(0.8)
	await _tap(camera.unproject_position(DecorView.middle(item.cell, 2) + Vector3(0, 0.5, 0)))
	await _wait(0.4)
	await _shot("decor_card")
	await _press(I18n.t("ui.godot.move"))
	await _wait(0.6)
	var old: Vector2i = item.cell
	# Chữ lớn thì thẻ dưới cao hơn, nên chọn phía còn thấy được trên màn.
	var goal: Vector2i = old
	for way: Vector2i in [Vector2i(-3, 0), Vector2i(0, -3), Vector2i(3, 0), Vector2i(0, 3)]:
		goal = BuildRules.nearest_free(2, old + way, Session.state)
		if goal != old and camera.unproject_position(DecorView.middle(goal, 2)).y < get_viewport().get_visible_rect().size.y * 0.5:
			break
	await _tap(camera.unproject_position(DecorView.middle(goal, 2) + Vector3(0.1, 0, -0.1)))
	await _wait(0.3)
	await _press(I18n.t("ui.place.turn"))
	await _press(I18n.t("ui.place.turn"))
	await _wait(0.2)
	await _shot("decor_move")
	await _press(I18n.t("ui.place.confirm"))
	await _until(func() -> bool: return Session.state.decor[item.id].cell != old, "The statue did not move")
	if Session.state.decor[item.id].turn != 180:
		_fail("The statue did not turn")
	await _wait(0.4)
	camera.focus_on(DecorView.middle(Session.state.decor[item.id].cell, 2), 34.0)
	await _wait(0.8)
	await _tap(camera.unproject_position(DecorView.middle(Session.state.decor[item.id].cell, 2) + Vector3(0, 0.5, 0)))
	await _wait(0.4)
	await _press(I18n.t("ui.decor.store"))
	await _until(func() -> bool: return Session.state.decor.size() == 1, "The statue was not put away")
	await _wait(0.4)
	Router.open("build")
	await _wait(0.4)
	await _press(I18n.t("ui.catalog.tab.decor"))
	await _wait(0.4)
	await _press_named(DecorRules.name_of("DEC_004"))
	await _wait(0.4)
	await _shot("decor_kept")
	await _press(I18n.t("ui.decor.place"))
	await _until(func() -> bool: return Session.state.decor.size() == 2, "The kept statue was not placed")
	if Session.state.balance("gold") != gold - 100:
		_fail("A kept statue should be free")
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.4)


## Vẽ bốn ô đường bằng một nét kéo, lát, gỡ một ô rồi lát lại miễn phí.
func _roads() -> void:
	var start: Vector2i = Vector2i(-1, -1)
	for y: int in range(24, 40):
		for x: int in range(24, 38):
			var row: Array[Vector2i] = [Vector2i(x, y), Vector2i(x + 1, y), Vector2i(x + 2, y), Vector2i(x + 3, y)]
			if start.x < 0 and row.all(RoadRules.can_lay.bind(Session.state)):
				start = row[0]
	Router.open("build")
	await _wait(0.4)
	await _shot("road_card")
	await _press(I18n.t("ui.road.lay"))
	await _wait(0.4)
	await _shot("road_empty")
	var camera: IslandCamera = get_viewport().get_camera_3d()
	camera.focus_on(RoadView.middle(start + Vector2i(2, -2)), 34.0)
	await _wait(0.8)
	var at: Vector2 = camera.unproject_position(RoadView.middle(start))
	await _drag(at, camera.unproject_position(RoadView.middle(start + Vector2i(3, 0))))
	await _wait(0.3)
	await _shot("road_drawn")
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.journey.pave"))
	await _until(func() -> bool: return Session.state.roads.size() == 9, "The road was not laid")
	if Session.state.balance("gold") != gold - 40:
		_fail("Four new tiles cost 40 gold")
	await _wait(0.3)
	await _shot("road_laid")
	await _press(I18n.t("ui.road.lift"))
	await _wait(0.2)
	await _tap(at)
	await _wait(0.3)
	await _shot("road_lift")
	await _press(I18n.t("ui.road.lift_now"))
	await _until(func() -> bool: return Session.state.roads_kept == 1, "The tile was not removed")
	await _wait(0.2)
	await _press(I18n.t("ui.road.lay"))
	await _wait(0.2)
	await _tap(at)
	await _wait(0.2)
	await _shot("road_again")
	await _press(I18n.t("ui.journey.pave"))
	await _until(func() -> bool: return Session.state.roads.size() == 9, "The kept tile was not laid again")
	if Session.state.balance("gold") != gold - 40:
		_fail("A kept tile should be free")
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.4)


## Giả như máy này mở đảo lần cuối tám ngày trước, nên có cả dòng sự kiện tuần, rồi đóng hộp chào và xem số tài nguyên.
func _welcome() -> void:
	var island: IslandScene = _find(func(node: Node) -> bool: return node is IslandScene)
	VisitLog.write(Session.state, Session.server_now() - 8 * 86400)
	island._last_visit = VisitLog.read(Session.state.account.uid)
	island._welcome()
	await _wait(0.4)
	await _shot("welcome")
	if Router.current() != "welcome" or _find(_is_button.bind(I18n.t("ui.todo.harvest_all"))) == null:
		_fail("Coming back after eight days should offer to harvest")
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.2)
	await _press_named(I18n.t("ui.ledger.title"))
	await _wait(0.4)
	await _shot("ledger")
	if Router.current() != "ledger":
		_fail("Tapping the resources did not open them")
	Router.clear()
	await _wait(0.2)


static func _todo_item(kind: TodoRules.Kind) -> TodoRules.Item:
	for item: TodoRules.Item in TodoRules.items(Session.state, Session.server_now()):
		if item.kind == kind:
			return item
	return null


## Nâng nông trại và tổ cho hết thợ, xếp trại gỗ, bỏ ra và nhận lại đủ,
## rồi xếp lại và bấm Xong ngay: thợ vừa rảnh phải tự làm việc đang chờ.
func _build_queue() -> void:
	var farm: BuildingState = Session.state.building_of_type("BLD_004")
	var last: BuildingState = Session.state.building_of_type("BLD_005")
	# Nông trại đang đầy: cú chạm đầu là thu hoạch, cú sau mới mở thẻ.
	await _tap_view("BLD_004")
	await _wait(0.3)
	await _shot("harvest_flight")
	await _wait(0.7)
	await _tap_view("BLD_004")
	await _wait(0.3)
	await _press(I18n.t("ui.btn.upgrade"))
	await _until(func() -> bool: return Session.state.construction_job(farm.id) != null, "The farm upgrade did not start")
	await _wait(0.3)
	await _shot("finish_card")
	if _find(_is_button.bind(I18n.t("ui.spec.finish"))) == null:
		_fail("An upgrade this short should end for free")
	for building: BuildingState in Session.state.buildings:
		if Session.state.free_builders() > 0 and building.id != last.id and BuildRules.upgrade_error(building, Session.state).is_empty():
			Session.send(BuildRules.UPGRADE, building.id, "")
			await _until(func() -> bool: return not Session.is_busy(), "Upgrade was not answered")
	if Session.state.free_builders() > 0:
		_fail("Some builder is still free")
	# Thẻ của nông trại có thể che mỏ vàng.
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.4)
	await _tap_view("BLD_005")
	await _wait(1.0)
	if _find(_is_button.bind(I18n.t("ui.queue.add"))) == null:
		await _tap_view("BLD_005")
		await _wait(0.4)
	await _shot("queue_card")
	var before: int = Session.state.balance("gold")
	await _press(I18n.t("ui.queue.add"))
	await _until(func() -> bool: return Session.state.build_orders.size() == 1, "Nothing was queued")
	if Session.state.balance("gold") >= before:
		_fail("A queued level should set its price aside")
	await _press_named(I18n.t("ui.queue.title"))
	await _wait(0.4)
	await _shot("queue_list")
	if Session.state.build_orders[0].building_id != last.id or BuildRules.queue_level(farm, Session.state) != farm.level + 2:
		_fail("The queue holds the wrong level")
	var ends: Array = Session.state.jobs.filter(func(job: JobState) -> bool: return job.is_construction()).map(func(job: JobState) -> int: return job.end_at)
	if BuildRules.queue_starts(Session.state, Session.server_now()) != ([ends.min()] as Array[int]):
		_fail("A queued level should start when the first builder is done")
	await _press_named(I18n.t("ui.queue.remove"))
	await _until(func() -> bool: return Session.state.build_orders.is_empty() and Session.state.balance("gold") >= before, "Removing did not pay back in full")
	await _queue_new_building()
	Session.send(BuildRules.QUEUE, last.id, "")
	await _until(func() -> bool: return Session.state.build_orders.size() == 1, "Nothing was queued again")
	await _wait(0.2)
	await _press(I18n.t("ui.spec.finish"))
	await _until(func() -> bool: return Session.state.construction_job(last.id) != null and Session.state.build_orders.is_empty(), "The freed builder did not take the queued level")
	await _wait(0.3)
	await _shot("queue_taken")
	Router.clear()
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.4)
	await _shot("built_mark")
	var view: BuildingView = _find(func(node: Node) -> bool: return node is BuildingView and (node as BuildingView).building_id == farm.id)
	if view._done == null:
		_fail("A building that just finished should carry its mark")
	(_find(func(node: Node) -> bool: return node is IslandScene) as IslandScene)._go_to_building(farm.id)
	await _wait(0.6)
	await _shot("built_seen")
	if view._done != null:
		_fail("The mark should go once the card was opened")
	Router.clear()


## Hết thợ vẫn chọn được chỗ cho công trình mới; bỏ khỏi hàng thì đất trống lại.
func _queue_new_building() -> void:
	var before: int = Session.state.buildings.size()
	Router.clear()
	await _wait(0.3)
	Router.open("build")
	await _wait(0.4)
	await _shot("queue_new_catalog")
	await _press(I18n.t("ui.queue.add"))
	await _wait(0.4)
	await _press(I18n.t("ui.catalog.build"))
	await _until(func() -> bool: return Session.state.build_orders.size() == 1, "No new building was queued")
	await _wait(0.5)
	await _shot("queue_new_waits")
	if Session.state.buildings.size() != before + 1 or not BuildRules.is_waiting_new(Session.state.buildings[-1], Session.state):
		_fail("A queued building should hold its ground")
	await _press_named(I18n.t("ui.queue.title"))
	await _wait(0.4)
	await _shot("queue_new_list")
	await _press_named(I18n.t("ui.queue.remove"))
	await _until(func() -> bool: return Session.state.buildings.size() == before, "The ground is still taken")


## Đảo Nhà chính 5 đã nghiên cứu xong: chọn, đổi rồi hủy đổi chuyên môn của nông trại bằng cú chạm.
## Đảo đã xây nhiều năm chưa ai nhận thưởng: Việc cần làm dẫn tới thành tựu, nhận một chạm rồi đeo và cất danh hiệu.
func _claim_titles() -> void:
	var item: TodoRules.Item = _todo_item(TodoRules.Kind.ACHIEVEMENT)
	if item == null:
		_fail("No achievement is waiting on an old island")
		return
	Router.open("leader", {"tab": "achievements"})
	await _wait(0.3)
	await _shot("titles_ready")
	while AchievementRules.waiting_count(Session.state) > 0 and not _failed:
		var before: int = Session.state.account.titles_owned.size()
		await _press(I18n.t("ui.quest.claim"))
		await _until(func() -> bool: return Session.state.account.titles_owned.size() > before, "A milestone was not claimed")
		await _wait(0.3)
	await _shot("titles_claimed")
	# Danh hiệu vừa nhận được đếm trên tab và có nhãn Mới; rời trang thì hết.
	await _press("%s (%d)" % [I18n.t("ui.leader.tab.titles"), AchievementRules.new_titles(Session.state).size()])
	await _wait(0.3)
	var best: String = AchievementRules.titles(Session.state)[0]
	await _press_named("%s, %s" % [AchievementRules.title_of(best), I18n.t("ui.bag.new")])
	await _until(func() -> bool: return Session.state.account.equipped_title == best, "The title was not worn")
	await _wait(0.3)
	await _shot("titles_worn")
	await _press(I18n.t("ui.leader.tab.profile"))
	await _wait(0.3)
	await _shot("titles_profile")
	await _press(I18n.t("ui.leader.tab.titles"))
	await _wait(0.3)
	await _press_named(AchievementRules.title_of(best))
	await _until(func() -> bool: return Session.state.account.equipped_title.is_empty(), "The title was not hidden")
	Router.clear()
	await _wait(0.4)


func _specialize() -> void:
	await _wait(1.0)
	Router.clear()
	await _wait(0.3)
	if Session.state.research.level_of("TEC_014") == 0:
		_fail("The island is not ready: hall %d, %s" % [Session.state.account.hq_level, Session.state.balances])
		return
	await _claim_titles()
	var farm: BuildingState = Session.state.building_of_type("BLD_004")
	var rate: int = farm.rate_per_hour_milli
	await _tap_view("BLD_004")
	await _wait(1.0)
	await _tap_view("BLD_004")
	await _wait(0.4)
	await _shot("spec_card")
	await _press(I18n.t("ui.spec.pick"))
	await _wait(0.4)
	await _shot("spec_first")
	await _press(I18n.t("ui.spec.choose", {"name": SpecRules.name_of("BLD_004_output")}))
	await _wait(0.3)
	await _shot("spec_ask")
	await _press_dialog(I18n.t("ui.spec.confirm"))
	await _until(func() -> bool: return SpecRules.current(farm.id, Session.state) == "BLD_004_output", "The first choice did not work at once")
	if Session.state.building(farm.id).rate_per_hour_milli * 105 != rate * 120:
		_fail("15% should add to the 5% of research")
	await _wait(0.3)
	await _shot("spec_used")
	var before: int = Session.state.balance("gold")
	var price: int = SpecRules.price(Session.state.building(farm.id), Session.state)["gold"]
	await _press(I18n.t("ui.spec.change", {"name": SpecRules.name_of("BLD_004_buffer")}))
	await _wait(0.3)
	await _shot("spec_change")
	await _press_dialog(I18n.t("ui.spec.confirm"))
	await _until(func() -> bool: return Session.state.specs[farm.id].next_id == "BLD_004_buffer", "The change did not start")
	var item: BuildingSpec = Session.state.specs[farm.id]
	if Session.state.balance("gold") != before - price or item.end_at - item.start_at != SpecRules.change_seconds(Session.state):
		_fail("The screen promised another price or time than the server took")
	await _wait(0.3)
	await _shot("spec_changing")
	await _press(I18n.t("ui.spec.cancel"))
	await _wait(0.3)
	await _shot("spec_cancel")
	await _press_dialog(I18n.t("ui.spec.cancel"))
	await _until(func() -> bool: return Session.state.specs[farm.id].next_id.is_empty(), "The change was not cancelled")
	if Session.state.balance("gold") != before - price + price / 2:
		_fail("Cancelling should give half back")
	Router.clear()
	await _wait(0.4)
	await _tap_view("BLD_003")
	await _wait(0.4)
	await _shot("spec_nest")
	await _tap_view(IslandState.HQ)
	await _wait(0.4)
	before = Session.state.balance("wood")
	await _shot("hall_card")
	await _press(I18n.t("ui.btn.upgrade"))
	var hall: BuildingState = Session.state.building_of_type(IslandState.HQ)
	await _until(func() -> bool: return Session.state.construction_job(hall.id) != null, "The main hall upgrade did not start")
	var spent: int = before - Session.state.balance("wood")
	await _wait(0.3)
	await _shot("cancel_card")
	await _press(I18n.t("ui.bld.cancel"))
	await _wait(0.4)
	await _shot("cancel_ask")
	await _press(I18n.t("ui.bld.cancel.confirm"))
	await _until(func() -> bool: return Session.state.construction_job(hall.id) == null, "The upgrade was not cancelled")
	if spent <= 0 or Session.state.balance("wood") != before - spent + spent / 2:
		_fail("Cancelling an upgrade should give half back")
	await _wait(0.3)
	await _move_farm(farm)
	await _help_farm(farm)
	await _help_builders()
	await _level_up()
	await _meet_leader()
	if _failed:
		return
	await _say_goodbye()
	await _teach()
	await _auto_feed()
	await _expand()
	await _study()
	await _evolve()
	await _try_team()
	Session.send(ResearchRules.START, "", "slot=0&tech=TEC_018&level=1")
	await _until(func() -> bool: return not ResearchRules.slots(Session.state)[0].is_idle(), "Research did not start")
	before = Session.state.balance("gold")
	Router.open("research")
	await _wait(0.4)
	await _press(I18n.t("ui.btn.cancel"))
	await _wait(0.3)
	await _shot("research_cancel")
	await _press_dialog(I18n.t("ui.research.cancel_confirm"))
	await _until(func() -> bool: return ResearchRules.slots(Session.state)[0].is_idle(), "The research was not cancelled")
	if Session.state.balance("gold") != before + ResearchCatalog.p2().tech("TEC_018").levels[0].cost["gold"] / 2:
		_fail("Cancelling should give half back")
	Router.clear()
	await _refunds()


## Đảo Nhà chính 3 đã có Học viện: nghiên cứu, đặt trước, bỏ đặt trước và hủy, tất cả bằng cú chạm.
func _research() -> void:
	if _find(func(node: Node) -> bool: return node is WelcomeScreen) != null:
		Router.clear()
	await _wait(1.0)
	Router.clear()
	await _wait(0.3)
	await _shot("academy_island")
	var island: IslandScene = _find(func(node: Node) -> bool: return node is IslandScene)
	var roof: BuildingView = island._buildings[Session.state.building_of_type(ResearchCatalog.ACADEMY).id]
	island._camera.focus_on(roof.position)
	await _wait(0.6)
	if roof.sign_anchor() == Vector3.INF:
		_fail("An idle Academy should show its sign")
	await _shot("academy_sign")
	await _tap(island._camera.unproject_position(roof.sign_anchor()))
	await _until(func() -> bool: return island._card.visible, "Tapping the sign did not open the Academy")
	Router.clear()
	island._card.close()
	if _todo_item(TodoRules.Kind.RESEARCH) == null:
		_fail("An idle Academy should be on the to-do list")
	await _tap_view(ResearchCatalog.ACADEMY)
	await _wait(0.3)
	await _shot("academy_card")
	await _press(I18n.t("ui.research.open"))
	await _wait(0.3)
	await _shot("research_first")
	# Canh tác cấp 1 miễn phí và xong ngay.
	await _press(I18n.t("ui.research.open"))
	await _until(func() -> bool: return Session.state.research.level_of("TEC_001") == 1, "The free first level did not finish")
	# check-live.mjs đặt đồng hồ máy chủ vào Cuối tuần nghiên cứu.
	await _press_named(I18n.t("ui.event.weekend.name"))
	await _wait(0.3)
	await _shot("event_weekend")
	await _press(I18n.t("ui.event.weekend.go"))
	await _wait(0.3)
	if Router.depth() != 1:
		_fail("The event window should lead back to the Academy")
	var purse: Dictionary[String, int] = _empty_purse()
	await _press_named(ResearchRules.name_of("TEC_002"))
	await _wait(0.2)
	await _press(I18n.t("ui.short.open"))
	await _wait(0.2)
	await _shot("research_short")
	await _press_dialog(I18n.t("ui.btn.close"))
	Session.state.balances = purse
	await _press_named(ResearchRules.name_of("TEC_002"))
	await _wait(0.2)
	await _shot("research_node")
	var gold_mining: ResearchCatalog.Tech = ResearchCatalog.p2().tech("TEC_002")
	var wood: int = Session.state.balance("wood")
	var seconds: int = ResearchRules.seconds(gold_mining, 1, Session.state, Session.server_now())
	await _press(I18n.t("ui.research.open"))
	await _wait(0.3)
	await _shot("research_confirm")
	await _press_dialog(I18n.t("ui.research.open"))
	await _until(func() -> bool: return ResearchRules.status(gold_mining, Session.state) == ResearchRules.Status.RUNNING, "Research did not start")
	var slot: ResearchState.Slot = ResearchRules.slots(Session.state)[0]
	if slot.end_at - slot.start_at != seconds or wood - Session.state.balance("wood") != gold_mining.levels[0].cost["wood"]:
		_fail("The screen promised another time or price than the server took")
	await _press_named(ResearchRules.name_of("TEC_001"))
	await _wait(0.2)
	await _shot("research_reserve")
	wood = Session.state.balance("wood")
	await _press(I18n.t("ui.research.queue"))
	await _until(func() -> bool: return ResearchRules.slots(Session.state)[0].queued_id == "TEC_001", "Nothing was reserved")
	if Session.state.balance("wood") != wood:
		_fail("Reserving must not take resources")
	await _wait(0.2)
	await _shot("research_running")
	# Việc đặt trước bị chặn vì thiếu thì chỉ ngay chỗ kiếm (S70 §7).
	var school: ResearchScreen = _find(func(node: Node) -> bool: return node is ResearchScreen)
	var held: ResearchState.Slot = Session.state.research.used_slots[0]
	held.tech_id = ""
	purse = _empty_purse()
	school.render()
	await _wait(0.2)
	await _shot("research_blocked")
	await _press(I18n.t("ui.short.open"))
	await _wait(0.2)
	await _press_dialog(I18n.t("ui.btn.close"))
	held.tech_id = gold_mining.id
	Session.state.balances = purse
	school.render()
	await _wait(0.2)
	await _press(I18n.t("ui.research.unqueue"))
	await _until(func() -> bool: return ResearchRules.slots(Session.state)[0].queued_id.is_empty(), "The reservation stayed")
	for tab: String in ["dragon", "combat", "exploration"]:
		await _press(I18n.t("ui.research.branch." + tab))
		await _wait(0.2)
		await _shot("research_" + tab)
	await _press(I18n.t("ui.research.tab.totals"))
	await _wait(0.2)
	await _shot("research_totals")
	var stat: String = ""
	for tech: ResearchCatalog.Tech in ResearchCatalog.p2().techs:
		if stat.is_empty() and not tech.effects.is_empty() and ResearchRules.total(tech.effects[0].stat, Session.state) > 0 and ResearchRules.next_giving(tech.effects[0].stat, Session.state) != null:
			stat = tech.effects[0].stat
	if not stat.is_empty():
		var wanted: String = ResearchRules.next_giving(stat, Session.state).id
		await _press_named(I18n.t("ui.research.stat." + stat))
		await _wait(0.3)
		var academy: ResearchScreen = _find(func(node: Node) -> bool: return node is ResearchScreen)
		if academy._picked != wanted:
			_fail("A total did not lead to the research that raises it")
		await _shot("research_jump")
	await _press(I18n.t("ui.spec.finish"))
	await _until(func() -> bool: return Session.state.research.level_of("TEC_002") == 1, "A level this short should end for free")
	await _wait(0.3)
	await _shot("research_free")
	Router.clear()
	await _wait(0.8)
	if roof._done == null:
		_fail("A finished research should leave its mark on the Academy")
	await _shot("academy_done")
	await _build_queue()


## Tăng tốc một cấp nghiên cứu ngay từ Học viện, bằng cùng hộp với việc xây.
func _hurry_research() -> void:
	# Cấp ngắn thì được Xong miễn phí nên không cần tăng tốc; chọn cấp lâu nhất làm được.
	var pick: ResearchCatalog.Tech = null
	var longest: int = SpecRules.free_research_seconds(Session.state)
	for tech: ResearchCatalog.Tech in ResearchCatalog.p2().techs:
		var level: int = Session.state.research.level_of(tech.id) + 1
		if ResearchRules.status(tech, Session.state) == ResearchRules.Status.READY and ResearchRules.can_pay(tech, level, Session.state):
			var seconds: int = ResearchRules.seconds(tech, level, Session.state, Session.server_now())
			if seconds > longest:
				longest = seconds
				pick = tech
	if pick == null:
		_fail("The walk needs a research level longer than the free finish")
		return
	Router.open("research", {"tech": pick.id})
	await _wait(0.4)
	await _wait(0.2)
	await _press(I18n.t("ui.research.open"))
	await _wait(0.3)
	await _press_dialog(I18n.t("ui.research.open"))
	await _until(func() -> bool: return ResearchRules.slots(Session.state)[0].tech_id == pick.id, "The next level did not start")
	var job: JobState = BagRules.research_job(ResearchRules.slots(Session.state)[0])
	var item: Catalog.Item = BagRules.best_speedup(job, Session.state, Session.server_now())
	if item == null:
		_fail("The walk needs a speedup in the bag")
		return
	var have: int = Session.state.item_count(item.id)
	await _wait(0.3)
	await _shot("research_hurry")
	await _press_named(I18n.t("ui.bag.tab.speedup"))
	await _wait(0.4)
	await _shot("research_hurry_ask")
	await _press_dialog(I18n.t("ui.bag.use"))
	await _until(func() -> bool:
		var slot: ResearchState.Slot = ResearchRules.slots(Session.state)[0]
		return Session.state.item_count(item.id) < have and slot.end_at < job.end_at, "The speedup did not shorten the research")
	Router.clear()
	await _wait(0.3)
	Router.open("hatch")
	await _wait(0.4)
	await _shot("hatch_locked")
	var opener: ResearchCatalog.Tech = ResearchRules.next_giving("hatch_slots", Session.state)
	await _press_named(I18n.t("ui.hatch.slot_locked", {"tech": ResearchRules.name_of(opener.id)}))
	await _wait(0.4)
	await _shot("hatch_research")
	if Router.current() != "research":
		_fail("A locked nest should lead to its research")


## Dời nông trại hai lần: bỏ giữa chừng thì về chỗ cũ, đặt xuống thì máy chủ giữ chỗ mới.
func _move_farm(farm: BuildingState) -> void:
	var def: Catalog.Building = Catalog.p1().building(farm.type_id)
	var old: Vector2i = Vector2i(farm.x, farm.y)
	var goal: Vector2i = BuildRules.nearest_free(def.footprint, old + Vector2i(5, 3), Session.state)
	for keep: bool in [false, true] as Array[bool]:
		Router.clear()
		await _wait(0.3)
		var middle: Vector3 = Vector3(goal.x + def.footprint / 2.0, 0, -(goal.y + def.footprint / 2.0))
		if not keep:
			await _carry_farm(farm, middle)
		else:
			await _tap_view("BLD_004")
			await _wait(0.4)
			if _find(_is_button.bind(I18n.t("ui.godot.move"))) == null:
				await _tap_view("BLD_004")
				await _wait(0.4)
			await _press(I18n.t("ui.godot.move"))
			await _wait(0.6)
		await _tap(get_viewport().get_camera_3d().unproject_position(middle))
		await _wait(0.3)
		await _press(I18n.t("ui.place.turn"))
		await _wait(0.2)
		await _shot("move_farm")
		await _press(I18n.t("ui.place.confirm" if keep else "ui.btn.cancel"))
		await _wait(0.6)
		var view: BuildingView = _find(func(node: Node) -> bool: return node is BuildingView and (node as BuildingView).type_id == "BLD_004")
		var now: BuildingState = Session.state.building(farm.id)
		if Vector2i(now.x, now.y) == old if keep else Vector2i(now.x, now.y) != old:
			_fail("The farm is at %d, %d" % [now.x, now.y])
		if now.rotation != (90 if keep else 0) or not is_equal_approx(view.facing(), now.rotation):
			_fail("The farm faces %d, drawn %.0f" % [now.rotation, view.facing()])
		if view.position.distance_to(Vector3(now.x + def.footprint / 2.0, 0, -(now.y + def.footprint / 2.0))) > 0.01:
			_fail("The farm is drawn where it does not stand")
	await _shot("moved_farm")


## Giữ nông trại nửa giây rồi kéo: ngang qua Nhà chính thì báo lý do, tới chỗ trống thì đặt được.
func _carry_farm(farm: BuildingState, goal: Vector3) -> void:
	var camera: IslandCamera = get_viewport().get_camera_3d()
	var hall: BuildingState = Session.state.building_of_type(IslandState.HQ)
	# Thẻ dưới cao hơn khi chữ lớn, nên để công trình lên phía trên màn.
	var lower: Vector3 = Vector3(5, 0, 5) if Settings.is_large_text() else Vector3.ZERO
	camera.focus_on(DecorView.middle(Vector2i(farm.x, farm.y), 3) + lower, 70.0)
	await _wait(0.8)
	var from: Vector2 = camera.unproject_position(DecorView.middle(Vector2i(farm.x, farm.y), 3) + Vector3(0, 0.5, 0))
	_touch(0, from, true)
	await _wait(0.7)
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	if not camera.placing:
		_fail("Holding the farm did not lift it")
	for stop: Vector3 in [DecorView.middle(Vector2i(hall.x, hall.y), 4), goal] as Array[Vector3]:
		var to: Vector2 = camera.unproject_position(stop) - IslandCamera.LIFT
		for i: int in 8:
			_move(0, from.lerp(to, i / 8.0), from.lerp(to, (i + 1) / 8.0))
			await get_tree().process_frame
		from = to
		await _wait(0.3)
		await _shot("carry_blocked" if stop != goal else "carry_free")
		if card.blocked.is_empty() != (stop == goal):
			_fail("Wrong reason under the farm: " + card.blocked)
	_touch(0, from, false)
	await _wait(0.2)


## Giao rồng giúp nông trại, xem trong hồ sơ, đặt tên cho nó rồi gọi về.
func _help_farm(farm: BuildingState) -> void:
	var dragon: DragonState = Session.state.dragons[0]
	if dragon.satiety < 100:
		Router.clear()
		await _wait(0.3)
		Session.send("UI_dragon_profile_feed", dragon.id, "")
		await _until(func() -> bool: return Session.state.dragon(dragon.id).satiety == 100, "The dragon was not fed")
		await _until(func() -> bool: return _find(func(node: Node) -> bool: return node.name == "Heart") != null, "The fed dragon showed no heart", 2)
		await _wait(0.35)
		await _shot("fed_heart")
	var plain: int = Session.state.building(farm.id).rate_per_hour_milli
	Session.send(BuildRules.COLLECT, farm.id, "")
	await _wait(0.5)
	Router.clear()
	await _wait(0.3)
	if _find(_is_button.bind(I18n.t("ui.work.assign"))) == null:
		await _tap_view("BLD_004")
		await _wait(0.4)
	await _shot("work_card")
	await _press(I18n.t("ui.work.assign"))
	await _wait(0.4)
	await _shot("work_pick")
	dragon = WorkRules.candidates(farm.id, Session.state)[0]
	var promised: int = WorkRules.rate(farm, WorkRules.bonus(dragon, Session.state), Session.state)
	await _press(I18n.t("ui.work.start"))
	await _until(func() -> bool: return Session.state.work_posts.has(farm.id), "The dragon did not start")
	var made: int = Session.state.building(farm.id).rate_per_hour_milli
	if made <= plain or made / 1000 != promised:
		_fail("The screen promised %d an hour, the server makes %d" % [promised, made / 1000])
	await _wait(0.4)
	await _shot("work_busy")
	Router.clear()
	await _wait(0.4)
	await _tap_view("BLD_004")
	await _wait(0.4)
	await _shot("work_named_card")
	Router.open("dragon", {"id": dragon.id})
	await _wait(0.6)
	await _shot("work_profile")
	await _press(I18n.t("ui.dprof.more"))
	await _wait(0.3)
	await _shot("more")
	await _press(I18n.t("ui.rename.open"))
	await _wait(0.4)
	var field: LineEdit = _find(func(node: Node) -> bool: return node is LineEdit and (node as LineEdit).is_visible_in_tree())
	field.text = "a!"
	field.text_changed.emit(field.text)
	await _wait(0.2)
	await _shot("rename_wrong")
	field.text = "Mây Trắng"
	field.text_changed.emit(field.text)
	await _wait(0.2)
	await _shot("rename")
	await _press(I18n.t("ui.rename.save"))
	await _until(func() -> bool: return Session.state.dragon(dragon.id).nickname == "Mây Trắng", "The name was not saved")
	await _wait(0.4)
	await _press(I18n.t("ui.work.recall"))
	await _until(func() -> bool: return Session.state.work_posts.is_empty() and Session.state.dragon(dragon.id).task == null, "The dragon did not come home")
	if Session.state.building(farm.id).rate_per_hour_milli != plain:
		_fail("The farm should be back at its own rate")
	await _wait(0.3)
	await _shot("work_home")
	await _press(I18n.t("ui.work.assign_job"))
	await _wait(0.4)
	await _shot("job_sites")
	var name: String = I18n.name_of(Catalog.p1().building(farm.type_id).name)
	await _press_far(I18n.t("ui.bld.title", {"name": name, "n": str(farm.level)}))
	await _press(I18n.t("ui.work.start"))
	await _until(func() -> bool: return Session.state.work_posts.has(farm.id) and Session.state.work_posts[farm.id].dragon_id == dragon.id, "The dragon was not sent to the farm")
	await _wait(0.4)
	if Router.is_open("job_sites"):
		_fail("The list of places stayed after the dragon took one")
	Router.clear()
	await _wait(0.3)
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	card.show_dragon(dragon.id)
	await _wait(0.4)
	await _shot("dragon_card_busy")
	await _press(I18n.t("ui.work.recall"))
	await _until(func() -> bool: return _find(_is_button.bind(I18n.t("ui.work.assign_job"))) != null, "The card did not offer a new job")
	# Chọn thẳng trên đảo: công trình nhận được rồng thì sáng lên, chạm là giao.
	await _press(I18n.t("ui.work.assign_job"))
	await _wait(0.8)
	await _shot("send_on_island")
	await _tap_view("BLD_004")
	await _until(func() -> bool: return Session.state.work_posts.has(farm.id) and Session.state.work_posts[farm.id].dragon_id == dragon.id, "Tapping the lit farm did not send the dragon")
	await _wait(0.4)
	if not card.sending.is_empty() or not card.visible:
		_fail("The card should show the dragon at work again")
	await _shot("sent_on_island")
	await _press(I18n.t("ui.work.recall"))
	await _until(func() -> bool: return Session.state.work_posts.is_empty(), "The dragon did not come home again")
	await _wait(0.3)
	await _shot("dragon_card")
	card.close()
	await _until(func() -> bool: return Session.state.dragon(dragon.id).task == null, "The dragon did not come home again")
	Router.clear()
	Session.send(WorkRules.RENAME, dragon.id, "name=" + LONG_NAME)
	await _until(func() -> bool: return Session.state.dragon(dragon.id).nickname.length() == 16, "The long name was not saved")
	Session.send(WorkRules.ASSIGN, dragon.id, WorkRules.payload(farm.id))
	await _until(func() -> bool: return Session.state.work_posts.has(farm.id), "The renamed dragon did not start")
	await _tap_view("BLD_004")
	await _wait(0.4)
	await _shot("work_long_name")
	Session.send(WorkRules.REST, "", WorkRules.payload(farm.id))
	await _until(func() -> bool: return Session.state.work_posts.is_empty(), "The farm did not let the dragon go")
	Router.clear()


## Thả một con rồng: nhả nút sớm thì chưa thả, giữ đủ hai giây mới thả. Rồi chọn con khác làm rồng đại diện.
func _say_goodbye() -> void:
	Router.clear()
	await _wait(0.3)
	var state: IslandState = Session.state
	var free: Array[DragonState] = state.dragons.filter(func(dragon: DragonState) -> bool: return RosterRules.release_block(state, dragon).is_empty())
	if free.is_empty():
		_fail("No dragon can be released")
		return
	var leaving: DragonState = free.back()
	var food: int = state.balance("food") + RosterRules.release_reward(state, leaving)["food"]
	await _open_more(leaving.id)
	await _press(I18n.t("ui.release.open"))
	await _wait(0.3)
	await _shot("release")
	var button: Button = _find(func(node: Node) -> bool: return node is HoldButton)
	var at: Vector2 = button.get_global_rect().get_center()
	_touch(0, at, true)
	await _wait(1.0)
	await _shot("release_hold")
	_touch(0, at, false)
	await _wait(1.4)
	if Session.state.dragon(leaving.id) == null:
		_fail("The dragon left although the button was let go early")
		return
	_touch(0, at, true)
	await _until(func() -> bool: return Session.state.dragon(leaving.id) == null, "The dragon was not released")
	_touch(0, at, false)
	if Session.state.balance("food") < food:
		_fail("The promised food did not arrive")
	await _wait(0.6)
	if Router.current() != "farewell":
		_fail("A released dragon should get its farewell")
	if _find(func(node: Node) -> bool: return node is GainCards).visible:
		_fail("The gifts should wait for the farewell to end")
	await _shot("farewell_bow")
	await _wait(1.0)
	await _shot("farewell_fly")
	await _wait(0.6)
	await _shot("farewell_away")
	await _until(func() -> bool: return Router.depth() == 0, "The farewell did not end by itself")
	await _wait(0.3)
	await _shot("released")

	var next: DragonState = Session.state.dragons.back()
	await _open_more(next.id)
	if RosterRules.representative(Session.state) == next.id:
		return
	await _press(I18n.t("ui.represent.set"))
	await _until(func() -> bool: return RosterRules.representative(Session.state) == next.id, "The representative did not change")
	await _wait(0.4)
	await _shot("represented")
	await _open_more(Session.state.dragons[0].id)
	await _shot("represent_wait")
	if _find(_is_button.bind(I18n.t("ui.represent.set"))) != null:
		_fail("The representative can change only once a day")
	Router.clear()


## Giữ một kỹ năng khác để so sánh, rồi kéo kỹ năng từ ô một sang ô hai và kéo ra ngoài để tháo.
func _compare_skills(picked: String, pupil: DragonState) -> void:
	var own: String = pupil.skills[0].id
	var test: Callable = func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name == I18n.name_of(Catalog.p1().skill(own).name)
	var at: Vector2 = await _reach(_find(test), test)
	_touch(0, at, true)
	await _wait(DragonSkillsTab.HOLD + 0.3)
	_touch(0, at, false)
	await _wait(0.2)
	await _shot("skill_compare")
	if _find(_is_button.bind(I18n.t("ui.skills.compare_close"))) == null:
		_fail("Holding a skill did not open the comparison")
		return
	await _press(I18n.t("ui.skills.compare_close"))
	await _wait(0.2)
	if SkillRules.slots_at(pupil.level) >= 2:
		var row: HBoxContainer = _find(func(node: Node) -> bool: return node is HBoxContainer and node.get_child_count() == SkillRules.slot_max() and node.get_child(0) is Button)
		var from: int = SkillRules.find(pupil, own).slot
		var to: int = 2 if from == 1 else 1
		await _drag((row.get_child(from - 1) as Control).get_global_rect().get_center(), (row.get_child(to - 1) as Control).get_global_rect().get_center())
		await _until(func() -> bool: return SkillRules.find(Session.state.dragon(pupil.id), own).slot == to, "Dragging a skill did not move it")
		await _wait(0.4)
		await _press(I18n.t("ui.skill_set.save"))
		await _wait(0.4)
		await _shot("skill_set_save")
		var combat: String = I18n.t("ui.skills.ctx.combat")
		await _press_named(I18n.t("ui.skill_set.save_to", {"name": combat}))
		await _until(func() -> bool: return SkillSetRules.in_use(Session.state.dragon(pupil.id), "combat", Session.state), "The skill set was not saved")
		await _wait(0.4)
		if (_find(func(node: Node) -> bool: return node is DragonScreen) as DragonScreen)._dialog != null:
			_fail("The dialog stayed after saving the set")
		row = _find(func(node: Node) -> bool: return node is HBoxContainer and node.get_child_count() == SkillRules.slot_max() and node.get_child(0) is Button)
		var slot: Rect2 = (row.get_child(to - 1) as Control).get_global_rect()
		await _drag(slot.get_center(), slot.get_center() + Vector2(0, 230))
		await _until(func() -> bool: return SkillRules.find(Session.state.dragon(pupil.id), own).slot == 0, "Dragging a skill out did not remove it")
		await _wait(0.4)
		await _shot("skill_out")
		await _press_named("%s, %s" % [combat, I18n.t("ui.skill_set.use")])
		await _until(func() -> bool: return SkillRules.find(Session.state.dragon(pupil.id), own).slot == to, "The saved set did not come back")
		await _wait(0.4)
		await _shot("skill_set_used")
	await _press_far(I18n.name_of(Catalog.p1().skill(picked).name))
	await _wait(0.3)


## Một con học kỹ năng từ rồng cùng họ, trả vàng.
func _teach() -> void:
	var teacher: DragonState = Session.state.dragons[0]
	var id: String = teacher.skills[0].id
	for level: int in [2, 3]:
		Session.send(SkillRules.UPGRADE, teacher.id, SkillRules.upgrade_payload(Session.state.dragon(teacher.id), SkillRules.find(Session.state.dragon(teacher.id), id)))
		await _until(func() -> bool: return SkillRules.find(Session.state.dragon(teacher.id), id).level == level, "The skill did not reach level %d" % level)
	var pupil: DragonState = null
	for dragon: DragonState in Session.state.dragons:
		if not SkillRules.teachers(dragon, id, Session.state, Session.server_now()).is_empty():
			pupil = dragon
	if pupil == null:
		_fail("Nobody can learn from %s" % teacher.id)
		return
	var gold: int = Session.state.balance("gold")
	var price: int = SkillRules.teach_price(Session.state)
	Router.open("dragon", {"id": pupil.id, "tab": "skills"})
	await _wait(0.5)
	await _shot("teach_list")
	await _press_far(I18n.name_of(Catalog.p1().skill(id).name))
	await _wait(0.3)
	await _shot("teach_pick")
	await _compare_skills(id, pupil)
	await _press(I18n.t("ui.skills.teach", {"name": teacher.display_name(I18n.locale)}))
	await _wait(0.3)
	await _shot("teach_ask")
	await _press_dialog(I18n.t("ui.skills.learn"))
	await _until(func() -> bool: return SkillRules.find(Session.state.dragon(pupil.id), id) != null, "The dragon did not learn")
	if Session.state.balance("gold") > gold - price or SkillRules.find(Session.state.dragon(teacher.id), id).level != 3:
		_fail("Teaching costs %d gold and the teacher keeps the skill" % price)
	await _wait(0.4)
	await _shot("teach_done")
	Router.clear()
	await _wait(0.3)


## Đánh thử đội hình: báo số trận thắng, không đổi gì khác.
func _try_team() -> void:
	Session.send(ResearchRules.START, "", "slot=0&tech=TEC_010&level=1")
	await _until(func() -> bool: return not ResearchRules.slots(Session.state)[0].is_idle(), "Research did not start")
	Session.send(ResearchRules.FINISH, "", "slot=0")
	await _until(func() -> bool: return PveRules.can_try(Session.state), "Formation research did not finish")
	PvePrepScreen.open_for("PVE_001")
	await _wait(0.4)
	var before: Array = [Session.state.pve.first_wins.size(), Session.state.pve.repeat_left(Session.server_now())]
	await _press(I18n.t("ui.prep.try"))
	var told: Callable = func(node: Node) -> bool: return node is Label and (node as Label).text == I18n.t("ui.prep.tried", {"a": "20", "b": "20"})
	await _until(func() -> bool: return _find(told) != null, "The trial told nothing")
	await _shot("trial")
	if before != [Session.state.pve.first_wins.size(), Session.state.pve.repeat_left(Session.server_now())]:
		_fail("A trial must not count as a fight")
	Router.clear()
	await _wait(0.3)


## Phân tích một gen: chưa nghiên cứu thì bị nhắc, nghiên cứu xong thì trả thức ăn và chờ.
## Cuộn kỹ năng trên bản lưu gieo sẵn: nhận quà màn 3, chọn cuộn tuần, học rồi gửi đoàn và thấy kỹ năng giúp gì.
func _scrolls() -> void:
	Router.open("quests")
	await _wait(0.5)
	await _shot("scroll_todo")
	Router.clear()
	await _wait(0.3)
	Router.open("scroll")
	await _wait(0.5)
	await _shot("scroll_gifts")
	await _press(I18n.t("ui.scroll.claim"))
	await _until(func() -> bool: return Session.state.item_count("ITM_063") == 1, "The gift did not arrive")
	await _wait(0.4)
	await _press(I18n.t("ui.scroll.choose"))
	await _wait(0.3)
	await _shot("scroll_choose")
	await _press_dialog(I18n.t("ui.scroll.choose"))
	await _until(func() -> bool: return Session.state.item_count("ITM_063") == 2, "The weekly scroll did not arrive")
	await _wait(0.4)
	await _press(I18n.t("ui.scroll.filter.explore"))
	await _wait(0.3)
	await _shot("scroll_explore")
	Router.clear()
	await _wait(0.3)
	var dragon: String = Session.state.dragons[0].id
	Router.open("dragon", {"id": dragon, "tab": "skills", "scroll": "ITM_063"})
	await _wait(0.5)
	await _shot("scroll_learn")
	await _press(I18n.t("ui.skills.learn"))
	await _wait(0.3)
	await _press_dialog(I18n.t("ui.skills.learn"))
	await _until(func() -> bool: return SkillRules.find(Session.state.dragon(dragon), "SKL_043") != null, "The skill was not learned")
	await _wait(0.4)
	await _press(I18n.t("ui.skills.equip"))
	await _until(func() -> bool: return SkillRules.find(Session.state.dragon(dragon), "SKL_043").slot > 0, "The skill was not equipped")
	Router.clear()
	await _wait(0.3)
	var place: String = ""
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		if poi.resource == "food" and Session.state.world.discovered.has(poi.id):
			place = poi.id
	Router.open("expedition", {"poi": place})
	await _until(func() -> bool: return Session.state.world.preview != null and not Session.is_busy(), "No quote for the food site")
	await _wait(0.6)
	await _shot("scroll_team")
	if ScrollRules.team_lines(Session.state.world.preview.dragon_ids, "food", Session.state).is_empty():
		_fail("The skill should help this trip")
	await _press(I18n.t("ui.world.send"))
	await _until(func() -> bool: return Session.state.world.missions.size() == 1, "The team did not leave")
	Router.clear()


## Bố cục đảo trên bản lưu gieo sẵn (ô 2 đã lưu một cách xếp khác): lưu ô 3, lưu đè, đổi sang ô 2 rồi chờ một ngày.
func _layouts() -> void:
	await _shot("layout_before")
	Router.open("build")
	await _wait(0.4)
	await _shot("layout_entry")
	await _press(I18n.t("ui.layout.title"))
	await _wait(0.5)
	await _shot("layout_list")
	var third: String = I18n.t("ui.layout.name", {"n": "3"})
	await _press_far("%s: %s" % [I18n.t("ui.layout.save"), third])
	await _until(func() -> bool: return Session.state.layout_plans.has(3), "The island was not saved in slot 3")
	await _wait(0.3)
	await _press_far("%s: %s" % [I18n.t("ui.layout.replace"), third])
	await _wait(0.3)
	await _shot("layout_replace")
	await _press_dialog(I18n.t("ui.layout.replace"))
	await _wait(0.5)
	await _press_far("%s: %s" % [I18n.t("ui.layout.edit"), I18n.t("ui.layout.name", {"n": "2"})])
	await _wait(0.5)
	await _edit_layout()
	Router.back()
	await _wait(0.4)
	var wanted: Dictionary[String, Vector2i] = LayoutRules.plan(2, Session.state).buildings
	await _press_far("%s: %s" % [I18n.t("ui.layout.use"), I18n.t("ui.layout.name", {"n": "2"})])
	await _wait(0.3)
	await _shot("layout_switch")
	await _press_dialog(I18n.t("ui.layout.use"))
	await _until(func() -> bool: return Session.state.layout_active == 2, "The island was not rearranged")
	for id: String in wanted:
		if Vector2i(Session.state.building(id).x, Session.state.building(id).y) != wanted[id]:
			_fail("%s is not where the layout says" % id)
	await _wait(0.8)
	await _shot("layout_after")
	Router.open("layouts")
	await _wait(0.5)
	await _shot("layout_wait")
	Router.clear()


## Chạm chọn một công trình trên bản vẽ, chạm chỗ trống để dời, rồi nhích một ô. Hòn đảo không đổi.
func _edit_layout() -> void:
	var state: IslandState = Session.state
	var plan: LayoutRules.Plan = LayoutRules.plan(2, state)
	var farm: BuildingState = state.building_of_type("BLD_004")
	var before: Vector2i = Vector2i(farm.x, farm.y)
	var map: LayoutMap = _edit_map()
	await _tap(map.global_position + map.spot_of(farm.id))
	await _wait(0.3)
	await _shot("layout_edit_pick")
	var goal: Vector2i = Vector2i(-1, -1)
	var land: Rect2i = LandRules.area(state)
	for x: int in range(land.end.x - 6, land.position.x, -1):
		for y: int in range(land.end.y - 6, land.position.y, -1):
			if goal.x < 0 and LayoutRules.can_put(plan, farm, Vector2i(x, y), state) and LayoutRules.can_put(plan, farm, Vector2i(x - 1, y), state):
				goal = Vector2i(x, y)
	map = _edit_map()
	await _tap(map.global_position + map._place(LayoutRules.area(farm, goal)).get_center())
	await _until(func() -> bool: return LayoutRules.plan(2, Session.state).buildings[farm.id] == goal, "The building did not move in the drawing")
	await _wait(0.3)
	await _press_named(I18n.t("ui.layout.step.back"))
	await _until(func() -> bool: return LayoutRules.plan(2, Session.state).buildings[farm.id] == goal + Vector2i.LEFT, "The nudge was not saved")
	await _wait(0.3)
	await _shot("layout_edit_moved")
	await _press(I18n.t("ui.layout.tab.roads"))
	await _wait(0.3)
	map = _edit_map()
	var from: Vector2i = land.position + Vector2i.ONE * 3
	await _drag(map.global_position + map._place(Rect2i(from, Vector2i.ONE)).get_center(), map.global_position + map._place(Rect2i(from + Vector2i(6, 0), Vector2i.ONE)).get_center())
	await _until(func() -> bool: return LayoutRules.plan(2, Session.state).roads.size() >= 5, "The road was not drawn")
	await _wait(0.3)
	await _shot("layout_edit_road")
	await _press(I18n.t("ui.layout.tab.decor"))
	await _wait(0.4)
	var kind: String = LayoutEditScreen._owned_decor(LayoutRules.plan(2, Session.state), Session.state)[0]
	await _press_named("%s ×%d" % [DecorRules.name_of(kind), LayoutRules.decor_left(LayoutRules.plan(2, Session.state), kind, Session.state)])
	await _wait(0.3)
	map = _edit_map()
	var garden: Vector2i = from + Vector2i(0, 3)
	while not LayoutRules.can_decorate(LayoutRules.plan(2, Session.state), kind, garden, Session.state):
		garden.x += 1
	await _tap(map.global_position + map._place(Rect2i(garden, Vector2i.ONE)).get_center())
	await _until(func() -> bool: return LayoutRules.plan(2, Session.state).decor.get(garden, "") == kind, "The decoration was not placed")
	await _wait(0.3)
	await _shot("layout_edit_decor")
	farm = Session.state.building(farm.id)
	if Vector2i(farm.x, farm.y) != before:
		_fail("Editing a drawing moved the real building")


func _edit_map() -> LayoutMap:
	return _find(func(node: Node) -> bool: return node is LayoutMap and node.is_visible_in_tree() and (node as LayoutMap).mouse_filter == Control.MOUSE_FILTER_STOP)


## Di tích trên bản lưu gieo sẵn: đã mở cấp II và III, đã thắng cấp II. Xem cấp còn khóa rồi gửi đội vào cấp III.
func _ruin() -> void:
	Router.open("world", {"poi": "POI_021"})
	await _wait(0.6)
	await _shot("ruin_next")
	await _press("II")
	await _wait(0.3)
	await _shot("ruin_done")
	await _press("IV")
	await _wait(0.3)
	await _shot("ruin_locked")
	await _press("III")
	await _wait(0.3)
	await _press(I18n.t("ui.world.choose.ruin"))
	await _until(func() -> bool: return Session.state.world.preview != null and Session.state.world.preview.stage_id == "PVE_017" and not Session.is_busy(), "No quote for tier III")
	await _wait(0.6)
	await _shot("ruin_team")
	await _press(I18n.t("ui.world.send"))
	await _until(func() -> bool: return Session.state.world.missions.size() == 1, "The team did not leave")
	await _wait(0.5)
	await _shot("ruin_flying")
	Router.clear()
	Router.open("research")
	await _wait(0.5)
	await _shot("ruin_research")
	Router.clear()


## Xúc tác tăng trưởng trên bản lưu gieo sẵn: dùng một cái từ túi, một cái từ hồ sơ rồng.
## Tìm và lọc trong một đàn đông, rồi lật hồ sơ theo đúng thứ tự vừa lọc.
func _herd() -> void:
	Router.open("dragons")
	await _wait(0.5)
	await _shot("herd_list")
	await _choose_shown()
	await _press_named(I18n.t("ui.dlist.find"))
	await _wait(0.3)
	await _press(I18n.t("ui.dlist.sort.rarity"))
	await _press(I18n.t("ui.dlist.state.idle"))
	await _wait(0.3)
	await _shot("herd_filter")
	var filter: HerdRules.Filter = DragonListScreen._filter
	var found: Array[DragonState] = HerdRules.view(Session.state.dragons, filter)
	if filter.sort != "rarity" or found.is_empty() or found.size() == Session.state.dragons.size():
		_fail("The filter was not applied")
	await _press(I18n.t("ui.dlist.show", {"n": str(found.size())}))
	await _wait(0.3)
	await _shot("herd_filtered")
	await _press_named(found[0].display_name(I18n.locale))
	await _wait(0.6)
	var profile: DragonScreen = _find(func(node: Node) -> bool: return node is DragonScreen)
	var next: Button = _find(func(node: Node) -> bool: return node is Button and profile.is_ancestor_of(node) and (node as Button).accessibility_name == found[1].display_name(I18n.locale))
	await _tap(next.get_global_rect().get_center())
	await _wait(0.4)
	if profile.dragon_id() != found[1].id:
		_fail("The arrow did not follow the filtered order")
	await _shot("herd_next")
	Router.back()
	await _wait(0.2)
	await _press(I18n.t("ui.dlist.clear"))
	filter.sort = "level"
	Settings.herd_sort = "level"
	Router.clear()
	await _wait(0.2)
	Router.open("breed")
	await _wait(0.4)
	await _press(I18n.t("ui.breed.filter"))
	await _wait(0.3)
	var element: String = Session.state.dragons[0].element
	await _press_dialog(I18n.t("element." + element))
	await _wait(0.3)
	await _shot("breed_filter")
	var left: int = Session.state.dragons.filter(func(dragon: DragonState) -> bool: return dragon.element == element).size()
	await _press(I18n.t("ui.dlist.show", {"n": str(left)}))
	await _wait(0.3)
	await _shot("breed_filtered")
	if _find(_is_button.bind(I18n.t("ui.breed.filter") + " · 1")) == null:
		_fail("The breeding filter does not show that it is on")
	Router.clear()


## Đánh dấu một rồng yêu thích, thấy nó không thả được, rồi dọn hộp thư và xem chấm "Mới" trong túi.
func _keepsakes() -> void:
	var dragon: DragonState = Session.state.dragons[1]
	Router.open("dragon", {"id": dragon.id})
	await _wait(0.6)
	await _press_named(I18n.t("ui.favorite.add"))
	await _until(func() -> bool: return Session.state.favorites.has(dragon.id), "The star was not saved")
	await _wait(0.3)
	await _shot("keep_star")
	await _press(I18n.t("ui.dprof.more"))
	await _wait(0.3)
	await _shot("keep_guard")
	Router.clear()
	await _wait(0.2)
	Router.open("dragons")
	await _wait(0.5)
	await _shot("keep_list")
	await _press_named(I18n.t("ui.favorite.tab", {"n": "1"}))
	await _wait(0.3)
	await _shot("keep_tab")
	Router.clear()
	Router.open("mail")
	await _wait(0.5)
	await _shot("keep_mail")
	var waiting: int = Session.state.mail.size() - MailRules.claimed_count(Session.state)
	await _press(I18n.t("ui.mail.tidy", {"n": str(MailRules.claimed_count(Session.state))}))
	await _wait(0.3)
	await _shot("keep_mail_ask")
	await _press_dialog(I18n.t("ui.mail.tidy_ok"))
	await _until(func() -> bool: return MailRules.claimed_count(Session.state) == 0, "The claimed letters stayed")
	if Session.state.mail.size() != waiting:
		_fail("A waiting letter was removed")
	Router.clear()
	Router.open("bag")
	await _wait(0.4)
	Router.clear()
	# Quà trong thư là vật phẩm chưa từng có trong túi.
	Router.open("mail")
	await _wait(0.4)
	await _press(I18n.t("ui.mail.claim_all"))
	await _until(func() -> bool: return MailRules.unclaimed_count(Session.state, Session.server_now()) == 0, "The gift was not claimed")
	await _wait(0.3)
	Router.clear()
	Router.open("bag")
	await _wait(0.5)
	if SeenItems.fresh(Session.state).is_empty():
		_fail("The new item has no mark")
	await _shot("keep_bag")
	Router.clear()
	Router.open("codex")
	await _wait(0.5)
	await _shot("keep_codex")
	await _press(I18n.t("ui.codex.filter.rarity", {"r": I18n.t("ui.codex.filter.all")}))
	await _wait(0.3)
	var codex: CodexScreen = _find(func(node: Node) -> bool: return node is CodexScreen)
	if codex._rarity.is_empty():
		_fail("The rarity filter was not applied")
	await _shot("keep_codex_rarity")
	Router.clear()


## Xếp đội từ một đàn đông: lọc nguyên tố, kéo ô để đổi chỗ, kéo ra để cho nghỉ, gọi về con đang làm việc.
func _team() -> void:
	PvePrepScreen.open_for("PVE_001")
	await _wait(0.6)
	var screen: PvePrepScreen = _find(func(node: Node) -> bool: return node is PvePrepScreen)
	await _shot("team")
	var element: String = Session.state.dragon(screen._lineup[0]).element
	await _press_far(I18n.t("element." + element))
	await _wait(0.2)
	await _shot("team_filter")
	if screen._pick != element:
		_fail("The element filter was not applied")
	await _press_far(I18n.t("element." + element))
	var first: String = screen._lineup[0]
	var second: String = screen._lineup[1]
	await _drag(_slot_at(1), _slot_at(2))
	if screen._lineup[0] != second or screen._lineup[1] != first:
		_fail("Dragging a slot did not swap it")
	await _drag(_slot_at(1), screen._scrolls["roster"].get_global_rect().get_center())
	if not screen._lineup[0].is_empty():
		_fail("Dragging a dragon out did not free its slot")
	await _wait(0.2)
	await _shot("team_dragged")
	var helper: DragonState = null
	for dragon: DragonState in Session.state.dragons:
		if WorkRules.can_recall(dragon):
			helper = dragon
	await _press_far("%s, %s" % [helper.display_name(I18n.locale), I18n.t("ui.prep.reason.busy")])
	await _wait(0.4)
	await _shot("team_busy")
	await _press_dialog(I18n.t("ui.work.recall"))
	await _until(func() -> bool: return PveRules.blocked_key(Session.state.dragon(helper.id), Session.server_now()).is_empty(), "The helper did not come back")
	await _wait(0.3)
	if screen._dialog != null:
		_fail("The reason stayed after the dragon came back")
	await _press(I18n.t("ui.prep.tactics", {"t": I18n.t("ui.prep.tactic." + screen._tactics)}))
	await _wait(0.4)
	await _shot("team_tactics")
	await _press_named(I18n.t("ui.prep.tactic.lowest_hp"))
	if screen._tactics != "lowest_hp":
		_fail("The target was not chosen")
	await _wait(0.2)
	await _shot("team_ready")
	var kin: PackedStringArray = []
	for dragon: DragonState in Session.state.dragons:
		if dragon.element == element and PveRules.blocked_key(dragon, Session.server_now()).is_empty() and kin.size() < 3:
			kin.append(dragon.id)
	screen._use(PveRules.full_lineup(kin))
	await _wait(0.3)
	await _shot("team_synergy")
	if MasteryRules.synergies([Session.state.dragon(kin[0]), Session.state.dragon(kin[1])] as Array[DragonState]).is_empty():
		_fail("Two dragons of one element gain nothing")
	await _reactions(screen)
	Router.clear()
	if Session.state.mastery.is_empty():
		_fail("The seeded dragon learned nothing about its element")
		return
	Router.open("dragon", {"id": Session.state.mastery.keys()[0], "tab": "genes"})
	await _wait(0.6)
	await _shot("team_mastery")
	Router.clear()


## Xếp đội có cặp phản ứng rồi mở bảng trạng thái.
func _reactions(screen: PvePrepScreen) -> void:
	var mixed: PackedStringArray = []
	var elements: PackedStringArray = []
	for dragon: DragonState in Session.state.dragons:
		if mixed.size() < 5 and not elements.has(dragon.element) and PveRules.blocked_key(dragon, Session.server_now()).is_empty():
			mixed.append(dragon.id)
			elements.append(dragon.element)
	screen._use(PveRules.full_lineup(mixed))
	await _wait(0.3)
	if StatusRules.reactions(screen._team()).is_empty():
		_fail("The mixed team sets off no reaction: " + ",".join(elements))
	if _find(func(node: Node) -> bool: return node is ReactionLinks and not (node as ReactionLinks).links.is_empty()) == null:
		_fail("No band joins the two dragons that react")
	await _wait(0.2)
	await _shot("team_links")
	await _press(screen._marks.text)
	await _wait(0.4)
	await _shot("team_reactions")
	await _press_dialog(I18n.t("ui.btn.close"))
	await _press(I18n.t("ui.prep.fight"))
	await _until(func() -> bool: return Router.current() == "battle", "The mixed team did not start its battle")
	# Chờ tới trạng thái đầu tiên của trận này, nếu có.
	for event: BattleState.Event in Session.state.pve.history[0].outcome.events:
		if StatusRules.is_mark(event):
			await _wait(float(event.tick) / BattleReplay.TICKS_PER_SECOND / Settings.battle_speed + 0.15)
			await _shot("team_marked")
			break
	await _press(I18n.t("ui.replay.skip"))
	await _wait(0.4)
	await _shot("team_result")
	# Trận ngắn có thể chưa kịp nổ phản ứng nào: thêm vào bản sao trên máy để thấy thẻ.
	var result: BattleResult = _find(func(node: Node) -> bool: return node is BattleResult)
	for id: String in ["REA_001", "REA_002", "REA_001"]:
		var event: BattleState.Event = BattleState.Event.new()
		event.skill_id = id
		event.cast = true
		event.actor = result._battle.team[-1] if id == "REA_002" else result._battle.team[0]
		result._battle.events.append(event)
	result.rebuild()
	await _wait(0.8)
	await _shot("team_reacted")


func _slot_at(number: int) -> Vector2:
	var name_start: String = I18n.t("ui.result.report.slot", {"n": str(number)})
	return (_find(func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name.begins_with(name_start)) as Button).get_global_rect().get_center()


## Túi gieo sẵn tăng tốc và nguyên liệu: tăng tốc thẳng từ thẻ công trình, rồi lần theo nguồn kiếm.
func _hurry() -> void:
	var hall: String = Session.state.building_of_type(IslandState.HQ).id
	Session.send(BuildRules.UPGRADE, hall, "")
	await _until(func() -> bool: return Session.state.construction_job(hall) != null, "The Main Hall did not start")
	await _tap_view(IslandState.HQ)
	await _wait(0.4)
	await _shot("hurry_card")
	var end: int = Session.state.construction_job(hall).end_at
	await _press(I18n.t("ui.bag.tab.speedup"))
	await _wait(0.4)
	await _shot("hurry_dialog")
	await _press_dialog(I18n.t("ui.bag.use"))
	await _until(func() -> bool: return Session.state.construction_job(hall) == null or Session.state.construction_job(hall).end_at < end, "The speedup did nothing")
	Router.clear()
	Router.open("bag")
	await _wait(0.3)
	await _press_named("%s ×7" % I18n.name_of(Catalog.p1().item_name("ITM_010")))
	await _wait(0.3)
	await _shot("hurry_bag")
	await _press(I18n.t("ui.quest.go"))
	await _wait(0.4)
	await _shot("hurry_pve")
	if Router.current() != "pve":
		_fail("The source did not lead to PvE")
	Router.clear()
	await _wait(0.2)
	await _hurry_research()
	Router.clear()
	# Coi như lần xem trước chỉ mới có nông trại, nên các công trình khác mang nhãn "Mới".
	SeenItems.first_look("buildings", Session.state, ["BLD_004"])
	Router.open("build")
	await _wait(0.4)
	await _shot("hurry_catalog")
	Router.clear()


func _grow() -> void:
	var young: DragonState = BagRules.growing(Session.state)[0]
	var before: int = young.grows_at
	Router.open("bag")
	await _wait(0.4)
	await _press(I18n.t("ui.bag.tab.speedup"))
	await _wait(0.3)
	await _press_named("%s ×4" % I18n.name_of(Catalog.p1().item_name(BagRules.CATALYST)))
	await _wait(0.3)
	await _shot("grow_bag")
	await _press(I18n.t("ui.bag.use_on_dragon"))
	await _wait(0.4)
	await _shot("grow_pick")
	await _press_dialog(I18n.t("ui.bag.use"))
	await _until(func() -> bool: return Session.state.item_count(BagRules.CATALYST) == 3 and Session.state.dragon(young.id).grows_at < before, "The dragon did not grow sooner")
	Router.clear()
	await _wait(0.3)
	var next: DragonState = BagRules.growing(Session.state).back()
	Router.open("dragon", {"id": next.id})
	await _wait(0.8)
	await _shot("grow_profile")
	await _press(I18n.t("ui.growth.catalyst", {"t": I18n.duration(next.catalyst_cut)}))
	await _until(func() -> bool: return Session.state.item_count(BagRules.CATALYST) == 2, "The profile button did nothing")
	await _wait(0.4)
	await _shot("grow_profile_after")
	Router.clear()
	# Bản lưu gieo sẵn có một con sắp tới tuổi, đã dùng hết phần xúc tác: lúc nó lớn thì đảo báo một dòng.
	for dragon: DragonState in Session.state.dragons:
		if dragon.grows_at == 0 or dragon.grows_at - Session.server_now() > 60:
			continue
		var age: DragonState.Age = dragon.age
		await _until(func() -> bool: return Session.state.dragon(dragon.id).age > age, "The dragon did not grow up", 70)
		var text: String = I18n.t("ui.growth.ready", {"name": dragon.display_name(I18n.locale), "age": I18n.t(Session.state.dragon(dragon.id).age_key())})
		await _until(func() -> bool: return _find(func(node: Node) -> bool: return node is Label and (node as Label).text == text) != null, "Nobody says that the dragon grew up")
		await _shot("grow_up")


## Sự kiện tuần trên bản lưu gieo sẵn có bốn ngày đã tính: nhận quà, xem lịch rồi đeo đồ mới.
func _festival() -> void:
	await _shot("festival_island")
	await _press_named(I18n.t("ui.hud.side.event"))
	await _wait(0.4)
	await _shot("festival_week")
	var book: FestivalRules.Book = Session.state.festival
	for step: int in 2:
		var name: String = FestivalRules.cosmetic_name(book.rewards[step])
		await _press_far("%s: %s" % [I18n.t("ui.quest.claim"), name])
		await _until(func() -> bool: return Session.state.festival.owned.has(book.rewards[step]), "The reward did not arrive")
		await _wait(0.3)
	await _shot("festival_claimed")
	await _press_named(FestivalRules.holiday_name(Session.state.festival.holiday))
	await _wait(0.3)
	await _shot("festival_holiday")
	await _press_far("%s: %s" % [I18n.t("ui.quest.claim"), ", ".join(Array(Session.state.festival.holiday_rewards).map(FestivalRules.cosmetic_name))])
	await _until(func() -> bool: return Session.state.festival.holiday_claimed, "The holiday reward did not arrive")
	await _press_named(I18n.t("ui.fest.return"))
	await _wait(0.3)
	await _shot("festival_return")
	await _press_far("%s: %s" % [I18n.t("ui.quest.claim"), FestivalRules.cosmetic_name("badge.return")])
	await _until(func() -> bool: return Session.state.festival.owned.has("badge.return"), "The badge did not arrive")
	await _press_named(I18n.t("ui.fest.calendar"))
	await _wait(0.3)
	await _shot("festival_calendar")
	Router.clear()
	await _wait(0.3)
	Router.open("leader", {"tab": "showcase"})
	await _wait(0.4)
	await _shot("festival_showcase")
	for id: String in ["frame.season.12", "card.season.1", book.rewards[1], "outfit.holiday.christmas"]:
		await _press_far(FestivalRules.cosmetic_name(id))
		await _until(func() -> bool: return Session.state.festival.worn[FestivalRules.slot_of(id)] == id, "The piece was not put on")
		await _wait(0.3)
	await _shot("festival_worn")
	await _press_far(I18n.t("ui.cos.frame", {"season": FestivalRules.season_name(12)}))
	await _until(func() -> bool: return Session.state.festival.worn["frame"].is_empty(), "The frame was not taken off")
	await _wait(0.3)
	await _press(I18n.t("ui.leader.tab.profile"))
	await _wait(0.3)
	await _shot("festival_profile")
	Router.clear()
	await _wait(0.3)
	await _shot("festival_dressed")
	var people: IslandPeople = _find(func(node: Node) -> bool: return node is IslandPeople)
	if not people._look.ends_with("outfit.holiday.christmas"):
		_fail("The leader on the island should wear the new outfit")
	people.greet()
	(_find(func(node: Node) -> bool: return node is IslandCamera) as IslandCamera).focus_on(people.leader.position, IslandCamera.NEAR_DISTANCE)
	await _wait(0.6)
	await _shot("festival_leader")


## Cuộn tới nút rồi mới chạm.
func _press_far(accessible: String) -> void:
	var button: Button = _find(func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name == accessible)
	_scroll_of(button).ensure_control_visible(button)
	await _wait(0.1)
	await _press_named(accessible)


## Trang bị bậc cao trên bản lưu gieo sẵn: nhận quà, dùng bản vẽ, làm ba nanh Hiếm, khảm, nâng độ hiếm rồi đeo.
func _forge() -> void:
	Router.open("craft")
	await _wait(0.5)
	await _shot("forge_gifts")
	await _press(I18n.t("ui.forge.claim"))
	await _until(func() -> bool: return Session.state.item_count("ITM_014") > 0, "The weekly gift did not arrive")
	await _wait(0.4)
	await _press(I18n.t("ui.forge.claim"))
	await _until(func() -> bool: return Session.state.item_count("ITM_017") > 0, "The blueprint did not arrive")
	await _wait(0.4)
	await _press(I18n.t("ui.forge.use"))
	await _until(func() -> bool: return ForgeRules.has_blueprint(Session.state), "The blueprint was not used")
	Router.clear()
	await _wait(0.3)
	Router.open("craft", {"recipe": "REC_023"})
	await _wait(0.5)
	await _shot("forge_recipe")
	var before: int = Session.state.gear.size()
	for i: int in 3:
		await _press(I18n.t("ui.craft.confirm"))
		await _wait(0.3)
		await _press_dialog(I18n.t("ui.craft.confirm"))
		await _until(func() -> bool: return Session.state.gear.size() == before + i + 1, "The fang was not made")
		await _wait(0.4)
	var made: GearState = Session.state.gear[before]
	await _shot("forge_spare")
	await _press(I18n.t("ui.craft.wear"))
	await _wait(0.4)
	await _shot("forge_wear")
	await _press_dialog(I18n.t("ui.btn.cancel"))
	await _wait(0.2)
	Router.clear()
	await _wait(0.3)
	Router.open("dragon", {"id": Session.state.dragons[0].id, "tab": "gear"})
	await _wait(0.5)
	await _press_named("%s +0, %s" % [I18n.name_of(Catalog.p1().gear(made.def_id).name), DragonGearTab.stat_text(Catalog.p1().gear(made.def_id), 0)])
	await _wait(0.3)
	await _shot("forge_gear")
	await _press_named(I18n.t("ui.forge.gem.add"))
	await _wait(0.3)
	await _shot("forge_gem")
	await _press_named(I18n.name_of(Catalog.p1().item("ITM_014").name))
	await _until(func() -> bool: return Session.state.item_count("ITM_014") == 0, "The gem was not set")
	await _wait(0.4)
	await _shot("forge_gem_set")
	await _press(I18n.t("ui.gear.enhance"))
	await _wait(0.3)
	await _shot("forge_enhance")
	if _find(_is_button.bind(I18n.t("ui.short.open"))) != null:
		await _press(I18n.t("ui.short.open"))
		await _wait(0.3)
		await _shot("forge_enhance_short")
		await _press_dialog(I18n.t("ui.btn.close"))
	else:
		await _press_dialog(I18n.t("ui.gear.enhance"))
		await _until(func() -> bool: return Session.state.gear.any(func(item: GearState) -> bool: return item.enhance > 0), "The first level always succeeds")
		await _wait(0.4)
		await _shot("forge_enhanced")
		await _press_dialog(I18n.t("ui.btn.cancel"))
	await _wait(0.3)
	await _press(I18n.t("ui.forge.merge.open"))
	await _wait(0.3)
	await _shot("forge_merge")
	await _press_dialog(I18n.t("ui.forge.merge.open"))
	await _until(func() -> bool: return Session.state.gear.size() == before + 1, "The three pieces did not become one")
	await _wait(0.4)
	if Session.state.item_count("ITM_014") != 1 or Catalog.p1().gear(Session.state.gear[before].def_id).rarity != "Epic":
		_fail("The new piece should be Epic and the gem back in the bag")
	await _shot("forge_epic")
	Router.clear()
	await _wait(0.3)
	Router.open("bag")
	await _wait(0.4)
	await _shot("forge_bag")
	await _search_bag()
	Router.clear()
	await _plain_fang()


## Tìm bằng chữ không dấu, xếp theo số lượng, rồi bỏ tìm.
func _search_bag() -> void:
	var wanted: Catalog.Item = Catalog.p1().item("ITM_010")
	await _press_named(I18n.t("ui.bag.search"))
	await _wait(0.3)
	await _press(I18n.t("ui.bag.sort.qty"))
	await _wait(0.3)
	var field: LineEdit = _find(func(node: Node) -> bool: return node is LineEdit and (node as LineEdit).is_visible_in_tree())
	field.text = HerdRules.fold(I18n.name_of(wanted.name))
	field.text_changed.emit(field.text)
	await _wait(0.2)
	await _shot("bag_search")
	await _press_dialog(I18n.t("ui.bag.show", {"n": "1"}))
	await _wait(0.3)
	await _shot("bag_found")
	if _find(_is_button.bind(I18n.t("ui.bag.search.clear"))) == null or _find(func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name.begins_with(I18n.name_of(wanted.name))) == null:
		_fail("The bag search did not find %s" % wanted.id)
	await _press(I18n.t("ui.bag.search.clear"))
	await _wait(0.3)
	await _shot("bag_sorted")


## Con số "sau khi đổi" ở màn Trang bị phải đúng bằng số máy chủ trả về sau khi mặc.
func _plain_fang() -> void:
	var spare: GearState = null
	for item: GearState in Session.state.gear:
		if item.def_id == "GEA_001" and item.dragon_id.is_empty():
			spare = item
	if spare == null:
		_fail("The seeded save should hold a wooden fang")
		return
	var id: String = Session.state.dragons[0].id
	var def: Catalog.Gear = Catalog.p1().gear(spare.def_id)
	await _wait(0.3)
	Router.open("dragon", {"id": id})
	await _wait(0.4)
	await _press_named(I18n.t("ui.stat.source.title"))
	await _wait(0.3)
	await _shot("stat_sources")
	await _press_dialog(I18n.t("ui.btn.close"))
	await _press(I18n.t("ui.dprof.tab.gear"))
	await _wait(0.3)
	await _press_named("%s +%d, %s" % [I18n.name_of(def.name), spare.enhance, DragonGearTab.stat_text(def, spare.enhance)])
	await _wait(0.3)
	var expected: int = StatRules.after(Session.state, Session.state.dragon(id), spare)
	await _shot("stat_preview")
	await _press(I18n.t("ui.gear.equip"))
	await _until(func() -> bool: return Session.state.gear_by_id(spare.id).dragon_id == id, "The fang was not worn")
	var stats: DragonState.Stats = Session.state.dragon(id).stats
	if absi(stats.atk - expected) > (0 if StatRules.bonus(stats, "atk") == 0 else 3):
		_fail("The preview said %d attack, the server says %d" % [expected, stats.atk])
	if stats.gear["atk"] <= 0:
		_fail("The worn fang is missing from the stat sources")
	await _press(I18n.t("ui.dprof.tab.overview"))
	await _wait(0.2)
	await _press_named(I18n.t("ui.stat.source.title"))
	await _wait(0.3)
	await _shot("stat_sources_worn")
	Router.clear()


func _evolve() -> void:
	if not EvolutionRules.finished(Session.state, Session.server_now()).is_empty():
		await _claim_form()
		await _switch_branch()
		return
	var dragon: DragonState = Session.state.dragons[0]
	for other: DragonState in Session.state.dragons:
		if other.level > dragon.level and other.task == null:
			dragon = other
	# Trên đảo lớn thì chọn con đang lên được bậc ba.
	for other: DragonState in Session.state.dragons:
		if EvolutionRules.steps(other) == 2 and EvolutionRules.can_start(other, EvolutionRules.choices(other)[0], Session.state):
			dragon = other
	Router.open("dragon", {"id": dragon.id, "tab": "evo"})
	await _wait(0.5)
	await _shot("evolve_first")
	var node: Catalog.Evolution = EvolutionRules.choices(dragon)[0]
	if not EvolutionRules.can_start(dragon, node, Session.state):
		if _find(_is_button.bind(I18n.t("ui.evo.start"))) != null and (_find(_is_button.bind(I18n.t("ui.evo.start"))) as Button).theme_type_variation == "PrimaryButton":
			_fail("A dragon that is not ready must not be able to start")
		Router.clear()
		await _wait(0.3)
		return
	if node.tier == 1:
		await _press_named(EvolutionRules.name_of(EvolutionRules.branches(dragon.species_id)[1].id))
		await _wait(0.3)
		await _shot("evolve_other")
	await _press(I18n.t("ui.evo.now"))
	await _wait(0.3)
	if node.tier > 1:
		await _shot("evolve_now")
	await _press_named(EvolutionRules.name_of(node.id))
	await _wait(0.3)
	var gold: int = Session.state.balance("gold")
	var price: int = EvolutionRules.cost(node)["gold"]
	var things: Dictionary[String, int] = EvolutionRules.items(node)
	for id: String in things:
		things[id] = Session.state.item_count(id)
	await _start_evolving(dragon.id)
	if gold - price != Session.state.balance("gold") or absi(Session.state.evolution.end_at - Session.server_now() - EvolutionRules.seconds(node)) > 5:
		_fail("The screen promised another price or time than the server took")
	await _wait(0.3)
	await _shot("evolve_running")
	await _press(I18n.t("ui.evo.cancel"))
	await _wait(0.3)
	await _shot("evolve_cancel")
	await _press_dialog(I18n.t("ui.evo.cancel"))
	await _until(func() -> bool: return Session.state.evolution == null, "The evolution was not cancelled")
	if gold - price / 2 != Session.state.balance("gold"):
		_fail("Cancelling should give half back")
	for id: String in things:
		if things[id] != Session.state.item_count(id):
			_fail("Cancelling should give every item back")
	await _wait(0.3)
	await _start_evolving(dragon.id)
	for other: DragonState in Session.state.dragons:
		var fit: Array[Catalog.Evolution] = EvolutionRules.choices(other).filter(func(way: Catalog.Evolution) -> bool: return EvolutionRules.can_start(other, way, Session.state))
		if other.id != dragon.id and not fit.is_empty():
			await _wait_in_line(other, fit[0])
			break
	Router.clear()
	await _wait(0.8)
	var island: IslandScene = _find(func(node: Node) -> bool: return node is IslandScene)
	if island._cocoons.over(dragon.id) == null:
		_fail("An evolving dragon should lie in a cocoon on the island")
	var home: float = island._camera.distance()
	island._camera.focus_on(island._dragons[dragon.id].position, 16.0)
	await _wait(1.0)
	await _shot("evolve_cocoon_island")
	island._camera.focus_on(island._dragons[dragon.id].position, home)
	await _wait(0.3)


## Rồng thứ hai xếp hàng, bỏ ra nhận lại đủ, rồi xếp lại.
func _wait_in_line(dragon: DragonState, node: Catalog.Evolution) -> void:
	Router.clear()
	await _wait(0.3)
	Router.open("dragon", {"id": dragon.id, "tab": "evo"})
	await _wait(0.5)
	await _press_named(EvolutionRules.name_of(node.id))
	await _wait(0.3)
	await _shot("evolve_line")
	var gold: int = Session.state.balance("gold")
	for again: bool in [false, true]:
		await _press(I18n.t("ui.queue.add"))
		await _wait(0.3)
		await _press_dialog(I18n.t("ui.queue.add"))
		await _until(func() -> bool: return EvolutionRules.place_of(dragon, Session.state) == 0, "The dragon is not in line")
		await _wait(0.3)
		if again:
			break
		await _shot("evolve_waiting")
		await _press(I18n.t("ui.queue.remove"))
		await _until(func() -> bool: return Session.state.evolution_queue.is_empty() and Session.state.balance("gold") == gold, "Leaving the line did not pay back in full")
		await _wait(0.3)


func _start_evolving(id: String) -> void:
	await _press(I18n.t("ui.evo.start"))
	await _wait(0.3)
	await _shot("evolve_ask")
	await _press_dialog(I18n.t("ui.evo.start"))
	await _until(func() -> bool: return Session.state.evolution != null and Session.state.evolution.dragon == id, "The evolution did not start")
	await _wait(0.3)


## Hình mới nhận từ danh sách việc cần làm, rồi thấy ngay trên đảo.
## Con vừa lên bậc ba thêm một lượt bằng Tinh hoa rồi đổi sang nhánh kia; ngày hôm sau nhận xong thì phải chờ mới đổi lại được.
func _switch_branch() -> void:
	var dragon: DragonState = null
	for other: DragonState in Session.state.dragons:
		if EvolutionRules.steps(other) == 3:
			dragon = other
	if dragon == null or not Session.state.branches_enabled:
		_fail("There is no dragon that could switch branches")
		return
	var id: String = dragon.id
	Router.clear()
	await _wait(0.3)
	if dragon.switches > 0:
		Router.open("dragon", {"id": id, "tab": "evo"})
		await _wait(0.5)
		await _press(I18n.t("ui.evo.switch"))
		await _wait(0.3)
		await _shot("switch_rest")
		if EvolutionRules.switch_wait(dragon, Session.server_now()) < 5 * 86400:
			_fail("A switch should be followed by a week of rest")
		Router.clear()
		return
	# Con xếp hàng đang chiếm chỗ: dừng nó lại, đổi nhánh không chờ trong hàng.
	if Session.state.evolution != null:
		Session.send(EvolutionRules.CANCEL, Session.state.evolution.dragon, "")
		await _until(func() -> bool: return Session.state.evolution == null, "The other evolution was not cancelled")
	Router.open("dragon", {"id": id, "tab": "evo"})
	await _wait(0.5)
	await _shot("switch_tries")
	var held: int = Session.state.item_count(EvolutionRules.essence())
	await _press(I18n.t("ui.evo.tries.add"))
	await _wait(0.3)
	await _shot("switch_add_try")
	await _press_dialog(I18n.t("ui.evo.tries.add"))
	await _until(func() -> bool: return Session.state.dragon(id).extra_tries == 1, "The try was not added")
	if Session.state.item_count(EvolutionRules.essence()) != held - 1:
		_fail("A try costs one essence")
	await _wait(0.3)
	await _press(I18n.t("ui.evo.switch"))
	await _wait(0.3)
	await _shot("switch_offer")
	var node: Catalog.Evolution = EvolutionRules.other_branch(Session.state.dragon(id))
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.evo.switch"))
	await _wait(0.3)
	await _shot("switch_ask")
	await _press_dialog(I18n.t("ui.evo.switch"))
	await _until(func() -> bool: return Session.state.evolution != null and Session.state.evolution.dragon == id, "The switch did not start")
	if Session.state.balance("gold") != gold - EvolutionRules.cost(node, true)["gold"] or absi(Session.state.evolution.end_at - Session.server_now() - EvolutionRules.SWITCH_SECONDS) > 5:
		_fail("The screen promised another price or time than the server took")
	await _wait(0.3)
	await _shot("switch_running")
	Router.clear()


func _claim_form() -> void:
	var id: String = EvolutionRules.finished(Session.state, Session.server_now())[0].dragon
	if _todo_item(TodoRules.Kind.EVOLVED) == null:
		_fail("A finished evolution should be on the to-do list")
	Router.open("dragon", {"id": id, "tab": "evo"})
	await _wait(0.5)
	await _shot("evolve_ready")
	var before: DragonState = Session.state.dragon(id)
	var node: Catalog.Evolution = Catalog.p1().evolution(EvolutionRules.running_of(before, Session.state).node)
	var gifts: Array[Reward] = EvolutionRules.gifts(node, Session.state)
	var bag: Dictionary[String, int] = Session.state.inventory.duplicate()
	await _press(I18n.t("ui.evo.claim"))
	await _until(func() -> bool: return Session.state.dragon(id).form == node.id, "The new form was not given")
	if MemoryRules.is_open(Session.state) and not MemoryRules.of(Session.state.dragon(id), Session.state).any(func(moment: DragonMoment) -> bool: return moment.kind == "evolved" and moment.subject == node.id):
		_fail("The evolution was not remembered")
	for gift: Reward in gifts:
		if gift.kind == Reward.Kind.ITEM and Session.state.item_count(gift.id) != bag.get(gift.id, 0) + gift.qty:
			_fail("The gift %s did not arrive" % gift.id)
	var level: int = Session.state.dragon(id).level
	if not gifts.is_empty() and level == before.level and Session.state.dragon(id).xp <= before.xp:
		_fail("The dragon learned nothing from its new form")
	# EXP của quà có thể nâng cấp ngay, khi đó chỉ số cao hơn lời hứa.
	for stat: String in StatRules.SPLIT if level == before.level else [] as Array[String]:
		var promised: int = StatRules.evolved(before, node, stat)
		var given: int = StatRules.total(Session.state.dragon(id).stats, stat)
		if absi(promised - given) > (0 if StatRules.is_exact(before, stat) else 3):
			_fail("The screen promised %d %s, the server gave %d" % [promised, stat, given])
	await _until(func() -> bool: return Router.current() == "evolved", "The new form was not revealed")
	await _wait(0.5)
	await _shot("evolve_cocoon")
	await _wait(1.0)
	await _shot("evolve_burst")
	await _until(func() -> bool: return not (Router.top() as EvolveReveal)._tween.is_running(), "The reveal did not end")
	await _shot("evolve_reveal")
	await _press(I18n.t("ui.reveal.profile"))
	await _wait(0.6)
	await _shot("evolve_done")
	await _press(I18n.t("ui.dprof.tab.overview"))
	await _wait(0.3)
	await _shot("evolve_profile")
	Router.clear()
	Router.open("codex")
	await _wait(0.2)
	await _press(I18n.t("ui.codex.tab.forms"))
	await _wait(0.3)
	await _press_named(EvolutionRules.name_of(Session.state.dragon(id).form))
	await _wait(0.8)
	await _shot("evolve_codex")
	Router.clear()
	await _wait(0.5)
	await _shot("evolve_island")
	if (_find(func(node: Node) -> bool: return node is IslandScene) as IslandScene)._cocoons.over(id) != null:
		_fail("The cocoon should be gone once the new form is out")


func _study() -> void:
	var dragon: DragonState = Session.state.dragons[0]
	Router.open("dragon", {"id": dragon.id, "tab": "genes"})
	await _wait(0.5)
	await _shot("gene_tab")
	if GeneRules.value(dragon, "hp") < 0 or GeneRules.value(dragon, "production") < 0:
		_fail("A grown dragon that was not bred here has no secret potential")
	await _press(I18n.t("ui.gene.study"))
	await _wait(0.3)
	await _shot("gene_locked")
	await _press_dialog(I18n.t("ui.btn.cancel"))
	Session.send(ResearchRules.START, "", "slot=0&tech=TEC_006&level=1")
	await _until(func() -> bool: return not ResearchRules.slots(Session.state)[0].is_idle(), "Research did not start")
	Session.send(ResearchRules.FINISH, "", "slot=0")
	await _until(func() -> bool: return ResearchRules.total(GeneRules.LEVEL, Session.state) == 1, "Gene research did not finish")
	await _press(I18n.t("ui.gene.study"))
	await _wait(0.3)
	await _press_named(GeneRules.name_of("horn"))
	await _wait(0.3)
	await _shot("gene_pick")
	var food: int = Session.state.balance("food")
	var price: int = GeneRules.cost("horn", Session.state)["food"]
	await _press_dialog(I18n.t("ui.gene.study_ok"))
	await _until(func() -> bool: return Session.state.gene_studies.has(dragon.id), "The study did not start")
	var study: GeneRules.Study = Session.state.gene_studies[dragon.id]
	if study.gene != "horn" or absi(food - price - Session.state.balance("food")) > price / 4 or absi(study.end_at - Session.server_now() - GeneRules.seconds("horn")) > 5:
		_fail("The screen promised another price or time than the server took")
	await _wait(0.4)
	await _shot("gene_running")
	Router.clear()
	await _wait(0.3)


## Ẩn một con rồng rồi cho hiện lại: đảo dựng đúng những con được chọn, mỗi cá thể một con.
func _choose_shown() -> void:
	var island: IslandScene = _find(func(node: Node) -> bool: return node is IslandScene)
	var home: Array[DragonState] = Session.state.dragons.filter(func(dragon: DragonState) -> bool: return not ExpeditionRules.is_away(dragon))
	if island._dragons.size() != mini(home.size(), HerdShow.most()):
		_fail("The island shows %d of %d dragons" % [island._dragons.size(), home.size()])
	var id: String = island._dragons.keys()[0]
	var title: String = Session.state.dragon(id).display_name(I18n.locale)
	await _press(I18n.t("ui.show.open"))
	await _wait(0.4)
	await _shot("show_all")
	await _press_named("%s, %s" % [title, I18n.t("ui.show.on")])
	await _wait(0.3)
	await _shot("show_hidden")
	Router.back()
	await _wait(0.3)
	if island._dragons.has(id):
		_fail("A hidden dragon is still on the island")
	await _press(I18n.t("ui.show.open"))
	await _wait(0.3)
	await _press_named("%s, %s" % [title, I18n.t("ui.show.off")])
	await _wait(0.2)
	await _press(I18n.t("ui.show.auto"))
	Router.back()
	await _wait(0.3)
	if not island._dragons.has(id):
		_fail("The dragon did not come back out")


## Đàn rồng tự ăn: chỉnh hai mức rồi lưu, tắt rồi bật lại.
func _auto_feed() -> void:
	for dragon: DragonState in Session.state.dragons:
		if dragon.satiety < Session.state.feed_below:
			_fail("%s is hungry with food in store" % dragon.id)
	Router.open("dragons")
	await _wait(0.4)
	await _shot("feed_list")
	await _press(I18n.t("ui.feed.open_on"))
	await _wait(0.4)
	await _shot("feed")
	var slider: HSlider = _find(func(node: Node) -> bool: return node is HSlider)
	await _tap(slider.get_global_rect().get_center() + Vector2(slider.size.x * 0.47, 0))
	await _wait(0.2)
	await _shot("feed_changed")
	await _press(I18n.t("ui.feed.save"))
	await _until(func() -> bool: return Session.state.feed_below == 50 and Session.state.feed_to == 75, "The feeding levels were not saved")
	await _wait(0.4)
	await _press(I18n.t("ui.feed.open_on"))
	await _wait(0.4)
	var toggle: ToggleSwitch = _find(func(node: Node) -> bool: return node is ToggleSwitch)
	await _tap(toggle.get_global_rect().get_center())
	await _wait(0.3)
	await _shot("feed_off")
	await _press(I18n.t("ui.feed.save"))
	await _until(func() -> bool: return not Session.state.feed_enabled, "Automatic feeding was not switched off")
	await _wait(0.4)
	await _shot("feed_list_off")
	Router.clear()
	await _nourish()


## Đổi thức ăn lấy EXP trong hồ sơ rồng cho tới khi lên một cấp.
func _nourish() -> void:
	var ready: Array[DragonState] = Session.state.dragons.filter(func(one: DragonState) -> bool:
		return FeedRules.nourish_block(one).is_empty() and FeedRules.nourish_cost(one, 1) <= Session.state.balance("food"))
	if ready.is_empty():
		_fail("No dragon can be nourished")
		return
	var dragon: DragonState = ready[0]
	var level: int = dragon.level
	var cost: int = FeedRules.nourish_cost(dragon, 1)
	Router.open("dragon", {"id": dragon.id})
	await _wait(0.4)
	await _shot("nourish_profile")
	await _press(I18n.t("ui.nourish.open"))
	await _wait(0.4)
	await _shot("nourish")
	await _press_dialog(I18n.t("ui.nourish.step", {"n": str(level + 1), "food": I18n.number(cost)}))
	await _until(func() -> bool: return Session.state.dragon(dragon.id).level == level + 1, "Extra food did not raise the dragon")
	await _wait(0.4)
	await _shot("nourish_level")
	Router.clear()


func _open_more(id: String) -> void:
	Router.clear()
	Router.open("dragon", {"id": id})
	await _wait(0.6)
	await _press(I18n.t("ui.dprof.more"))
	await _wait(0.3)


## Chạm biển ở bãi biển rồi mở rộng đảo. Việc này dài 30 phút nên đảo lớn chỉ được dựng thử để chụp.
func _expand() -> void:
	Router.clear()
	var card: BottomCard = _find(func(node: Node) -> bool: return node is BottomCard)
	card.close()
	var camera: IslandCamera = get_viewport().get_camera_3d()
	var edge: Vector3 = Vector3(32, 0, -(16 - LandEdge.OUT))
	camera.focus_on(edge, 50.0)
	await _wait(0.8)
	await _shot("land_sign")
	await _tap(camera.unproject_position(edge + Vector3(0, 1.2, 0)))
	await _wait(0.4)
	await _shot("land_ask")
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.land.expand"))
	await _until(func() -> bool: return Session.state.land_ends_at > 0, "The island does not grow")
	if Session.state.balance("gold") != gold - LandRules.next(Session.state).cost["gold"]:
		_fail("Growing the island has its price")
	await _wait(0.3)
	await _shot("land_working")
	Router.clear()
	camera.focus_on(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE)
	await _wait(0.8)
	await _shot("land_frame")
	var island: IslandScene = _find(func(node: Node) -> bool: return node is IslandScene)
	var step: int = Session.state.land_step
	for size: int in [1, 4] as Array[int]:
		Session.state.land_step = size
		island._on_state(Session.state)
		camera.focus_on(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE * 2)
		await _wait(0.8)
		await _shot("land_%d" % LandRules.grid(Session.state))
	Session.state.land_step = step
	island._on_state(Session.state)
	# Nhìn từ xa thì bong bóng dạt khỏi nhà của nó: chạm đúng bong bóng vẫn phải thu hoạch.
	camera.focus_on(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE)
	await _wait(0.6)
	var id: String = island._bubbles.keys()[0]
	await _tap(island._bubbles[id])
	await _until(func() -> bool: return not island._bubbles.has(id), "Tapping a harvest bubble did nothing")


## Thủ lĩnh đi dạo trên đảo: ghé vuốt một con rồng rảnh, chạm vào thì mở hồ sơ.
func _meet_leader() -> void:
	Router.clear()
	await _wait(0.3)
	var people: IslandPeople = _find(func(node: Node) -> bool: return node is IslandPeople)
	var camera: IslandCamera = _find(func(node: Node) -> bool: return node is IslandCamera)
	people.leader.stop()
	people._rest.stop()
	var idle: Array = people._dragons.values().filter(func(view: DragonView) -> bool: return view.is_idle())
	if not idle.is_empty():
		var friend: DragonView = idle[0]
		friend._rest.start(20.0)
		var beside: Vector3 = friend.position + Vector3(friend.arm_length(), 0, 0)
		if people._paths.is_free(IslandPaths.cell_of(beside)):
			people.leader.position = beside
			camera.focus_on(friend.position, IslandCamera.NEAR_DISTANCE)
			await _wait(0.6)
			# stop() chỉ dừng bước chân. Phát lại pet khi đang vuốt con khác sẽ nối tiếp clip cũ.
			await _until(func() -> bool: return not people.leader.model.is_acting() and friend.can_be_petted(), "The leader and dragon were never ready to pet")
			if _failed:
				return
			friend._rest.start(20.0)
			people.leader.stop()
			people._rest.stop()
			people.leader.position = friend.position + Vector3(friend.arm_length(), 0, 0)
			people._pet(friend.dragon_id)
			var clips: AnimationPlayer = people.leader.model.clips()
			if clips.current_animation != "pet" or not is_zero_approx(clips.current_animation_position) or friend.clips().current_animation != "happy":
				_fail("The leader and dragon did not start a new petting gesture together")
				return
			await _wait(0.8)
			await _shot("leader_pet")
			if clips.current_animation != "pet":
				_fail("The leader stopped petting the dragon too soon")
				return
	# Ra chỗ trống. Thủ lĩnh nhường cú chạm cho rồng đi ngang sau lưng, nên có ai ở đó thì đổi chỗ khác.
	var middle: Vector2i = IslandPaths.cell_of(camera._focus)
	var mark: WorldTarget = people.leader.find_children("*", "WorldTarget", false, false)[0]
	var at: Vector2 = Vector2.ZERO
	var clear: bool = false
	for x: int in range(-8, 9):
		var cell: Vector2i = middle + Vector2i(x, -5)
		if clear or not (people._paths.is_free(cell) and people._paths.is_free(cell + Vector2i(0, 1)) and people._paths.is_free(cell + Vector2i(1, 1))):
			continue
		people.leader.stop()
		people._rest.stop()
		people.leader.position = RoadView.middle(cell)
		camera.focus_on(people.leader.position, IslandCamera.NEAR_DISTANCE)
		await _wait(0.6)
		# Bản đảo mới tới giữa chừng có thể cho thủ lĩnh đi tiếp, nên chạm đúng chỗ đang đứng.
		at = camera.unproject_position(people.leader.position + Vector3(0, 0.7, 0))
		clear = camera._target_at(at) == mark
	if not clear:
		_fail("Nowhere to tap the leader: %s is in the way" % camera._target_at(at))
	await _tap(at)
	await _until(func() -> bool: return Router.is_open("leader"), "Tapping the leader did not open their profile")
	await _wait(0.3)
	Router.clear()
	# Nhìn cả đảo thì chạm trúng rồng không mở thẻ rồng, chạm nền thì phóng vào khu đó (UX10 §2).
	camera.focus_on(IslandCamera.CENTER, IslandCamera.FAR_DISTANCE)
	await _wait(0.7)
	var small: DragonView = people._dragons.values()[0]
	if not camera.is_overview() or camera._target_at(camera.unproject_position(small.position + Vector3(0, 0.6, 0))) == small._target:
		_fail("A dragon took the tap while the whole island was in view")
	var open: Vector2 = camera.unproject_position(IslandCamera.CENTER)
	for step: int in 40:
		if camera._target_at(open) == null:
			break
		open += Vector2(0, 8)
	await _wait(1.1)
	await _tap(open)
	await _wait(0.7)
	if camera.is_overview():
		_fail("Tapping the ground did not zoom into that part of the island")
	await _shot("zoomed_in")
	await _nest_scenes(camera)
	await _island_rests()
	camera.focus_on(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
	await _wait(0.6)


## Màn lớn che đảo thì đảo thôi vẽ và hiện hình chụp; đóng màn thì đảo sống lại.
func _island_rests() -> void:
	var still: StillIsland = _find(func(node: Node) -> bool: return node is StillIsland)
	Router.open("bag")
	await _until(func() -> bool: return get_viewport().disable_3d, "The island is still drawn behind the bag", 5)
	await _wait(0.5)
	await _shot("island_rests")
	Router.back()
	await _wait(0.3)
	if get_viewport().disable_3d or still.is_still() or not still._objects.can_process():
		_fail("The island did not wake up after the bag closed")
	# Mở rồi đóng ngay, trước khi kịp chụp xong.
	Router.open("bag")
	Router.back()
	await _wait(0.5)
	if get_viewport().disable_3d or not still._objects.can_process():
		_fail("A window closed at once left the island asleep")
	await _shot("island_awake")


## Bắt đầu lai thì bố mẹ tới cạnh tổ, có trứng thì trứng nằm trong ổ. Việc lai giả vì chờ lai thật quá lâu.
func _nest_scenes(camera: IslandCamera) -> void:
	var scenes: NestScenes = _find(func(node: Node) -> bool: return node is NestScenes)
	var state: IslandState = Session.state
	var pair: Array[DragonView] = []
	for dragon: DragonState in state.dragons:
		var view: DragonView = scenes._dragons.get(dragon.id)
		if pair.size() < 2 and view != null and view.mood == MoodRules.Mood.FREE and dragon.age == DragonState.Age.ADULT:
			pair.append(view)
	if pair.size() < 2:
		_fail("Nobody is free to become a parent")
		return
	var job: JobState = JobState.new()
	job.id = "walk"
	job.kind = JobState.Kind.BREED
	job.parent_ids = [pair[0].dragon_id, pair[1].dragon_id]
	camera.focus_on(scenes._paths.before(scenes._nest, 0.0), IslandCamera.NEAR_DISTANCE)
	var near: NearSounds = _find(func(node: Node) -> bool: return node is NearSounds)
	var heard: PackedStringArray = []
	near.heard.connect(func(sound: String) -> void: heard.append(sound))
	state.jobs.append(job)
	scenes.refresh(state)
	await _until(func() -> bool:
		# Đảo mới từ máy chủ không có việc giả này, nên gắn lại.
		if not Session.state.jobs.has(job):
			Session.state.jobs.append(job)
			scenes.refresh(Session.state)
		return scenes.has_node("Ring0"), "The parents did not meet at the nest", 25)
	await _wait(0.5)
	await _shot("nest_bond")
	if not (heard.has("paw") or heard.has("stomp") or heard.has("slither")):
		_fail("Nobody heard the parents walk to the nest: %s" % heard)
	if pair[0].position.distance_to(pair[1].position) > pair[0].closeness(pair[1]) * 1.6:
		_fail("The parents are too far apart to touch noses")
	# Máy chủ có thể vừa gửi bản đảo mới không có việc lai giả này, nên đưa lại vào bản đang dùng.
	state = Session.state
	if not state.jobs.has(job):
		state.jobs.append(job)
		scenes.refresh(state)
	state.jobs.erase(job)
	state.eggs.append(EggState.new())
	scenes.refresh(state)
	state.eggs.pop_back()
	await _wait(4.0)
	if not scenes.showing_egg:
		_fail("The new egg is not in the nest")
	await _shot("nest_egg")
	scenes.refresh(state)


## Nhà chính rồi thủ lĩnh lên cấp trong lúc một màn đang mở: về đảo mới mừng, lần lượt từng cái, vẫn chạm được đảo.
func _level_up() -> void:
	var banner: LevelBanner = _find(func(node: Node) -> bool: return node is LevelBanner)
	var before: IslandState = IslandState.new()
	before.account.hq_level = Session.state.account.hq_level - 1
	before.account.leader_level = Session.state.account.leader_level - 1
	Router.open("bag")
	banner.follow(before, Session.state)
	await _wait(0.3)
	if banner.visible:
		_fail("The level banner covers an open screen")
	Router.clear()
	await _until(func() -> bool: return banner.is_visible_in_tree(), "The Main Hall level was not celebrated")
	await _wait(0.4)
	await _shot("level_hall")
	banner._close()
	await _wait(0.3)
	if not banner.is_visible_in_tree():
		_fail("The leader level was not celebrated after the Main Hall")
	await _wait(0.6)
	await _shot("level_leader")
	await _until(func() -> bool: return not banner.visible, "The level banner did not go away")


## Rồng giúp thợ nâng Nhà chính: giờ xong đúng như màn đã hứa, gọi về thì thợ làm tiếp.
func _help_builders() -> void:
	var hall: BuildingState = Session.state.building_of_type(IslandState.HQ)
	# Thẻ nông trại còn mở có thể che Nhà chính khi chữ dài.
	await _press_named(I18n.t("ui.btn.close"))
	await _wait(0.3)
	await _tap_view(IslandState.HQ)
	await _wait(0.4)
	await _press(I18n.t("ui.btn.upgrade"))
	await _until(func() -> bool: return Session.state.construction_job(hall.id) != null, "The main hall upgrade did not start")
	await _wait(0.3)
	await _shot("help_card")
	await _press(I18n.t("ui.work.help_build"))
	await _wait(0.4)
	await _shot("help_pick")
	var dragon: DragonState = WorkRules.candidates(hall.id, Session.state, true)[0]
	var alone: int = Session.state.construction_job(hall.id).end_at
	var promised: int = WorkRules.end_with(Session.state.construction_job(hall.id), dragon, Session.server_now(), Session.state)
	await _press(I18n.t("ui.work.start"))
	await _until(func() -> bool: return Session.state.work_projects.has(hall.id), "The dragon did not help")
	var end: int = Session.state.construction_job(hall.id).end_at
	if end >= alone or absi(end - promised) > 3:
		_fail("The screen promised %d, the server plans %d, alone %d" % [promised, end, alone])
	await _wait(0.4)
	await _shot("help_busy")
	Router.clear()
	await _wait(0.3)
	if _find(_is_button.bind(I18n.t("ui.bld.cancel"))) == null:
		await _tap_view(IslandState.HQ)
		await _wait(0.4)
	await _shot("help_named_card")
	var one: int = Session.state.construction_job(hall.id).end_at - Session.server_now()
	await _press_named(I18n.t("ui.crew.more"))
	await _until(func() -> bool: return Session.state.work_crews.get(hall.id, 1) == 2, "The second builder did not come")
	var two: int = Session.state.construction_job(hall.id).end_at - Session.server_now()
	if absi(two - one * 100 / 165) > 4:
		_fail("Two builders should need %d seconds, not %d" % [one * 100 / 165, two])
	await _wait(0.3)
	await _shot("crew_two")
	var people: IslandPeople = _find(func(node: Node) -> bool: return node is IslandPeople)
	if people._builders.size() != 2:
		_fail("Two builders should be on the island, not %d" % people._builders.size())
	await _press_named(I18n.t("ui.crew.less"))
	await _until(func() -> bool: return Session.state.work_crews.is_empty(), "The second builder did not leave")
	await _wait(0.2)
	var kept: int = Session.state.construction_job(hall.id).end_at - Session.server_now()
	await _press_named(I18n.t("ui.crew.pause"))
	await _until(func() -> bool: return Session.state.work_pauses.has(hall.id) and Session.state.work_projects.is_empty(), "The step was not paused")
	await _wait(0.5)
	await _shot("crew_paused")
	if not people._builders.is_empty():
		_fail("The builders stayed on paused work")
	if not Settings.reduced_motion and people.get_children().filter(func(node: Node) -> bool: return node is PersonView and (node as PersonView).model.rest == &"rest").is_empty():
		_fail("The builder did not sit down when the work paused")
	Router.open("queue")
	await _wait(0.4)
	await _shot("crew_paused_queue")
	Router.clear()
	await _wait(0.3)
	if _find(_is_button.bind(I18n.t("ui.crew.resume"))) == null:
		await _tap_view(IslandState.HQ)
		await _wait(0.4)
	await _press(I18n.t("ui.crew.resume"))
	await _until(func() -> bool: return Session.state.work_pauses.is_empty(), "The step did not go on")
	var again: int = Session.state.construction_job(hall.id).end_at - Session.server_now()
	if again < kept - 3:
		_fail("Pausing should not save time: %d became %d" % [kept, again])
	Session.send(WorkRules.HELP, hall.id, "dragon=" + dragon.id)
	await _until(func() -> bool: return Session.state.work_projects.has(hall.id), "The dragon did not help again")
	Router.open("dragon", {"id": dragon.id})
	await _wait(0.6)
	await _press(I18n.t("ui.work.recall"))
	await _until(func() -> bool: return Session.state.work_projects.is_empty() and Session.state.dragon(dragon.id).task == null, "The builder dragon did not come home")
	Session.send(BuildRules.CANCEL, "", "job_id=%s&preview_id=local" % Session.state.construction_job(hall.id).id)
	await _until(func() -> bool: return Session.state.construction_job(hall.id) == null, "The upgrade was not cancelled")
	Router.clear()


## Một đợt bão thật từ lúc chăm lõi tới lúc chống xong. Rồng chăm lõi 15 giây, bão báo trước 15 giây.
func _storm() -> void:
	await _wait(1.0)
	Router.clear()
	await _wait(0.3)
	await _tap_view(IslandState.HQ)
	await _wait(0.3)
	await _shot("storm_card")
	await _press(I18n.t("ui.core.title"))
	await _wait(0.3)
	await _shot("storm_calm")
	await _press(I18n.t("ui.core.tend"))
	await _until(func() -> bool: return _core_phase() == CoreRules.Phase.TENDING, "Tending did not start")
	await _wait(0.4)
	await _shot("storm_tending")
	if Session.state.core.tender_id.is_empty() or Session.state.dragon(Session.state.core.tender_id).task == null:
		_fail("The picked dragon should be tending")
	await _until(func() -> bool: return _core_phase() == CoreRules.Phase.WARNING, "No warning came", 25)
	await _wait(1.4)
	await _shot("storm_warning")
	Router.clear()
	await _until(func() -> bool: return _core_phase() == CoreRules.Phase.STORM, "No storm came", 25)
	await _wait(2.0)
	await _shot("storm_island")
	if AudioManager._sea.stream != AudioManager._music_stream("storm"):
		_fail("The wind should be heard while the storm rages")
	if _todo_item(TodoRules.Kind.STORM) == null:
		_fail("The storm should be the first thing to do")
	Router.open("core")
	await _wait(0.3)
	await _shot("storm_team")
	var gold: int = Session.state.balance("gold")
	await _press(I18n.t("ui.core.defend"))
	await _until(func() -> bool: return Router.current() == "battle", "The storm battle did not open")
	await _wait(1.5)
	await _shot("storm_battle")
	Router.back()
	await _wait(0.3)
	await _press(I18n.t("ui.btn.close"))
	await _wait(0.3)
	await _shot("storm_recovery")
	if _core_phase() != CoreRules.Phase.RECOVERY or not Session.state.core.last_result in ["won", "lost"] or Session.state.balance("gold") != gold:
		_fail("The storm should be over with no reward")
	Router.clear()


static func _core_phase() -> CoreRules.Phase:
	return CoreRules.phase(Session.state, Session.server_now())


func _expedition() -> void:
	await _wait(1.0)
	Router.clear()
	await _wait(0.3)
	await _shot("world_island")
	if _todo_item(TodoRules.Kind.EXPEDITION) == null:
		_fail("An idle dragon and a known site should be on the to-do list")
	await _press_named(I18n.t("ui.hud.main.world"))
	await _wait(0.4)
	await _shot("world_map")
	if AudioManager.current_track() != "explore":
		_fail("The map should have its own music")
	var trip: WorldState.Flight = Session.state.world.last_return
	if trip == null or trip.stage_id != ExpeditionRules.GUARDS["POI_020"] or trip.battle == null:
		_fail("Yesterday's practice fight should be the latest return, with its replay")
		return
	await _press(I18n.t("ui.world.tab.teams", {"n": "0"}))
	await _wait(0.2)
	await _shot("world_last_return")
	await _press(I18n.t("ui.replay.again"))
	await _until(func() -> bool: return Router.current() == "battle", "The practice fight could not be watched")
	await _wait(1.0)
	await _shot("world_battle")
	Router.back()
	await _wait(0.2)
	await _press(I18n.t("ui.btn.close"))
	await _wait(0.2)
	if AudioManager.current_track() != "explore":
		_fail("The map should have its own music again after a battle")
	await _press(I18n.t("ui.world.tab.place"))
	# Bản đồ kéo được, và nút Về bến đưa về chỗ cũ.
	var map: WorldMap = _find(func(node: Node) -> bool: return node is WorldMap)
	var middle: Vector2 = map.get_global_rect().get_center()
	map.look_at_point(WorldMap.place(Vector2(16, 4)))
	await _wait(0.2)
	await _press(I18n.t("ui.world.home"))
	await _wait(0.2)
	var home: Vector2 = map.view().position
	if not map.view().has_point(WorldMap.place(WorldCatalog.p2().poi(WorldCatalog.HOME).cell)) or _find(_is_button.bind(I18n.t("ui.world.home"))) != null:
		_fail("Going home should show the harbour and put the button away")
	await _drag(middle + Vector2(150, 60), middle - Vector2(150, 60))
	await _wait(0.5)
	if map.view().position.distance_to(home) < 60.0:
		_fail("Dragging did not move the map")
	await _shot("world_dragged")
	await _press(I18n.t("ui.world.whole"))
	await _wait(0.4)
	await _shot("world_whole")
	await _press_named(I18n.t("res.food"))
	await _wait(0.2)
	await _shot("world_filter")
	var sheet: Control = (_find(func(node: Node) -> bool: return node is WorldMarker) as Control).get_parent()
	await _tap(sheet.get_global_transform() * WorldMap.place(WorldCatalog.p2().poi("POI_003").cell))
	await _wait(0.4)
	if map.is_overview() or not map.view().has_point(WorldMap.place(WorldCatalog.p2().poi("POI_003").cell)):
		_fail("Tapping the overview should zoom in there")
	for wide: bool in [true, false]:
		var from: float = 200.0 if wide else 60.0
		var to: float = 60.0 if wide else 200.0
		for finger: int in 2:
			_touch(finger, middle + Vector2(from * (finger * 2 - 1), 0), true)
		await _wait(0.1)
		for finger: int in 2:
			_move(finger, middle + Vector2(from * (finger * 2 - 1), 0), middle + Vector2(to * (finger * 2 - 1), 0))
			await _wait(0.1)
		for finger: int in 2:
			_touch(finger, middle + Vector2(to * (finger * 2 - 1), 0), false)
		await _wait(0.3)
		if map.is_overview() != wide:
			_fail("Pinching should switch between the overview and the map")
	await _trip("POI_001", ExpeditionRules.GATHER)
	await _trip("POI_003", ExpeditionRules.SCOUT)
	map = _find(func(node: Node) -> bool: return node is WorldMap)
	map.look_at_point(WorldMap.place(Vector2(16, 4)))
	await _wait(0.2)
	await _shot("world_far")
	map.look_at_point(WorldMap.place(Vector2(27, 4)))
	await _wait(0.2)
	await _shot("world_farthest")
	# Đường nhiều chặng: số trên bản đồ, và hai vòng tầm bay quanh bến.
	map._sheet.show_state(Session.state, "POI_005")
	map.centre_on("POI_020")
	await _wait(0.2)
	await _shot("world_legs")
	map.look_at_point(WorldMap.place(Vector2(6, 8)))
	await _wait(0.2)
	await _shot("world_rings")
	await _flights()


## Về đảo thì đội vừa về hạ cánh; gửi đội khác rồi về đảo thì thấy nó cất cánh.
func _flights() -> void:
	Router.clear()
	await _in_flight("landing", 2.5)
	await _press_named(I18n.t("ui.hud.main.world"))
	await _wait(0.4)
	var map: WorldMap = _find(func(node: Node) -> bool: return node is WorldMap)
	map.centre_on("POI_001")
	await _wait(0.2)
	var marker: WorldMarker = _find(func(node: Node) -> bool: return node is WorldMarker and (node as WorldMarker).poi.id == "POI_001")
	await _tap(marker.get_global_rect().get_center())
	await _wait(0.2)
	await _press(I18n.t("ui.world.choose." + ExpeditionRules.GATHER))
	await _until(func() -> bool: return _find(_is_button.bind(I18n.t("ui.world.send"))) != null, "The server gave no quote")
	await _press(I18n.t("ui.world.send"))
	await _until(func() -> bool: return Session.state.world.missions.size() == 1 and Router.current() == "world", "The team did not leave")
	if _failed:
		return
	Router.clear()
	await _in_flight("leaving", 0.9)


func _in_flight(shot: String, seconds: float) -> void:
	var flights: TripFlights = _find(func(node: Node) -> bool: return node is TripFlights)
	await _until(func() -> bool: return flights.get_child_count() > 0, "Nobody is seen " + shot, 3)
	await _wait(seconds)
	await _shot("trip_" + shot)
	await _until(func() -> bool: return flights.get_child_count() == 0, "The flight scene never ends")
	await _wait(0.2)
	for dragon: DragonState in Session.state.dragons:
		var view: DragonView = _find(func(node: Node) -> bool: return node is DragonView and (node as DragonView).dragon_id == dragon.id)
		if view != null and (not view.visible or ExpeditionRules.is_away(dragon)):
			_fail("Dragons at home should stand on the island, and only they")


## Gửi một chuyến bằng cú chạm, xem đoàn đang bay rồi gọi về. Tới bến là rồng rảnh lại.
func _trip(id: String, job: String) -> void:
	var map: WorldMap = _find(func(node: Node) -> bool: return node is WorldMap)
	map.centre_on(id)
	await _wait(0.2)
	var marker: WorldMarker = _find(func(node: Node) -> bool: return node is WorldMarker and (node as WorldMarker).poi.id == id)
	await _tap(marker.get_global_rect().get_center())
	await _wait(0.2)
	await _shot("world_pick_" + job)
	await _press(I18n.t("ui.world.choose." + job))
	await _until(func() -> bool: return _find(_is_button.bind(I18n.t("ui.world.send"))) != null, "The server gave no quote")
	await _wait(0.2)
	await _shot("world_team_" + job)
	var quote: WorldState.Flight = Session.state.world.preview
	if quote.poi_id != id or (quote.cargo > 0) != (job == ExpeditionRules.GATHER):
		_fail("The quote is not for " + id)
	await _press_through_update(I18n.t("ui.world.send"))
	await _until(func() -> bool: return Session.state.world.missions.size() == 1 and Router.current() == "world", "The team did not leave")
	if _failed:
		return
	map = _find(func(node: Node) -> bool: return node is WorldMap)
	map.set_overview(true)
	await _wait(0.2)
	await _press_named(I18n.t("ui.world.filter_mine"))
	await _wait(0.2)
	await _shot("world_mine_" + job)
	if not is_equal_approx(map._markers[id].modulate.a, 1.0) or map._markers["POI_002"].modulate.a > 0.5:
		_fail("Only the place my team flies to should stay bright")
	map.set_overview(false)
	await _wait(0.2)
	await _wait(1.2)
	await _shot("world_flying_" + job)
	var flight: WorldState.Flight = Session.state.world.missions[0]
	var dragon: DragonState = Session.state.dragon(flight.dragon_ids[0])
	if flight.cargo != quote.cargo or flight.home_at - flight.start_at != quote.home_at - quote.start_at:
		_fail("The server sent another flight than the one shown")
	if PveRules.blocked_key(dragon, Session.server_now()) != "ui.prep.reason.away" or _find(func(node: Node) -> bool: return node is DragonView) != null:
		_fail("A dragon on an expedition must not be on the island or free to fight")
	if job == ExpeditionRules.GATHER:
		await _other_site(id)
	await _press(I18n.t("ui.world.recall"))
	await _wait(0.3)
	await _shot("world_recall_" + job)
	await _press_dialog(I18n.t("ui.world.recall"))
	await _until(func() -> bool: return Session.state.world.missions.is_empty(), "The recalled team did not land")
	if ExpeditionRules.is_away(Session.state.dragon(dragon.id)) or Session.state.world.last_return.id != flight.id:
		_fail("The dragon should be free again")
	await _wait(0.3)


## Mỏ đã có đoàn thì màn chỉ sang mỏ cùng loại. Đảo thử chỉ biết một mỏ nên tạm mở thêm trong ảnh chụp của client.
func _other_site(id: String) -> void:
	var state: IslandState = Session.state
	var level: int = state.account.hq_level
	var known: Dictionary = state.world.discovered.duplicate()
	state.account.hq_level = 13
	for poi: WorldCatalog.Poi in WorldCatalog.p2().pois:
		state.world.discovered[poi.id] = true
	var other: WorldCatalog.Poi = ExpeditionRules.site_for(state.world.missions[0].resource, state, Session.server_now(), id)
	var screen: WorldScreen = _find(func(node: Node) -> bool: return node is WorldScreen)
	screen._pick(id)
	await _wait(0.2)
	await _shot("world_instead")
	await _press(I18n.t("ui.world.instead", {"place": ExpeditionRules.name_of(other, state)}))
	await _wait(0.2)
	await _shot("world_instead_gone")
	if screen._picked != other.id:
		_fail("The button did not lead to the other site")
	state.account.hq_level = level
	state.world.discovered.assign(known)
	screen._pick(id)
	screen._set_tab(WorldScreen.TEAMS)
	await _wait(0.2)


func _until(done: Callable, message: String, seconds: int = 15) -> void:
	# Đếm theo giờ của engine như Timer của game: máy chậm thì giờ này trôi chậm hơn giờ thật.
	var left: float = seconds
	while not _failed and not done.call():
		await get_tree().process_frame
		left -= get_process_delta_time()
		if left < 0.0:
			_fail(message)


func _tap_view(type_id: String) -> void:
	var view: Node3D = _find(func(node: Node) -> bool: return node is BuildingView and (node as BuildingView).type_id == type_id)
	await _tap(get_viewport().get_camera_3d().unproject_position(view.position + Vector3(0, 1, 0)))


func _press(text: String) -> void:
	var button: Button = _find(_is_button.bind(text))
	if button == null:
		_fail("No enabled button: " + text)
		return
	await _tap(await _reach(button, _is_button.bind(text)))


## Máy chủ gửi đảo mới đúng lúc ngón tay đang nhấn: màn không được dựng lại dưới ngón tay làm mất cú chạm.
func _press_through_update(text: String) -> void:
	var at: Vector2 = (_find(_is_button.bind(text)) as Button).get_global_rect().get_center()
	_touch(0, at, true)
	await get_tree().process_frame
	# Lùi số bản thay vì tăng, để bản thật kế tiếp của máy chủ vẫn là bản mới.
	Session.state.revision -= 1
	Session.state_changed.emit(Session.state)
	await get_tree().process_frame
	await get_tree().process_frame
	_touch(0, at, false)
	await get_tree().process_frame


## Nút trong hộp thoại đang mở, khi màn bên dưới có nút trùng chữ.
func _press_dialog(text: String) -> void:
	var screen: GameWindow = _find(func(node: Node) -> bool: return node is GameWindow and (node as GameWindow).is_visible_in_tree())
	var button: Button = _find(_is_button.bind(text), screen._dialog) if screen != null and screen._dialog != null else null
	if button == null:
		_fail("No dialog button: " + text)
		return
	await _tap(await _reach(button, _is_button.bind(text), screen._dialog))


func _press_named(accessible: String) -> void:
	var test: Callable = func(node: Node) -> bool: return node is Button and (node as Button).accessibility_name == accessible
	await _tap(await _reach(_find(test), test))


## Ở cỡ chữ lớn nút có thể đang nằm dưới mép: cuộn tới nó, rồi tìm lại vì màn có thể vừa dựng lại.
func _reach(button: Button, test: Callable, root: Node = _main) -> Vector2:
	if Settings.is_large_text():
		var target: Control = button
		var scroll: ScrollContainer = _scroll_of(target)
		while scroll != null:
			scroll.ensure_control_visible(target)
			await get_tree().process_frame
			await get_tree().process_frame
			if not is_instance_valid(scroll):
				break
			target = scroll
			scroll = _scroll_of(target)
		button = _find(test, root)
	return button.get_global_rect().get_center()


static func _is_button(node: Node, text: String) -> bool:
	var button: Button = node as Button
	return button != null and (button.text == text or button.text.is_empty() and button.accessibility_name == text or button is StageNode and button.name == "Stage" + text) and button.is_visible_in_tree() and not button.disabled


func _find(test: Callable, root: Node = _main) -> Node:
	if test.call(root) == true:
		return root
	for child: Node in root.get_children():
		var found: Node = _find(test, child)
		if found != null:
			return found
	return null


func _tap(at: Vector2) -> void:
	_touch(0, at, true)
	await get_tree().process_frame
	_touch(0, at, false)
	await get_tree().process_frame


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(0, from, true)
	for i: int in 8:
		_move(0, from.lerp(to, i / 8.0), from.lerp(to, (i + 1) / 8.0))
		await get_tree().process_frame
	_touch(0, to, false)
	await get_tree().process_frame


## Chạm đúp vào đất trống đổi mức thu phóng; góc nhìn được giữ cho lần mở sau.
func _double_tap() -> void:
	var camera: IslandCamera = get_viewport().get_camera_3d()
	camera.focus_on(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
	await _wait(0.8)
	var spot: Vector2 = Vector2.ZERO
	for x: int in range(200, 1000, 40):
		if camera._target_at(Vector2(x, 300)) == null:
			spot = Vector2(x, 300)
			break
	var before: float = camera.distance()
	# Bốn sự kiện đi cùng một khung, vì khung hình phần mềm có thể chậm hơn nhịp chạm đúp.
	for pressed: bool in [true, false, true, false] as Array[bool]:
		_touch(0, spot, pressed)
	await _wait(0.8)
	if camera.distance() >= before:
		_fail("A double tap did not zoom in")
	camera.focus_on(IslandCamera.CENTER, IslandCamera.START_DISTANCE)
	await _wait(0.8)


func _pinch() -> void:
	var camera: IslandCamera = get_viewport().get_camera_3d()
	var before: float = camera.distance()
	_touch(0, Vector2(600, 330), true)
	_touch(1, Vector2(680, 330), true)
	for i: int in 6:
		_move(0, Vector2(600 - i * 12, 330), Vector2(588 - i * 12, 330))
		_move(1, Vector2(680 + i * 12, 330), Vector2(692 + i * 12, 330))
		await get_tree().process_frame
	_touch(0, Vector2(528, 330), false)
	_touch(1, Vector2(752, 330), false)
	await get_tree().process_frame
	if camera.distance() >= before:
		_fail("Pinching out did not zoom in")


func _touch(index: int, at: Vector2, pressed: bool) -> void:
	var event: InputEventScreenTouch = InputEventScreenTouch.new()
	event.index = index
	event.position = get_viewport().get_screen_transform() * at
	event.pressed = pressed
	Input.parse_input_event(event)


func _move(index: int, from: Vector2, to: Vector2) -> void:
	var event: InputEventScreenDrag = InputEventScreenDrag.new()
	event.index = index
	event.position = get_viewport().get_screen_transform() * to
	event.relative = to - from
	Input.parse_input_event(event)


func _wait(seconds: float) -> void:
	await get_tree().create_timer(seconds).timeout


static func _scroll_of(node: Node) -> ScrollContainer:
	return LayoutAudit.scroll_of(node)


func _shot(title: String) -> void:
	# Bàn phím ảo cố ý đẩy hộp lên khỏi mép trên.
	if KeyboardLift.simulated_height == 0:
		for flaw: String in LayoutAudit.flaws(_main, title):
			_flaw(flaw)
	if _shots.is_empty():
		return
	await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png("%s/%s.png" % [_shots, title])


func _flaw(message: String) -> void:
	_flaws += 1
	printerr("LAYOUT ", message)


func _fail(message: String) -> void:
	if not _failed:
		_failed = true
		printerr("FAIL ", message)


## Ba lần hủy trong lượt này phải nằm trong lịch sử, mới nhất đứng đầu.
func _refunds() -> void:
	var history: Array[RefundRecord] = HistoryRules.shown(Session.state)
	if history.size() < 3 or history[0].kind != "research":
		_fail("The history should hold the refunds of this walk, newest first")
	Router.open("leader", {"tab": "history"})
	await _wait(0.4)
	await _shot("leader_history")
	await _press(I18n.t("ui.history.group.building"))
	await _wait(0.2)
	await _shot("leader_history_filter")
	Router.clear()

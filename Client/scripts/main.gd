extends Control
## Màn khởi động: đọc cấu hình, xin mã mời khi thiếu, nối máy chủ, rồi mở đảo. Cũng giữ lớp báo mất kết nối.

const ISLAND: PackedScene = preload("res://scenes/IslandScene.tscn")
const BLOCKED_TITLES: Dictionary[String, String] = {
	"CLIENT_UPDATE_REQUIRED": "ui.sys.force_update_title",
	"AUTH_REQUIRED": "ui.sys.auth_required_title",
	"SESSION_IN_USE": "ui.sys.session_in_use_title",
	"SYNC_BLOCKED": "ui.sys.sync_blocked_title",
	"DISCONNECTED": "ui.sys.offline_title",
}
const FADE_SECONDS: float = 0.3
## Mất mạng lâu vẫn tự thử lại trong nền theo nhịp này.
const RETRY_SECONDS: float = 30.0
const BACK_SECONDS: float = 2.0
## Rớt mạng ngắn hơn thế này thì không nói gì (UX04 F-16); dài hơn nhịp nối lại đầu tiên một chút để kịp xong trong im lặng.
const QUIET_SECONDS: float = 2.5
## Lệnh chưa có trả lời sau từng mốc này thì nói đang gửi, rồi nói mạng chậm (UX06 §1).
const WAIT_SECONDS: Array[float] = [1.0, 10.0]
const WAIT_TEXTS: Array[String] = ["ui.sys.sending", "ui.sys.slow"]

@onready var _boot: Control = %Boot
## Logo và khung giấy cho mã mời và báo lỗi; lúc đang tải thì ẩn.
@onready var _boot_center: Control = %Center
@onready var _boot_body: VBoxContainer = %BootBody
@onready var _version: MarginContainer = %Version
@onready var _overlay: Control = %Overlay
@onready var _link_strip: PanelContainer = %LinkStrip

var _config: ServerConfig
var _island: IslandScene
var _picture: BootPicture = BootPicture.new()
var _progress: BootProgress
var _building: bool = false
var _retry: Timer
## Người chơi đã đóng hộp báo mất mạng: hộp không tự bật lại cho tới khi có mạng.
var _dismissed: bool = false
## Người chơi đã thấy báo mất mạng, nên khi có lại phải báo đã nối được.
var _was_lost: bool = false
var _quiet: Timer = Timer.new()
## Số mốc trong [constant WAIT_SECONDS] mà lệnh đang gửi đã vượt qua.
var _waited: int = 0
var _wait: Timer = Timer.new()


func _ready() -> void:
	UiKit.fill(_picture)
	_boot.add_child(_picture)
	_boot.move_child(_picture, 0)
	Session.link_changed.connect(_on_link)
	Session.state_changed.connect(_on_state)
	Session.advanced.connect(_on_advanced)
	Router.exit_requested.connect(_ask_exit)
	I18n.language_changed.connect(func(_locale: String) -> void: _draw_link_strip())
	_retry = Timer.new()
	_retry.wait_time = RETRY_SECONDS
	_retry.timeout.connect(_retry_quietly)
	add_child(_retry)
	_wait.one_shot = true
	_wait.timeout.connect(_on_waited)
	add_child(_wait)
	Session.busy_changed.connect(_on_busy)
	_quiet.one_shot = true
	_quiet.timeout.connect(_on_long_lost)
	add_child(_quiet)
	_draw_version()
	_config = ServerConfig.load_config()
	if _config.ready():
		Session.start(_config)
	else:
		_show_invite("")


func _on_state(_state: IslandState) -> void:
	if _island != null or _building or Session.link == Session.Link.BLOCKED:
		return
	_building = true
	_boot_progress().reach(0.8, "island")
	# Dựng đảo giữ khung hình một lúc, nên để dòng chữ mới kịp hiện ra trước.
	await get_tree().process_frame
	await get_tree().process_frame
	_building = false
	if Session.state == null or Session.link == Session.Link.BLOCKED:
		return
	_island = ISLAND.instantiate()
	add_child(_island)
	move_child(_island, 0)
	_boot_progress().reach(1.0, "island")
	_boot.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if Settings.reduced_motion:
		_close_boot()
		return
	var fade: Tween = create_tween()
	fade.tween_property(_boot, "modulate:a", 0.0, FADE_SECONDS)
	fade.tween_callback(_close_boot)


func _close_boot() -> void:
	_boot.hide()
	UiKit.clear(_boot_body)
	_drop_progress()


func _on_advanced(phase: IslandSocket.Phase) -> void:
	if _island == null:
		if phase == IslandSocket.Phase.OPEN:
			_boot_progress().reach(0.6, "data")
		else:
			_boot_progress().reach(0.4, "connect")


func _on_link(link: Session.Link, code: String) -> void:
	_draw_link_strip()
	match link:
		Session.Link.CONNECTING:
			_boot_progress()
			if not code.is_empty():
				_progress.say_slow()
		Session.Link.BLOCKED:
			if _island == null:
				_draw_boot(I18n.t("ui.launch.error_title"), I18n.error_text(code))
				var actions: HBoxContainer = UiKit.row()
				actions.alignment = BoxContainer.ALIGNMENT_CENTER
				actions.add_child(UiKit.button(I18n.t("ui.godot.change_invite"), _show_invite.bind("")))
				actions.add_child(UiKit.button(I18n.t("ui.btn.retry"), Session.retry_now, "PrimaryButton"))
				_boot_body.add_child(actions)
			else:
				_was_lost = true
				if _is_offline():
					_retry.start()
				if not (_is_offline() and _dismissed):
					_show_blocked()
		Session.Link.RECONNECTING:
			if not _was_lost and _quiet.is_stopped():
				_quiet.start(QUIET_SECONDS)
		Session.Link.ONLINE:
			_retry.stop()
			_quiet.stop()
			_dismissed = false
			_close_dialog()
			if _was_lost:
				_was_lost = false
				_say_back()
	_lock_writes()


## Chỉ là mất mạng: dữ liệu cũ vẫn xem được nên hộp báo đóng được. Các lỗi khác phải xử lý xong mới chơi tiếp.
func _is_offline() -> bool:
	return Session.link == Session.Link.BLOCKED and Session.link_code in ["DISCONNECTED", "SERVER_BUSY"]


func _show_blocked() -> void:
	var title: String = I18n.t(BLOCKED_TITLES.get(Session.link_code, "ui.launch.error_title"))
	var close: String = I18n.t("ui.btn.close") if _is_offline() else ""
	_dialog(title, I18n.error_text(Session.link_code), I18n.t("ui.btn.retry"), _try_again, close, _dismiss)


func _dismiss() -> void:
	_dismissed = true
	_close_dialog()
	_draw_link_strip()


func _retry_quietly() -> void:
	if _is_offline():
		Session.retry_now()


func _try_again() -> void:
	_close_dialog()
	Session.retry_now()


## Thanh tải đang hiện; dựng mới nếu màn khởi động đang hiện thứ khác.
func _boot_progress() -> BootProgress:
	if _progress == null:
		_boot.show()
		UiKit.clear(_boot_body)
		_boot_center.hide()
		_picture.with_logo = true
		_progress = BootProgress.new()
		_picture.add_child(_progress)
	return _progress


func _drop_progress() -> void:
	if _progress != null:
		_progress.queue_free()
		_progress = null


## Góc dưới phải (S01): phiên bản và mã người chơi rút gọn, giữ hai giây để sao chép khi cần hỗ trợ mà chưa vào được đảo.
func _draw_version() -> void:
	var uid: String = VisitLog.last_uid()
	var version: String = str(ProjectSettings.get_setting("application/config/version"))
	if uid.is_empty():
		_version.add_child(_on_sea(UiKit.label(I18n.t("ui.boot.version_only", {"v": version}), "SoftLabel")))
		return
	var copy: HoldButton = HoldButton.new(I18n.t("ui.boot.version", {"v": version, "id": LeaderScreen.short_uid(uid)}), _copy_id.bind(uid))
	copy.theme_type_variation = "GhostButton"
	copy.add_theme_font_size_override("font_size", copy.get_theme_font_size("font_size", "SoftLabel"))
	_version.add_child(_on_sea(copy))


func _copy_id(uid: String) -> void:
	DisplayServer.clipboard_set(uid)
	UiKit.clear(_version)
	_version.add_child(_on_sea(UiKit.label(I18n.t("ui.boot.copied"), "SoftLabel")))


## Chữ trắng viền xanh sẫm, đọc được ngay trên mặt biển.
func _on_sea(node: Control) -> Control:
	for state: String in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"]:
		node.add_theme_color_override(state, Palette.TEXT_SCENE)
	node.add_theme_color_override("font_outline_color", Color(Palette.SEA_DEEP, 0.8))
	node.add_theme_constant_override("outline_size", 6)
	return node


func _draw_boot(title: String, text: String) -> void:
	_boot.show()
	UiKit.clear(_boot_body)
	_drop_progress()
	_picture.with_logo = false
	_boot_center.show()
	_boot_body.add_child(UiKit.label(title, "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if not text.is_empty():
		var words: Label = UiKit.paragraph(text, "SoftLabel", 640)
		words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_boot_body.add_child(words)


## [param typed] giữ chữ vừa nhập khi báo lỗi, để không phải gõ lại từ đầu.
func _show_invite(error: String, typed: PackedStringArray = [",".join(_config.origins), ""], retry_server: bool = false) -> void:
	_draw_boot(I18n.t("ui.godot.invite_title"), I18n.t("ui.godot.saved_note"))
	var server: LineEdit = LineEdit.new()
	server.placeholder_text = I18n.t("ui.godot.server")
	server.text = typed[0]
	server.caret_column = server.text.length()
	server.custom_minimum_size = Vector2(720, 68)
	server.virtual_keyboard_type = LineEdit.KEYBOARD_TYPE_URL
	_boot_body.add_child(server)
	var token: LineEdit = LineEdit.new()
	token.placeholder_text = I18n.t("ui.launch.invite_placeholder")
	token.secret = true
	token.text = typed[1]
	token.custom_minimum_size = Vector2(720, 68)
	token.virtual_keyboard_type = LineEdit.KEYBOARD_TYPE_PASSWORD
	_boot_body.add_child(token)
	if not error.is_empty():
		var words: Label = UiKit.paragraph(error, "ErrorLabel", 640)
		words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_boot_body.add_child(words)
	_boot_body.add_child(UiKit.button(I18n.t("ui.godot.start"), func() -> void: _connect_with(server.text, token.text), "PrimaryButton"))
	# Chọn sẵn ô còn trống; play-android.mjs cũng dựa vào đây để đi tiếp bằng Tab và Enter.
	(server if retry_server or server.text.is_empty() else token).grab_focus()


func _connect_with(server: String, token: String) -> void:
	var code: String = token.strip_edges()
	if server.strip_edges().is_empty():
		_show_invite(I18n.t("ui.godot.server_empty"), ["", token], true)
	elif not _config.set_origins(server):
		_show_invite(I18n.t("ui.godot.server_invalid"), [server, token], true)
	elif not ServerConfig.valid_token(code):
		_show_invite(I18n.t("ui.launch.invite_invalid"), [server, token])
	else:
		_config.token = code
		_config.save()
		Session.start(_config)


func _ask_exit() -> void:
	if _overlay.visible:
		_close_dialog()
		return
	_dialog(I18n.t("ui.exit.title"), I18n.t("ui.exit.body"), I18n.t("ui.btn.stay"), _close_dialog, I18n.t("ui.btn.quit"), get_tree().quit)


func _dialog(title: String, text: String, primary: String, on_primary: Callable, other: String, on_other: Callable) -> void:
	UiKit.clear(_overlay)
	var scrim: ColorRect = ColorRect.new()
	scrim.color = Palette.SCRIM
	UiKit.fill(scrim)
	_overlay.add_child(scrim)
	var content: VBoxContainer = UiKit.column(18)
	content.add_child(UiKit.label(title, "TitleLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var words: Label = UiKit.paragraph(text, "", 560)
	words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	content.add_child(words)
	var actions: HBoxContainer = UiKit.row()
	actions.alignment = BoxContainer.ALIGNMENT_CENTER
	if not other.is_empty():
		actions.add_child(UiKit.button(other, on_other))
	actions.add_child(UiKit.button(primary, on_primary, "PrimaryButton"))
	content.add_child(actions)
	var center: CenterContainer = CenterContainer.new()
	UiKit.fill(center)
	center.add_child(UiKit.panel("WindowPanel", content))
	_overlay.add_child(center)
	_overlay.show()


func _close_dialog() -> void:
	_overlay.hide()
	UiKit.clear(_overlay)


func _on_busy(busy: bool) -> void:
	_wait.stop()
	if busy:
		_wait.start(WAIT_SECONDS[0])
	if _waited > 0:
		_waited = 0
		_draw_link_strip()


func _on_waited() -> void:
	_waited += 1
	if _waited < WAIT_SECONDS.size():
		_wait.start(WAIT_SECONDS[_waited] - WAIT_SECONDS[_waited - 1])
	_draw_link_strip()


func _on_long_lost() -> void:
	if Session.link == Session.Link.RECONNECTING:
		_was_lost = true
		_draw_link_strip()
		_lock_writes()


func _lock_writes() -> void:
	WriteLock.turn(get_tree(), _was_lost and Session.link != Session.Link.ONLINE)


## Dải mảnh ở mép trên: lệnh gửi lâu chưa có trả lời, đang nối lại, hoặc đã mất mạng và hộp báo đã đóng (chạm để mở lại hộp).
func _draw_link_strip() -> void:
	UiKit.clear(_link_strip)
	var closed: bool = _is_offline() and _dismissed
	var waiting: bool = _waited > 0 and Session.link == Session.Link.ONLINE
	_link_strip.visible = closed or waiting or (_was_lost and Session.link == Session.Link.RECONNECTING)
	if closed:
		_link_strip.add_child(UiKit.button(I18n.t("ui.sys.offline_title"), _show_blocked))
	elif waiting:
		_link_strip.add_child(UiKit.label(I18n.t(WAIT_TEXTS[_waited - 1]), "NumberLabel"))
	else:
		_link_strip.add_child(UiKit.label(I18n.t("ui.sys.reconnecting_title") + "…", "NumberLabel"))


func _say_back() -> void:
	UiKit.clear(_link_strip)
	_link_strip.add_child(UiKit.label(I18n.t("ui.banner.online"), "NumberLabel"))
	_link_strip.show()
	await get_tree().create_timer(BACK_SECONDS).timeout
	if Session.link == Session.Link.ONLINE:
		_draw_link_strip()

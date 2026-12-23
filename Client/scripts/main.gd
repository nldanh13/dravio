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

@onready var _boot: Control = %Boot
@onready var _boot_body: VBoxContainer = %BootBody
@onready var _overlay: Control = %Overlay
@onready var _link_strip: PanelContainer = %LinkStrip

var _config: ServerConfig
var _island: IslandScene


func _ready() -> void:
	Session.link_changed.connect(_on_link)
	Session.state_changed.connect(_on_state)
	Router.exit_requested.connect(_ask_exit)
	I18n.language_changed.connect(func(_locale: String) -> void: _draw_link_strip())
	_draw_link_strip()
	_config = ServerConfig.load_config()
	if _config.ready():
		Session.start(_config)
	else:
		_show_invite("")


func _on_state(_state: IslandState) -> void:
	if _island != null or Session.link == Session.Link.BLOCKED:
		return
	_boot.hide()
	_island = ISLAND.instantiate()
	add_child(_island)
	move_child(_island, 0)


func _on_link(link: Session.Link, code: String) -> void:
	_link_strip.visible = link == Session.Link.RECONNECTING
	match link:
		Session.Link.CONNECTING:
			_draw_boot(I18n.t("ui.godot.connecting"), "")
		Session.Link.BLOCKED:
			if _island == null:
				_draw_boot(I18n.t("ui.launch.error_title"), I18n.error_text(code))
				var actions: HBoxContainer = UiKit.row()
				actions.alignment = BoxContainer.ALIGNMENT_CENTER
				actions.add_child(UiKit.button(I18n.t("ui.godot.change_invite"), _show_invite.bind("")))
				actions.add_child(UiKit.button(I18n.t("ui.btn.retry"), Session.retry_now, "PrimaryButton"))
				_boot_body.add_child(actions)
			else:
				_dialog(I18n.t(BLOCKED_TITLES.get(code, "ui.launch.error_title")), I18n.error_text(code), I18n.t("ui.btn.retry"), _retry, "", Callable())
		Session.Link.ONLINE:
			_close_dialog()


func _retry() -> void:
	_close_dialog()
	Session.retry_now()


func _draw_boot(title: String, text: String) -> void:
	_boot.show()
	UiKit.clear(_boot_body)
	_boot_body.add_child(UiKit.label(title, "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	if not text.is_empty():
		var words: Label = UiKit.paragraph(text, "SoftLabel", 640)
		words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_boot_body.add_child(words)


func _show_invite(error: String) -> void:
	_draw_boot(I18n.t("ui.godot.invite_title"), I18n.t("ui.godot.saved_note"))
	var server: LineEdit = LineEdit.new()
	server.placeholder_text = I18n.t("ui.godot.server")
	server.text = ",".join(_config.origins)
	server.custom_minimum_size = Vector2(720, 68)
	server.virtual_keyboard_type = LineEdit.KEYBOARD_TYPE_URL
	_boot_body.add_child(server)
	var token: LineEdit = LineEdit.new()
	token.placeholder_text = I18n.t("ui.launch.invite_placeholder")
	token.secret = true
	token.custom_minimum_size = Vector2(720, 68)
	token.virtual_keyboard_type = LineEdit.KEYBOARD_TYPE_PASSWORD
	_boot_body.add_child(token)
	if not error.is_empty():
		var words: Label = UiKit.paragraph(error, "ErrorLabel", 640)
		words.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		_boot_body.add_child(words)
	_boot_body.add_child(UiKit.button(I18n.t("ui.godot.start"), func() -> void: _connect_with(server.text, token.text), "PrimaryButton"))
	# Chọn sẵn ô còn trống; play-android.mjs cũng dựa vào đây để đi tiếp bằng Tab và Enter.
	(server if server.text.is_empty() else token).grab_focus()


func _connect_with(server: String, token: String) -> void:
	var code: String = token.strip_edges()
	if not _config.set_origins(server):
		_show_invite(I18n.t("ui.godot.server_invalid"))
	elif not ServerConfig.valid_token(code):
		_show_invite(I18n.t("ui.launch.invite_invalid"))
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


func _draw_link_strip() -> void:
	UiKit.clear(_link_strip)
	_link_strip.add_child(UiKit.label(I18n.t("ui.sys.reconnecting_title") + "…", "NumberLabel"))

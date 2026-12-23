class_name ServerConfig
extends RefCounted
## Địa chỉ và mã mời của máy chủ. Mã mời không nằm trong repo hay log: lấy từ biến môi trường hoặc người chơi dán vào.

const URL_ENV: String = "DRAVIO_REALTIME_URL"
const TOKEN_ENV: String = "DRAVIO_REALTIME_TOKEN"
const URL_SETTING: String = "dravio/server/origins"
## Bản Android mang sẵn địa chỉ máy chủ; tools/build-android.mjs ghi tệp này lúc xuất rồi xóa.
const BUILT_IN: String = "res://data/server_origins.txt"
const SAVE_PATH: String = "user://server.cfg"
const MAX_ORIGINS: int = 4

var origins: PackedStringArray = []
var token: String = ""


static func load_config() -> ServerConfig:
	var config: ServerConfig = ServerConfig.new()
	var url: String = OS.get_environment(URL_ENV)
	config.token = OS.get_environment(TOKEN_ENV)
	if url.is_empty():
		url = FileAccess.get_file_as_string(BUILT_IN) if FileAccess.file_exists(BUILT_IN) else str(ProjectSettings.get_setting(URL_SETTING, ""))
	var saved: ConfigFile = ConfigFile.new()
	if config.token.is_empty() and saved.load(SAVE_PATH) == OK:
		config.token = str(saved.get_value("server", "token", ""))
		var saved_url: String = str(saved.get_value("server", "url", ""))
		if not saved_url.is_empty() and OS.get_environment(URL_ENV).is_empty():
			url = saved_url
	config.set_origins(url)
	return config


func save() -> void:
	var saved: ConfigFile = ConfigFile.new()
	saved.set_value("server", "url", ",".join(origins))
	saved.set_value("server", "token", token)
	saved.save(SAVE_PATH)


func ready() -> bool:
	return not origins.is_empty() and valid_token(token)


func set_origins(value: String) -> bool:
	var list: PackedStringArray = []
	for part: String in value.split(",", false):
		var origin: String = normalize_origin(part)
		if origin.is_empty():
			origins = []
			return false
		if not list.has(origin):
			list.append(origin)
	origins = list if list.size() <= MAX_ORIGINS else PackedStringArray()
	return not origins.is_empty()


## Nhận diện tài khoản để không gửi nhầm lệnh chờ sang đảo khác. Không chứa mã mời ở dạng đọc được.
func scope() -> String:
	var sorted: PackedStringArray = origins.duplicate()
	sorted.sort()
	return (",".join(sorted) + "|" + token).sha256_text()


static func valid_token(value: String) -> bool:
	if value.length() != 64:
		return false
	for c: String in value:
		if not "0123456789abcdef".contains(c):
			return false
	return true


## Chỉ nhận https://host[:port]; http chỉ cho 127.0.0.1 và [::1]. Trả chuỗi rỗng nếu không hợp lệ.
static func normalize_origin(value: String) -> String:
	var url: String = value.strip_edges().trim_suffix("/").to_lower()
	var pattern: RegEx = RegEx.create_from_string("^(https?)://([a-z0-9.-]+|\\[::1\\])(?::([0-9]{1,5}))?$")
	var found: RegExMatch = pattern.search(url)
	if found == null:
		return ""
	var host: String = found.get_string(2)
	if found.get_string(1) == "http" and host != "127.0.0.1" and host != "[::1]":
		return ""
	var port: String = found.get_string(3)
	if not port.is_empty() and (port.to_int() < 1 or port.to_int() > 65535):
		return ""
	return url

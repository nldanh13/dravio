extends TestCase


func test_numbers_and_countdowns() -> void:
	I18n.locale = "vi"
	equal(I18n.number(1234567), "1.234.567")
	equal(I18n.number(-1500), "-1.500")
	equal(I18n.compact(9999), "9.999")
	equal(I18n.compact(12990), "12,9K")
	equal(I18n.compact(20000), "20K")
	equal(I18n.compact(6700, 1000), "6,7K")
	equal(I18n.compact(12990, 1000, false), "12K")
	equal(I18n.compact(600, 1000, false), "600")
	equal(I18n.compact(2560000), "2,5M")
	equal(I18n.countdown(65), "01:05")
	equal(I18n.countdown(4 * 3600 + 720), "4g 12p")
	equal(I18n.countdown(100000), "1n 3g")
	I18n.locale = "en"
	equal(I18n.compact(12990), "12.9K")
	equal(I18n.countdown(100000), "1d 3h")
	I18n.locale = "vi"


func test_errors_never_show_raw_codes() -> void:
	for code: String in ["DISCONNECTED", "SESSION_IN_USE", "INSUFFICIENT", "WHO_KNOWS", "HQ_LOCKED"]:
		var text: String = I18n.error_text(code)
		check(not text.contains(code) and not text.contains("{") and not text.begins_with("ui."), "%s -> %s" % [code, text])


func test_origins_must_be_https_or_loopback() -> void:
	equal(ServerConfig.normalize_origin("https://Play.Example.com/"), "https://play.example.com")
	equal(ServerConfig.normalize_origin("http://127.0.0.1:2567"), "http://127.0.0.1:2567")
	for bad: String in ["http://play.example.com", "https://a.com/path", "https://user@a.com", "https://a.com:99999", "ftp://a.com", "https://a.com?x=1", ""]:
		equal(ServerConfig.normalize_origin(bad), "", bad)
	var config: ServerConfig = ServerConfig.new()
	check(not config.set_origins("https://a.com,http://b.com"), "one bad origin refuses the list")
	check(not config.set_origins("https://a.com,https://b.com,https://c.com,https://d.com,https://e.com"), "at most four")
	check(ServerConfig.valid_token("0a".repeat(32)) and not ServerConfig.valid_token("0A".repeat(32)), "token alphabet")


func test_room_greeting_of_both_server_versions() -> void:
	var old: PackedByteArray = [10, 3, 97, 98, 99, 4, 110, 111, 110, 101]
	var with_length: PackedByteArray = old + PackedByteArray([0])
	check(IslandSocket.is_greeting(old), "Colyseus 0.17")
	check(IslandSocket.is_greeting(with_length), "Colyseus 0.18, no room state")
	for size: int in old.size():
		check(not IslandSocket.is_greeting(old.slice(0, size)), "cut at %d bytes" % size)
	check(not IslandSocket.is_greeting(old + PackedByteArray([5])), "a room with state")
	check(not IslandSocket.is_greeting(with_length + PackedByteArray([0])), "trailing bytes")
	check(not IslandSocket.is_greeting([10, 3, 97, 98, 99, 4, 102, 111, 115, 115]), "another serializer")
	check(not IslandSocket.is_greeting([11, 3, 97, 98, 99, 4, 110, 111, 110, 101]), "another message")


func test_admission_errors() -> void:
	equal(IslandSocket.admission_error(426, 0, ""), "CLIENT_UPDATE_REQUIRED")
	equal(IslandSocket.admission_error(500, 409, "Island in use"), "SESSION_IN_USE")
	equal(IslandSocket.admission_error(500, 525, "onAuth failed"), "AUTH_REQUIRED")
	equal(IslandSocket.admission_error(503, 0, ""), "SERVER_BUSY")
	equal(IslandSocket.admission_error(418, 0, "teapot"), "DISCONNECTED")


func test_pending_command_belongs_to_one_account() -> void:
	var store: PendingStore = PendingStore.new("user://test_pending.json")
	var request: CommandRequest = CommandRequest.new()
	request.sequence = 9007199254740993
	request.id = "ab"
	request.uid = "u"
	request.endpoint = "leader.create"
	request.payload = "template=f&name=Mộc Lan"
	check(store.save("scope-a", request), "saved")
	equal(store.load_for("scope-b"), null, "other account")
	var loaded: CommandRequest = store.load_for("scope-a")
	equal(loaded.to_dictionary(), request.to_dictionary(), "round trip")
	store.clear()
	equal(store.load_for("scope-a"), null, "cleared")


## Mọi khóa chữ viết thẳng trong mã phải có trong bảng chữ.
func test_every_literal_text_key_exists() -> void:
	var pattern: RegEx = RegEx.create_from_string("\"((?:ui|error|res|age|element|rarity)\\.[a-z0-9_.]*[a-z0-9_])\"")
	for path: String in _scripts("res://scripts"):
		for found: RegExMatch in pattern.search_all(FileAccess.get_file_as_string(path)):
			var key: String = found.get_string(1)
			check(I18n.has_key(key), "%s uses missing key %s" % [path, key])


func _scripts(path: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for folder: String in DirAccess.get_directories_at(path):
		out.append_array(_scripts(path + "/" + folder))
	for file: String in DirAccess.get_files_at(path):
		if file.ends_with(".gd"):
			out.append(path + "/" + file)
	return out

extends Node
## Autoload `Settings`: tùy chọn trên máy này. Không có dữ liệu chơi ở đây.

signal changed

const PATH: String = "user://settings.cfg"

var music_volume: float = 0.7
var sfx_volume: float = 0.8
var mute_all: bool = false
var vibration: bool = true
var reduced_motion: bool = false
## Tốc độ phát lại trận: 1, 2 hoặc 4.
var battle_speed: int = 1


func _ready() -> void:
	var file: ConfigFile = ConfigFile.new()
	if file.load(PATH) == OK:
		music_volume = clampf(float(str(file.get_value("audio", "music", music_volume))), 0.0, 1.0)
		sfx_volume = clampf(float(str(file.get_value("audio", "sfx", sfx_volume))), 0.0, 1.0)
		mute_all = str(file.get_value("audio", "mute_all", false)) == "true"
		vibration = str(file.get_value("audio", "vibration", true)) == "true"
		reduced_motion = str(file.get_value("display", "reduced_motion", false)) == "true"
		battle_speed = clampi(int(str(file.get_value("battle", "speed", 1))), 1, 4)
		I18n.set_language(str(file.get_value("display", "language", "vi")))


func save() -> void:
	var file: ConfigFile = ConfigFile.new()
	file.set_value("audio", "music", music_volume)
	file.set_value("audio", "sfx", sfx_volume)
	file.set_value("audio", "mute_all", mute_all)
	file.set_value("audio", "vibration", vibration)
	file.set_value("display", "reduced_motion", reduced_motion)
	file.set_value("display", "language", I18n.locale)
	file.set_value("battle", "speed", battle_speed)
	file.save(PATH)
	changed.emit()

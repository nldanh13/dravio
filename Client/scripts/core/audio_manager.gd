extends Node
## Autoload `AudioManager`: pool cố định, âm lượng, chuyển nhạc. Nơi gọi chỉ nêu cue.
## Chưa có tệp âm thanh đã cấp phép (AUDIO_LICENSED_V1), nên thiếu tệp là im lặng, không phải lỗi.
## Đặt tệp vào res://assets/audio/sfx/<tên cue>.ogg hoặc res://assets/audio/music/<tên nhạc>.ogg.

enum Cue { TAP, PRIMARY, PANEL_CLOSE, PANEL_OPEN, DENIED, FEED, BUILD_START, EGG_START, BATTLE_START, HARVEST, BUILD_DONE, LEVEL_UP, HATCH, LOSS, WIN }

const VOICES: int = 8
const UI_GAP_MS: int = 50
const GAMEPLAY_GAP_MS: int = 150

var _voices: Array[AudioStreamPlayer] = []
var _music: AudioStreamPlayer
var _streams: Dictionary[Cue, AudioStream] = {}
var _last_ms: Dictionary[Cue, int] = {}
var _track: String = ""


func _ready() -> void:
	for bus: String in ["Music", "SFX"]:
		AudioServer.add_bus()
		AudioServer.set_bus_name(AudioServer.bus_count - 1, bus)
	for i: int in VOICES:
		var voice: AudioStreamPlayer = AudioStreamPlayer.new()
		voice.bus = "SFX"
		add_child(voice)
		_voices.append(voice)
	_music = AudioStreamPlayer.new()
	_music.bus = "Music"
	add_child(_music)
	for cue_name: String in Cue:
		var path: String = "res://assets/audio/sfx/%s.ogg" % cue_name.to_lower()
		if ResourceLoader.exists(path):
			_streams[Cue[cue_name] as Cue] = load(path)
	Settings.changed.connect(_apply_volume)
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	_apply_volume()


func play(cue: Cue) -> void:
	var now: int = Time.get_ticks_msec()
	var gap: int = UI_GAP_MS if cue <= Cue.DENIED else GAMEPLAY_GAP_MS
	if not _streams.has(cue) or now - _last_ms.get(cue, -100000) < gap:
		return
	_last_ms[cue] = now
	for voice: AudioStreamPlayer in _voices:
		if not voice.playing:
			voice.stream = _streams[cue]
			voice.play()
			return


func play_music(track: String) -> void:
	if track == _track:
		return
	_track = track
	_music.stop()
	var path: String = "res://assets/audio/music/%s.ogg" % track
	if ResourceLoader.exists(path):
		_music.stream = load(path)
		_music.play()


func _apply_volume() -> void:
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("Music"), Settings.music_volume)
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("SFX"), Settings.sfx_volume)


## Âm gameplay chỉ phát sau biên nhận đã xác nhận.
func _on_receipt(receipt: CommandReceipt) -> void:
	if receipt.pending:
		return
	if receipt.buildings_collected > 0:
		play(Cue.HARVEST)
	if not receipt.level_up_dragon.is_empty():
		play(Cue.LEVEL_UP)
	if not receipt.satiety_after.is_empty():
		play(Cue.FEED)
	if receipt.started_job != null:
		play(Cue.BUILD_START if receipt.started_job.is_construction() else Cue.EGG_START)
	if receipt.tutorial_event == "egg_hatched":
		play(Cue.HATCH)
	elif receipt.tutorial_event == "farm_1_built":
		play(Cue.BUILD_DONE)


func _on_rejected(_code: String) -> void:
	play(Cue.DENIED)

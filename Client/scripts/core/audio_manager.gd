extends Node
## Autoload `AudioManager`: nơi duy nhất phát tiếng, nhạc nền và rung. Nơi gọi chỉ nêu cue.
## Tệp âm sinh bằng tools/build-audio.mjs; tên tệp trùng tên cue viết thường. Thiếu tệp thì im lặng, không phải lỗi.

## Cả những trình phát ở ngoài AudioManager cũng phải dừng ngay.
signal effects_stopped

## Từ đầu tới DENIED là tiếng giao diện. Số lớn hơn được ưu tiên khi nhiều cue tới cùng lúc.
enum Cue {
	TAP, PRIMARY, PANEL_CLOSE, PANEL_OPEN, DENIED,
	CHIRP, HIT, SHIELD, HEAL, SKILL, DOWN,
	FEED, BUILD_START, EGG_START, BATTLE_START, HARVEST, RESEARCH_START, BUILD_DONE, RESEARCH_DONE, LEVEL_UP, HATCH, HATCH_RARE, EVOLVE, REACTION, LOSS, WIN,
}

const VOICES: int = 8
const MAX_SAME: int = 2
const MAX_PER_FRAME: int = 2
const UI_GAP_MS: int = 50
const GAMEPLAY_GAP_MS: int = 150
const CROSSFADE_SECONDS: float = 1.2
const SILENT_DB: float = -60.0
## Các màn nghe nhạc ra khơi.
const MAP_SCREENS: Array[String] = ["world", "expedition"]
## Cue đi kèm rung: thời lượng mili giây và độ mạnh.
const VIBRATIONS: Dictionary[Cue, Vector2] = {
	Cue.HARVEST: Vector2(12, 0.3),
	Cue.BUILD_DONE: Vector2(25, 0.5),
	Cue.LEVEL_UP: Vector2(25, 0.5),
	Cue.HATCH: Vector2(40, 0.7),
	Cue.HATCH_RARE: Vector2(60, 0.9),
	Cue.EVOLVE: Vector2(60, 0.9),
}

## Rồng càng lớn tuổi và to thì giọng càng trầm.
## Rồng đói hoặc mệt kêu trầm và chậm hơn (D22.10).
const WEARY_PITCH: float = 0.84
const AGE_PITCH: Dictionary[DragonState.Age, float] = {DragonState.Age.BABY: 1.28, DragonState.Age.JUVENILE: 1.0, DragonState.Age.ADULT: 0.8}
const SIZE_PITCH: Dictionary[String, float] = {"small": 1.1, "medium": 1.0, "large": 0.86}

var _voices: Array[AudioStreamPlayer] = []
var _voice_cues: Array[Cue] = []
var _voice_started: PackedInt64Array = []
var _players: Array[AudioStreamPlayer] = []
var _playing: int = 0
var _sea: AudioStreamPlayer
## Tiếng dế và lá đêm, chồng lên tiếng sóng.
var _night: AudioStreamPlayer
var _night_fade: Tween
var _night_wanted: bool = false
var _streams: Dictionary[Cue, AudioStream] = {}
var _last_ms: Dictionary[Cue, int] = {}
var _wanted: Array[Cue] = []
var _paused: bool = false
var _pending_music: Callable
var _dragon_voices: Dictionary[String, AudioStream] = {}
## Giọng rồng chỉ dành cho CHIRP trong nhóm yêu cầu đang chờ.
var _chirp: AudioStream
var _chirp_pitch: float = 1.0
var _track: String = ""
## Tiếng nền quanh đảo: sóng biển, hoặc gió khi bão tới.
var _ambience: String = "sea"
var _fade: Tween
var _clock: Timer = Timer.new()
var _building: Dictionary[String, int] = {}
## Số nghiên cứu đang chạy ở lần đồng bộ trước, -1 là chưa biết.
var _studying: int = -1


func _ready() -> void:
	for bus: String in ["Music", "SFX", "Voice"]:
		AudioServer.add_bus()
		AudioServer.set_bus_name(AudioServer.bus_count - 1, bus)
	for i: int in VOICES:
		_voices.append(_player("SFX"))
		_voice_cues.append(Cue.TAP)
		_voice_started.append(0)
	for i: int in 2:
		_players.append(_player("Music"))
	_sea = _player("SFX")
	_night = _player("SFX")
	_night.stream = _music_stream("night")
	for cue_name: String in Cue:
		var path: String = "res://assets/audio/sfx/%s.ogg" % cue_name.to_lower()
		if ResourceLoader.exists(path):
			_streams[Cue[cue_name] as Cue] = load(path)
	for element: String in Palette.ELEMENTS:
		var voice: String = "res://assets/audio/sfx/voice_%s.ogg" % element
		if ResourceLoader.exists(voice):
			_dragon_voices[element] = load(voice)
	_clock.wait_time = 60.0
	_clock.timeout.connect(play_island)
	add_child(_clock)
	Settings.changed.connect(_apply_volume)
	Router.changed.connect(follow_screens)
	Session.state_changed.connect(_on_state)
	Session.receipt_received.connect(_on_receipt)
	Session.command_rejected.connect(_on_rejected)
	_apply_volume()


func _notification(what: int) -> void:
	# Đảo gọi lại [method set_night] vài giây một lần nên khi trở về tiếng đêm tự có.
	if what == NOTIFICATION_APPLICATION_PAUSED and _night != null:
		_night.stop()
	# Xuống nền thì dừng hẳn; quay lại không phát bù tiếng cũ (D22.34, D22.35).
	if what == NOTIFICATION_APPLICATION_PAUSED or what == NOTIFICATION_APPLICATION_RESUMED:
		_paused = what == NOTIFICATION_APPLICATION_PAUSED
		stop_effects()
		_clock.paused = _paused
		for player: AudioStreamPlayer in _players:
			player.stream_paused = _paused
		if _sea != null:
			_sea.stream_paused = _paused
		if not _paused and _pending_music.is_valid():
			var resume: Callable = _pending_music
			_pending_music = Callable()
			resume.call()
		if not _paused and _sea != null:
			_sync_ambience()


# ── Hiệu ứng ────────────────────────────────────────────────────────────────

## Bỏ cả yêu cầu chờ cuối khung hình để không phát tiếng hoặc rung sau khi đã dừng.
func stop_effects() -> void:
	_clear_wanted()
	for voice: AudioStreamPlayer in _voices:
		voice.stop()
	effects_stopped.emit()


func effects_paused() -> bool:
	return _paused


func _clear_wanted() -> void:
	_wanted.clear()
	_chirp = null
	_chirp_pitch = 1.0


## Gom mọi cue trong một khung hình rồi mới chọn, để một cú chạm mở bảng không kêu hai tiếng.
func play(cue: Cue) -> void:
	if _paused:
		return
	if _wanted.is_empty():
		_flush.call_deferred()
	if not _wanted.has(cue):
		_wanted.append(cue)


## Tiếng của một con rồng: chất giọng theo nguyên tố của loài, cao độ theo tuổi, cỡ và loài.
func play_dragon(species_id: String, age: DragonState.Age) -> void:
	if _paused:
		return
	var species: Catalog.Species = Catalog.p1().species(species_id)
	_chirp = _dragon_voices.get(species.element) if species != null else null
	_chirp_pitch = dragon_pitch(species, age) if _chirp != null else 1.0
	play(Cue.CHIRP)


## Vẫn chất giọng ấy, trầm và chậm hơn khi rồng đói hoặc mệt.
func play_weary_dragon(species_id: String, age: DragonState.Age) -> void:
	if _paused:
		return
	play_dragon(species_id, age)
	_chirp_pitch *= WEARY_PITCH


## Các loài cùng nguyên tố lệch nhau vài phần trăm để không kêu y hệt.
static func dragon_pitch(species: Catalog.Species, age: DragonState.Age) -> float:
	var shift: float = (species.id.trim_prefix("DRG_").to_int() % 7 - 3) * 0.02
	return AGE_PITCH[age] * (SIZE_PITCH.get(species.size, 1.0) as float) * (1.0 + shift)


func _flush() -> void:
	var now: int = Time.get_ticks_msec()
	for cue: Cue in choose(_wanted, _last_ms, now):
		_last_ms[cue] = now
		_emit(cue, now)
	_clear_wanted()


## Có âm gameplay thì bỏ tiếng giao diện; mỗi khung tối đa hai âm gameplay hoặc một tiếng giao diện.
static func choose(wanted: Array[Cue], last_ms: Dictionary[Cue, int], now: int) -> Array[Cue]:
	var sorted: Array[Cue] = wanted.duplicate()
	sorted.sort()
	sorted.reverse()
	var out: Array[Cue] = []
	if sorted.is_empty():
		return out
	var gameplay: bool = sorted[0] > Cue.DENIED
	for cue: Cue in sorted:
		if out.size() >= (MAX_PER_FRAME if gameplay else 1) or (gameplay and cue <= Cue.DENIED):
			break
		if now - last_ms.get(cue, -100000) >= (GAMEPLAY_GAP_MS if gameplay else UI_GAP_MS):
			out.append(cue)
	return out


func _emit(cue: Cue, now: int) -> void:
	if Settings.vibration and VIBRATIONS.has(cue):
		Input.vibrate_handheld(int(VIBRATIONS[cue].x), VIBRATIONS[cue].y)
	if not _streams.has(cue):
		return
	var index: int = _take(cue)
	if index < 0:
		return
	_voice_cues[index] = cue
	_voice_started[index] = now
	var dragon: bool = cue == Cue.CHIRP and _chirp != null
	_voices[index].stream = _chirp if dragon else _streams[cue]
	_voices[index].bus = "Voice" if dragon else "SFX"
	_voices[index].pitch_scale = _chirp_pitch if dragon else 1.0
	_voices[index].play()


## Mỗi cue tối đa hai tiếng cùng lúc. Hết chỗ thì tiếng giao diện nhường trước, rồi tới tiếng cũ nhất.
func _take(cue: Cue) -> int:
	var free: int = -1
	var same: int = 0
	var oldest_same: int = -1
	var oldest_ui: int = -1
	var oldest: int = -1
	for i: int in VOICES:
		if not _voices[i].playing:
			free = i
			continue
		if oldest < 0 or _voice_started[i] < _voice_started[oldest]:
			oldest = i
		if _voice_cues[i] <= Cue.DENIED and (oldest_ui < 0 or _voice_started[i] < _voice_started[oldest_ui]):
			oldest_ui = i
		if _voice_cues[i] == cue:
			same += 1
			if oldest_same < 0 or _voice_started[i] < _voice_started[oldest_same]:
				oldest_same = i
	if same >= MAX_SAME:
		return oldest_same
	if free >= 0:
		return free
	if oldest_ui >= 0:
		return oldest_ui
	return -1 if cue <= Cue.DENIED else oldest


# ── Nhạc nền ────────────────────────────────────────────────────────────────

## Nhạc đảo theo trời trên đảo, hoặc nhạc ra khơi khi đang xem quần đảo, kèm tiếng nền. Tự đổi bản khi trời tối hoặc sáng.
func play_island() -> void:
	# play() tự bỏ stream_paused. Chỉ nhớ cảnh cuối để chọn lại nhạc đúng giờ khi trở về.
	if _paused:
		_pending_music = play_island
		return
	var afar: bool = MAP_SCREENS.any(Router.is_open)
	_play_music("explore" if afar else island_track(Session.server_now()))
	_clock.start()
	if not _sea.playing:
		_sea.stream = _music_stream(_ambience)
		_sea.play()


## Mở hoặc rời bản đồ quần đảo thì đổi bản; đang trong trận thì để yên nhạc trận.
func follow_screens() -> void:
	# Khi trở lại, cảnh đang chờ sẽ tự đọc bản đồ mới nhất.
	if not _pending_music.is_valid() and not _track.is_empty() and _track != "battle":
		play_island()


func set_storm(raging: bool) -> void:
	var wanted: String = "storm" if raging else "sea"
	if wanted == _ambience:
		return
	_ambience = wanted
	if _paused or not _sea.playing:
		return
	var turn: Tween = create_tween()
	turn.tween_property(_sea, "volume_linear", 0.0, CROSSFADE_SECONDS / 2)
	turn.tween_callback(_sync_ambience)
	turn.tween_property(_sea, "volume_linear", 1.0, CROSSFADE_SECONDS / 2)


## Bão có thể đến hoặc tan khi ứng dụng ở nền, kể cả giữa lúc chuyển tiếng.
func _sync_ambience() -> void:
	if _paused or not _sea.playing:
		return
	var wanted: AudioStream = _music_stream(_ambience)
	if _sea.stream != wanted:
		_sea.stream = wanted
		_sea.play()


## Nhạc trận: tắt tiếng biển và ngừng đổi theo giờ. Xong trận gọi [method play_island].
func play_battle() -> void:
	if _paused:
		_pending_music = play_battle
		return
	_clock.stop()
	_sea.stop()
	_play_music("battle")


## Tiếng đêm trên đảo: lặng khi có bão hoặc khi đang xem quần đảo. Gọi lại nhiều lần không phát lại từ đầu.
func set_night(dark: bool) -> void:
	if _paused:
		return
	var wanted: bool = dark and _ambience != "storm" and _track != "battle" and not MAP_SCREENS.any(Router.is_open)
	if wanted == is_night_heard():
		return
	if _night_fade != null:
		_night_fade.kill()
	_night_fade = create_tween()
	if wanted:
		if not _night.playing:
			_night.volume_linear = 0.0
			_night.play()
		_night_fade.tween_property(_night, "volume_linear", 1.0, CROSSFADE_SECONDS)
	else:
		_night_fade.tween_property(_night, "volume_linear", 0.0, CROSSFADE_SECONDS)
		_night_fade.tween_callback(_night.stop)
	_night_wanted = wanted


func is_night_heard() -> bool:
	return _night_wanted and _night.playing


## Nhạc đêm khi trời trên đảo tối (D22.05).
static func island_track(now: int) -> String:
	return "island_night" if MoodRules.is_night(now) else "island_day"


## Chuyển bản êm; gọi lại cùng tên thì không phát lại từ đầu.
func _play_music(track: String) -> void:
	if track == _track:
		return
	_track = track
	var old: AudioStreamPlayer = _players[_playing]
	_playing = 1 - _playing
	var next: AudioStreamPlayer = _players[_playing]
	next.stream = _music_stream(track)
	next.volume_db = SILENT_DB
	if next.stream != null:
		next.play()
	if _fade != null:
		_fade.kill()
	_fade = create_tween().set_parallel()
	_fade.tween_property(next, "volume_linear", 1.0, CROSSFADE_SECONDS)
	_fade.tween_property(old, "volume_linear", 0.0, CROSSFADE_SECONDS)
	_fade.chain().tween_callback(old.stop)


func current_track() -> String:
	return _track


func is_music_playing() -> bool:
	return _players[_playing].playing


static func _music_stream(track: String) -> AudioStream:
	var path: String = "res://assets/audio/music/%s.ogg" % track
	if not ResourceLoader.exists(path):
		return null
	var stream: AudioStreamOggVorbis = load(path)
	stream.loop = true
	return stream


func _player(bus: String) -> AudioStreamPlayer:
	var player: AudioStreamPlayer = AudioStreamPlayer.new()
	player.bus = bus
	add_child(player)
	return player


func _apply_volume() -> void:
	AudioServer.set_bus_mute(0, Settings.mute_all)
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("Music"), Settings.music_volume)
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("SFX"), Settings.sfx_volume)
	AudioServer.set_bus_volume_linear(AudioServer.get_bus_index("Voice"), Settings.voice_volume)


# ── Sự kiện từ máy chủ ──────────────────────────────────────────────────────

## Âm gameplay chỉ phát sau biên nhận đã xác nhận.
func _on_receipt(receipt: CommandReceipt) -> void:
	for cue: Cue in cues_for(receipt):
		play(cue)


static func cues_for(receipt: CommandReceipt) -> Array[Cue]:
	var out: Array[Cue] = []
	if receipt.pending:
		return out
	if receipt.buildings_collected > 0:
		out.append(Cue.HARVEST)
	if not receipt.level_up_dragon.is_empty():
		out.append(Cue.LEVEL_UP)
	if not receipt.satiety_after.is_empty():
		out.append(Cue.FEED)
	if receipt.started_job != null:
		out.append(Cue.BUILD_START if receipt.started_job.is_construction() else Cue.EGG_START)
	if receipt.tutorial_event == "egg_hatched":
		out.append(Cue.HATCH)
	elif receipt.tutorial_event == "farm_1_built":
		out.append(Cue.BUILD_DONE)
	return out


## Tiếng của một dòng trong nhật ký trận; -1 là im lặng (né đòn, trạng thái).
static func battle_cue(event: BattleState.Event) -> int:
	if event.defeat:
		return Cue.DOWN
	if StatusRules.is_mark(event):
		return -1
	if event.heal:
		return Cue.HEAL
	if event.cast:
		return Cue.SKILL
	if event.skill_id == BattleReplay.DODGE:
		return -1
	if event.amount == 0:
		return Cue.SHIELD
	return Cue.HIT if event.skill_id.is_empty() else Cue.SKILL


## Công trình xong khi việc xây biến mất và nhà đã đạt cấp đích. Hủy việc thì không kêu.
func _on_state(state: IslandState) -> void:
	if any_finished(_building, state):
		play(Cue.BUILD_DONE)
	_building = construction_targets(state)
	var studying: int = ResearchRules.slots(state).filter(func(slot: ResearchState.Slot) -> bool: return not slot.is_idle()).size()
	if _studying >= 0 and studying > _studying:
		play(Cue.RESEARCH_START)
	_studying = studying


static func construction_targets(state: IslandState) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for job: JobState in state.jobs:
		if job.is_construction() and not job.target_id.is_empty():
			out[job.target_id] = job.target_level
	return out


static func any_finished(before: Dictionary[String, int], after: IslandState) -> bool:
	for id: String in before:
		var building: BuildingState = after.building(id)
		if building != null and building.level >= before[id] and after.construction_job(id) == null:
			return true
	return false


func _on_rejected(_code: String) -> void:
	play(Cue.DENIED)

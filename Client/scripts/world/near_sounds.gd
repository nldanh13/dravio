class_name NearSounds
extends Node
## Tiếng nhỏ của người và rồng ở gần chỗ đang nhìn: bước chân, gõ búa, vuốt rồng (D22.11, D22.12).
## Khớp nhịp hoạt cảnh; camera lùi ra thì nhỏ dần rồi im. Đang mở màn con hoặc vào trận thì không phát.

const FOLDER: String = "res://assets/audio/near/"
const NAMES: PackedStringArray = ["shoe", "paw", "stomp", "slither", "hammer", "stroke", "splash", "shake", "puff"]
## Camera xa hơn chừng này mét thì không còn nghe gì.
const SILENT_FROM: float = 66.0
## Nghe được tới bao xa quanh tâm nhìn, so với khoảng cách camera.
const REACH: float = 0.32
const VOICES: int = 4
## Số người và rồng được nghe cùng lúc, ở chất lượng thấp và ở mức khác (D22.42).
const FEW: int = 2
const MANY: int = 4
## Chọn lại ai đang ở gần, giây.
const LOOK_EVERY: float = 0.35
const LOUDEST_DB: float = -7.0
## Cú rơi xuống biển do người chơi gây ra, nên đứng xa vẫn nghe được chừng này.
const DIP_VOLUME: float = 0.45
## Phần của clip lúc chân chạm đất, búa chạm gỗ hoặc tay miết xuống.
const BEATS: Dictionary[StringName, PackedFloat32Array] = {
	&"walk": [0.25, 0.75], &"carry": [0.25, 0.75], &"walk_young": [0.25, 0.75], &"walk_tired": [0.25, 0.75],
	&"hammer": [0.56], &"pet": [0.25, 0.58],
}

## Tiếng vừa phát, để bài kiểm đọc.
signal heard(sound: String)

var _camera: IslandCamera
var _dragons: Dictionary[String, DragonView]
var _people: IslandPeople
var _sounds: Dictionary[String, AudioStream] = {}
var _voices: Array[AudioStreamPlayer] = []
var _next_voice: int = 0
var _until_look: float = 0.0
## Ai đang được nghe, clip và vị trí trong clip ở khung trước.
var _near: Array[Node3D] = []
var _clips: Dictionary[Node3D, StringName] = {}
var _parts: Dictionary[Node3D, float] = {}


func _init(camera: IslandCamera, dragons: Dictionary[String, DragonView], people: IslandPeople) -> void:
	_camera = camera
	_dragons = dragons
	_people = people


func _ready() -> void:
	AudioManager.effects_stopped.connect(_silence)
	Router.opened.connect(_silence.unbind(1))
	for sound: String in NAMES:
		_sounds[sound] = load(FOLDER + sound + ".ogg")
	for i: int in VOICES:
		var voice: AudioStreamPlayer = AudioStreamPlayer.new()
		voice.bus = &"SFX"
		add_child(voice)
		_voices.append(voice)


func _silence() -> void:
	_near.clear()
	_clips.clear()
	_parts.clear()
	_until_look = 0.0
	for voice: AudioStreamPlayer in _voices:
		voice.stop()


func _process(delta: float) -> void:
	# Chọn người ở gần mỗi 0,35 giây, nhưng phải ngắt tiếng ngay trong khung hiện tại.
	if AudioManager.effects_paused() or Router.depth() > 0 or Settings.reduced_motion or _camera.distance() >= SILENT_FROM:
		if _until_look > 0.0:
			_silence()
		return
	_until_look -= delta
	if _until_look <= 0.0:
		_until_look = LOOK_EVERY
		_near = _listen()
	for view: Node3D in _near:
		if is_instance_valid(view):
			_follow(view)


## Những người và rồng đang cử động gần tâm nhìn nhất.
func _listen() -> Array[Node3D]:
	var out: Array[Node3D] = []
	for person: PersonView in _people.everyone():
		_consider(out, person)
	for id: String in _dragons:
		_consider(out, _dragons[id])
	out.sort_custom(func(a: Node3D, b: Node3D) -> bool: return _loudness(a) > _loudness(b))
	out.resize(mini(out.size(), FEW if PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW else MANY))
	for view: Node3D in _clips.keys():
		if not is_instance_valid(view) or not out.has(view):
			_clips.erase(view)
			_parts.erase(view)
	return out


func _consider(out: Array[Node3D], view: Node3D) -> void:
	if BEATS.has(StringName(_player(view).current_animation)) and _loudness(view) > 0.0:
		out.append(view)


func _loudness(view: Node3D) -> float:
	var seen: Vector3 = _camera.view()
	return loudness(Vector2(view.global_position.x - seen.x, view.global_position.z - seen.y).length(), seen.z)


## 0 đến 1. [param away] là mét tính từ tâm nhìn, [param distance] là khoảng cách camera.
static func loudness(away: float, distance: float) -> float:
	var zoom: float = 1.0 - inverse_lerp(IslandCamera.NEAR_DISTANCE, SILENT_FROM, distance)
	return clampf(zoom, 0.0, 1.0) * clampf(1.0 - away / (distance * REACH), 0.0, 1.0)


static func _player(view: Node3D) -> AnimationPlayer:
	return (view as PersonView).model.clips() if view is PersonView else (view as DragonView).clips()


func _follow(view: Node3D) -> void:
	var player: AnimationPlayer = _player(view)
	var clip: StringName = StringName(player.current_animation)
	if not BEATS.has(clip):
		_clips.erase(view)
		_parts.erase(view)
		return
	var part: float = player.current_animation_position / player.current_animation_length
	if _clips.get(view, &"") == clip:
		var before := _parts[view]
		# Cử chỉ phát lại từ đầu bỏ qua các nhịp cuối, khác với bước chân lặp vòng.
		if part < before and player.get_animation(clip).loop_mode == Animation.LOOP_NONE:
			before = 0.0
		if passed(BEATS[clip], before, part):
			_play(sound_of(view, clip), _loudness(view), _pitch(view))
	_clips[view] = clip
	_parts[view] = part


## Từ khung trước tới khung này có qua nhịp nào không; clip lặp thì vòng về đầu.
static func passed(beats: PackedFloat32Array, before: float, now: float) -> bool:
	for beat: float in beats:
		if before < beat and beat <= now or now < before and (beat > before or beat <= now):
			return true
	return false


static func sound_of(view: Node3D, clip: StringName) -> String:
	if clip == &"hammer":
		return "hammer"
	if clip == &"pet":
		return "stroke"
	return "shoe" if view is PersonView else (view as DragonView).step_sound


## Tiếng nước của con rồng vừa bị thả xuống biển.
func play_dip(sound: String, view: DragonView) -> void:
	if AudioManager.effects_paused() or Router.depth() > 0:
		return
	_play(sound, maxf(DIP_VOLUME, _loudness(view)), _pitch(view))


## Tiếng của trò rồng tự bày với nhau: ở xa thì không nghe.
func play_prank(sound: String, view: DragonView) -> void:
	if AudioManager.effects_paused() or Router.depth() > 0 or _camera.distance() >= SILENT_FROM:
		return
	_play(sound, _loudness(view), _pitch(view))


static func _pitch(view: Node3D) -> float:
	var dragon: DragonView = view as DragonView
	return randf_range(0.93, 1.07) * (dragon.step_pitch() if dragon != null else 1.0)


func _play(sound: String, volume: float, pitch: float) -> void:
	if volume <= 0.0:
		return
	var voice: AudioStreamPlayer = _voices[_next_voice]
	_next_voice = (_next_voice + 1) % VOICES
	voice.stream = _sounds[sound]
	voice.volume_db = LOUDEST_DB + linear_to_db(volume)
	voice.pitch_scale = pitch
	voice.play()
	heard.emit(sound)

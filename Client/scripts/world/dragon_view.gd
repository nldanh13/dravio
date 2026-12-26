class_name DragonView
extends Node3D
## Rồng trên đảo: tới chỗ làm, đi dạo, chào bạn, nằm ngủ, ăn và nhảy mừng khi máy chủ xác nhận.
## Chỗ đứng chỉ để nhìn, mỗi máy có thể khác nhau. Không chạy mã mỗi khung hình.

## Nửa quay về phía camera để thấy cả mặt lẫn lưng.
const REST_YAW: float = -27.0
## Cỡ trên đảo so với sân đấu và khung chân dung: rồng trưởng thành thấp hơn hoặc ngang mái nhà, không che công trình.
const SIZE: float = 0.62
## Ô chạm giữ cỡ tối thiểu này dù rồng nhỏ, để ngón tay vẫn trúng.
const TOUCH: Vector3 = Vector3(1.3, 1.5, 1.3)
const SPEED: PackedFloat32Array = [0.6, 0.72, 0.85]
const TURN_TIME: float = 0.3
## Xoay tại chỗ: độ mỗi giây (AN03 §1.4 cho tối đa 180) và lâu nhất bao nhiêu giây.
const TURN_SPEED: float = 260.0
const TURN_LONGEST: float = 0.7
## Phải rẽ gắt hơn mức này (độ) khi khởi hành thì xoay người trước rồi mới bước.
const SHARP: float = 60.0
## Để ý tới bạn hoặc thủ lĩnh ở gần chừng này.
const NOTICE: float = 6.0
## Đi dạo cách chỗ ở tối đa chừng này ô.
const WANDER: int = 5
const TALK_DISTANCE: float = 1.36
## Khoảng trống quanh chỗ định tới.
const ROOM: float = 2.6
## Con đi sau bố mẹ chừng này, và chỉ theo khi đang ở gần.
const BEHIND: float = 1.1
const FOLLOW_FROM: float = 6.0
## Lúc rượt nhau thì chạy nhanh hơn đi dạo.
const CHASE: float = 1.25
## Chỗ mỗi con cần khi nằm ngủ cạnh nhau, theo tuổi.
const CUDDLE: PackedFloat32Array = [0.42, 0.55, 0.7]
## Đầu chênh nhau quá chừng này thì cúi chào thay vì cụng mũi (AN12 §1).
const SAME_HEIGHT: float = 1.3
## Tới nơi hẹn thì đứng đợi chừng này giây trước khi lại đi chơi.
const LINGER: float = 8.0
## Họ không có chân.
const SERPENT: String = "FAM_004"
## Đường dài hơn chừng này (mét) thì rồng không chân bay thay vì trườn, và bay nhanh hơn trườn.
const SOAR_FROM: float = 5.0
const SOAR_PACE: float = 1.5
## Lúc rảnh đứng ngó quanh: dỏng đầu nghe ngóng, đánh hơi, rũ mình. Lúc phô diễn thì tùy tính.
const OBSERVES: Array[StringName] = [&"alert", &"hungry_sniff", &"shake_dry"]
const SIGNATURES: Array[Array] = [[&"stretch", &"shake_dry"], [&"happy", &"stretch", &"reveal_roar"], [&"happy", &"reveal_roar", &"happy"]]
## Rượt tới gần chừng này thì vồ; vồ tới và né sang bao xa ở cỡ trưởng thành.
const POUNCE_FROM: float = 2.6
const POUNCE: float = 1.0
const DODGE: float = 0.8
const TIRED_PACE: float = 0.75
## Lớn sang tuổi mới thì vươn cỡ trong chừng này giây (S32 §5).
const GROW_TIME: float = 0.6

var dragon_id: String
var home: Vector3
## Đứng yên trong lúc hướng dẫn để ngón tay chỉ đúng chỗ.
var roaming: bool = false
var mood: MoodRules.Mood = MoodRules.Mood.FREE
## Tiếng mỗi bước, xem [NearSounds].
var step_sound: String = "paw"
## Gia đình đang ở trên đảo, và riêng bố mẹ.
var kin: PackedStringArray = []
var parents: PackedStringArray = []
## Đang bị nhấc hoặc đang ở dưới biển, xem [DragonDip]. Lúc đó rồng không tự đi đâu.
var held: bool = false
## Lời gọi tới lúc đang bị giữ, làm ngay khi được thả.
var _promise: Callable
## Chặng đang đi theo lời gọi, khác với đi dạo.
var _errand: Tween
## Độ cao của mặt đất hay mặt nước ngay dưới rồng, cho vệt bóng.
var floor_y: float = 0.0
var _age: DragonState.Age
var _form: String = ""
var _look: String = ""
var _activity: int = TemperRules.MIDDLE
var _sociability: int = TemperRules.MIDDLE
var _model: DragonModel
var _clips: AnimationPlayer
var _target: WorldTarget
var _walk: Tween
var _turn: Tween
var _growth: Tween
var _rest: Timer
var _random: RandomNumberGenerator = RandomNumberGenerator.new()
var _paths: IslandPaths
var _herd: Dictionary[String, DragonView]
## Công trình đang làm và chỗ đứng cạnh nó; rỗng khi rảnh.
var _job: String = ""
var _post: Vector3
## Chỗ ngủ cạnh người nhà; INF khi ngủ ở chỗ mình.
var _bed: Vector3 = Vector3.INF
## Đang được rủ chạy trước cho bạn đuổi.
var _chased: bool = false
var _tired: bool = false
## Dáng và tốc độ đi của chặng này, có thể theo nhịp con nhỏ nhất đàn.
var _gait: StringName = &"walk"
var _pace: float = 1.0
## Lúc cử chỉ đang diễn sẽ xong, mili giây.
var _gesture_ends: int = 0


func _init(state: DragonState, p_home: Vector3, paths: IslandPaths, herd: Dictionary[String, DragonView]) -> void:
	dragon_id = state.id
	_paths = paths
	_herd = herd
	home = _pick_home(p_home)
	position = home
	_random.seed = state.id.hash()
	_dress(state)


func _ready() -> void:
	rotation_degrees.y = REST_YAW
	_rest = Timer.new()
	_rest.one_shot = true
	_rest.timeout.connect(_next)
	add_child(_rest)
	Settings.reduced_motion_changed.connect(_on_motion_changed)
	Settings.changed.connect(_adjust_ornaments)
	# Mở đảo ra thì ai đang làm đã ở sẵn chỗ làm.
	position = _place()
	_arrive()


## Cài đặt đang che đảo nên các Tween sẽ chạy tiếp khi đóng màn.
## Chốt dáng trước khi _next chọn chỗ đứng và hướng nhìn theo công việc.
func _on_motion_changed() -> void:
	if Settings.reduced_motion:
		if _turn != null and _turn.is_running():
			_turn.custom_step(TURN_LONGEST)
		if _growth != null and _growth.is_running():
			_growth.custom_step(GROW_TIME)
	_next()


## Rồng lớn lên, tiến hóa hoặc lộ gen thì đổi hình. [param post] là chỗ làm ở công trình [param job], bỏ trống khi rảnh.
func refresh(state: DragonState, p_mood: MoodRules.Mood, job: String = "", post: Vector3 = Vector3.ZERO) -> void:
	_activity = TemperRules.level(state, "activity")
	_sociability = TemperRules.level(state, "sociability")
	_tired = state.energy < MoodRules.TIRED
	_model.calm = TemperRules.IDLE[_activity]
	var evolved: bool = state.form != _form and not state.form.is_empty()
	if state.age != _age or state.form != _form or GeneLook.key(state.known_genes) != _look:
		var small: float = _model.height
		var grown: bool = state.age > _age and is_node_ready()
		# Con đi sau có thể còn chờ bố mẹ bước trước. Chỉ nối bước đã bắt đầu.
		var stepping := _is_walking() and _clips.current_animation == _gait
		var phase := _clips.current_animation_position if stepping else 0.0
		# Nhịp chân đã tính theo cỡ rồng, có thể khác vận tốc trên đường.
		var cadence := _clips.get_playing_speed() if stepping else 0.0
		_model.queue_free()
		_target.queue_free()
		_dress(state)
		if grown and not Settings.reduced_motion:
			_model.scale = Vector3.ONE * small / _model.height
			_growth = _model.create_tween()
			_growth.tween_property(_model, "scale", Vector3.ONE, GROW_TIME).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
			_model.play(&"happy")
		if evolved and is_node_ready():
			_model.play(&"evolve_pose")
		if stepping:
			if _model._is_acting():
				# Dừng tại chỗ khi nhảy mừng, giữ cả đường đi và việc cần làm khi tới.
				_walk.pause()
				_rest.start(_clips.current_animation_length)
			else:
				# Bỏ dáng đứng mặc định của hình mới để không trộn vào bước chân cũ.
				_clips.play(_gait, 0.0, cadence)
				_clips.seek(phase, true)
	if p_mood == mood and job == _job and post == _post:
		return
	var before: MoodRules.Mood = mood
	mood = p_mood
	_job = job
	_post = post
	_bed = _beside_kin() if mood == MoodRules.Mood.ASLEEP and job.is_empty() else Vector3.INF
	if not is_node_ready() or held:
		return
	_halt()
	if before == MoodRules.Mood.ASLEEP and mood == MoodRules.Mood.FREE:
		# Vươn vai xong mới đi đâu thì đi.
		_model.rest = &"idle"
		_model.play(&"stretch")
		_rest.start(3.5)
	elif before == MoodRules.Mood.FREE and mood == MoodRules.Mood.ASLEEP and not Settings.reduced_motion:
		_model.rest = &"idle"
		_model.play(&"yawn")
		_rest.start(_model.duration(&"yawn"))
	else:
		_next()


func _dress(state: DragonState) -> void:
	_age = state.age
	_form = state.form
	_look = GeneLook.key(state.known_genes)
	var pose: StringName = _model.rest if _model != null else &"idle"
	_model = DragonModel.new(state.species_id, state.age, state.form, state.known_genes, SIZE)
	_model.rest = pose
	_model.calm = TemperRules.IDLE[_activity]
	RarityGlow.dress(_model, state)
	_adjust_ornaments()
	add_child(_model)
	step_sound = footfall(Catalog.p1().species(state.species_id), _age)
	_clips = _model.find_child("Clips", true, false)
	_target = WorldTarget.new(WorldTarget.Kind.DRAGON, dragon_id, Vector3(TOUCH.x, maxf(_model.height * 0.9, TOUCH.y), TOUCH.z))
	add_child(_target)


## Chỉ giảm chi tiết mào, bờm và chót đuôi trên đảo. Đổi lưới thân sớm làm mất đốm sáng ở mắt.
func _adjust_ornaments() -> void:
	if _form.is_empty():
		return
	var extras: MeshInstance3D = _model.find_child("Evolved", true, false)
	if extras != null:
		var quality := PaceKeeper.level(Settings.quality, PaceKeeper.memory())
		extras.lod_bias = 0.6 if quality == PaceKeeper.LOW else 1.0


func height() -> float:
	return _model.height


func model() -> DragonModel:
	return _model


func age() -> DragonState.Age:
	return _age


func target() -> WorldTarget:
	return _target


func clips() -> AnimationPlayer:
	return _clips


## Tiếng chân theo dáng: họ rắn trườn, con cỡ lớn đã trưởng thành giậm nặng, còn lại bước êm.
static func footfall(species: Catalog.Species, age: DragonState.Age) -> String:
	if species != null and species.family == SERPENT:
		return "slither"
	return "stomp" if species != null and species.size == "large" and age == DragonState.Age.ADULT else "paw"


## Con càng nhỏ bước càng nhẹ và cao.
func step_pitch() -> float:
	return [1.35, 1.15, 1.0][_age]


func cheer() -> void:
	if held:
		return
	_stand()
	_model.play(&"happy")


func eat() -> void:
	if held:
		return
	_stand()
	_model.play(&"eat")
	IslandFx.heart(self, _model.head() + Vector3(0, 0.6, 0))


## Rảnh thì mới diễn; chỉ con điềm tĩnh ngước nhìn trời.
func can_gesture(clip: StringName) -> bool:
	# Tới giờ đổi buổi, rồng có thể đang ăn hoặc nhảy mừng lớn lên.
	if held or _model._is_acting():
		return false
	return mood == MoodRules.Mood.FREE and roaming and not _model.rest.begins_with("sleep") and (clip != &"look_sky" or _activity == 0)


## Dừng lại làm một cử chỉ rồi đi tiếp.
func gesture(clip: StringName) -> void:
	_halt()
	_model.play(clip)
	_rest.start(_model.duration(clip) + 0.5)
	_gesture_ends = Time.get_ticks_msec() + int(_model.duration(clip) * 1000)


## Đang ngáp hay vươn vai dở thì thủ lĩnh không vuốt cắt ngang.
func can_be_petted() -> bool:
	return is_idle() and Time.get_ticks_msec() >= _gesture_ends


## Thủ lĩnh đứng cách tâm con rồng chừng này để tay vừa tới đầu nó.
func arm_length() -> float:
	return _model.reach + 0.35


## Thủ lĩnh ở [param from] vuốt ve: quay lại và lim dim thích thú.
func be_petted(from: Vector3) -> void:
	_halt()
	_face(from)
	_model.spirit().look_at_point(_in_world(from) + Vector3.UP * 1.1, PersonModel.LENGTHS[&"pet"] + 0.5)
	_model.play(&"happy")
	_rest.start(PersonModel.LENGTHS[&"pet"] + 1.0)


## Hai con đứng cách nhau chừng này thì mũi vừa chạm mũi.
func closeness(friend: DragonView) -> float:
	return _model.reach + friend._model.reach + 0.1


## Có cảnh ở [param spot]: bỏ việc đang chơi mà tới, xong thì gọi [param then].
func come_to(spot: Vector3, then: Callable) -> void:
	if held:
		_promise = come_to.bind(spot, then)
		return
	_travel(spot, then)
	if _is_walking():
		_errand = _walk
		_walk.tween_callback(_rest.start.bind(LINGER))


## Đang bị giữ mà có cảnh khác chờ nó tới.
func is_awaited() -> bool:
	return held and _promise.is_valid()


## Bố mẹ đứng đối mặt: cao gần bằng nhau thì cụng mũi, không thì cúi chào (AN12 §1).
func bond(friend: DragonView) -> void:
	var tall: float = maxf(_model.height, friend._model.height)
	var clip: StringName = &"nose_touch" if tall < minf(_model.height, friend._model.height) * SAME_HEIGHT else &"greet_bow"
	_face(friend.position)
	friend._face(position)
	watch(friend, friend._model.height * 0.8, 2.5)
	friend.watch(self, _model.height * 0.8, 2.5)
	gesture(clip)
	friend.gesture(clip)


## Quay về hướng [param yaw] rồi diễn [param clip].
func gesture_at(yaw: float, clip: StringName) -> void:
	_turn_to(yaw)
	gesture(clip)


func greet_child(child: DragonView) -> void:
	_face(child.position)
	watch(child, child._model.height * 0.7, 3.0)
	gesture(&"parent_greet")


## Bạn vừa tới nơi: quay lại chào.
func greet(friend: DragonView) -> void:
	if not is_idle():
		return
	_face(friend.position)
	watch(friend, friend._model.height * 0.8, 3.0)
	if _sociability == 0 and not kin.has(friend.dragon_id):
		# Nhút nhát gặp bạn lạ thì quay mặt đi rồi lảng ra chỗ khác.
		_model.play(&"shy_turn")
		_rest.start(1.5)
		return
	_model.play(&"greet_bow")
	_wait()


## rest là dáng sau khi diễn xong. Chờ hết cử chỉ hiện tại rồi mới chào hoặc được vuốt ve.
func is_idle() -> bool:
	return not held and mood == MoodRules.Mood.FREE and roaming and _model.rest.begins_with("idle") and not _is_walking() and not _model._is_acting()


func _pick_home(wanted: Vector3) -> Vector3:
	var occupied: Array[Vector3] = []
	for other: DragonView in _herd.values():
		if other != self:
			occupied.append(other.home)
	return _paths.home_near(wanted, occupied)


## Công trình hoặc cây cối vừa đổi chỗ có thể chắn đường hoặc chiếm chỗ ngủ.
func reroute() -> void:
	if not _paths.is_free(IslandPaths.cell_of(home)):
		home = _pick_home(home)
	if _bed != Vector3.INF and not _paths.is_free(IslandPaths.cell_of(_bed)):
		_bed = Vector3.INF
	if held:
		return
	if _job.is_empty() and not _paths.is_free(IslandPaths.cell_of(position)):
		_halt()
		position = _place()
		_arrive()
	elif _is_walking():
		_halt()
		_next()


## Bị nhấc lên: bỏ việc đang làm dở, đứng yên cho [DragonDip] dời đi.
func take() -> void:
	held = true
	_halt()
	_walk = null
	if _turn != null:
		_turn.kill()
	_model.rest = &"idle"


## Con đang bị giữ chạy một mạch theo [param way], dùng khi hoảng hốt. Bị nhấc lên giữa chừng thì [param then] không được gọi.
func dash(way: PackedVector3Array, pace: float, then: Callable) -> void:
	# Cử chỉ còn dở sẽ làm bước đầu tiên phải chờ.
	_model.play(&"idle")
	_go(way, pace, then)
	_gait = &"walk"


func look_towards(point: Vector3) -> void:
	_face(point)


## Đang thong thả trên đảo nên nhận lời chơi được, kể cả khi đang đi dạo.
func is_playful() -> bool:
	if _is_walking() and _walk == _errand:
		return false
	return not held and mood == MoodRules.Mood.FREE and roaming and _model.rest.begins_with("idle")


## Người chơi đang chọn trò: đứng lại chờ chừng [param seconds] giây.
func attend(seconds: float) -> void:
	if not is_playful():
		return
	if _is_walking():
		_halt()
		_walk = null
		_model.play(&"idle")
	_rest.start(seconds)


## Bị chọc thì vồ lại một cái cho bõ ghét.
func pay_back(friend: DragonView) -> void:
	if is_idle() and friend.is_idle() and position.distance_to(friend.position) < POUNCE_FROM and _paths.clear_segment(position, friend.position):
		_pounce(friend)


## Con hiếu động hay bày trò, con điềm tĩnh thì không.
func is_naughty() -> bool:
	return _activity > 0


## Đã về lại đất liền: làm tiếp việc của mình, đi từ chỗ đang đứng.
func free_again() -> void:
	held = false
	floor_y = 0.0
	var promise: Callable = _promise
	_promise = Callable()
	if promise.is_valid() and mood == MoodRules.Mood.FREE:
		promise.call()
	else:
		_next()


func _is_walking() -> bool:
	# Chặng đang tạm dừng để mừng lớn lên vẫn chưa kết thúc.
	return _walk != null and _walk.is_valid()


func _halt() -> void:
	if _walk != null:
		_walk.kill()
	_rest.stop()


func _stand() -> void:
	if _is_walking():
		_halt()
		_rest.start(3.0)


func _place() -> Vector3:
	if not _job.is_empty():
		return _post
	return home if _bed == Vector3.INF else _bed


## Chỗ trống cạnh một người nhà đã nằm ngủ; INF khi không có.
func _beside_kin() -> Vector3:
	for id: String in kin:
		var other: DragonView = _herd.get(id)
		if other == null or other.mood != MoodRules.Mood.ASLEEP or not other._job.is_empty():
			continue
		for side: Vector3 in [Vector3.LEFT, Vector3.RIGHT, Vector3.BACK, Vector3.FORWARD]:
			var spot: Vector3 = other._place() + side * (CUDDLE[_age] + CUDDLE[other._age])
			if _paths.is_free(IslandPaths.cell_of(spot)) and not _is_taken(spot, other):
				return spot
	return Vector3.INF


func _is_taken(spot: Vector3, beside: DragonView) -> bool:
	for id: String in _herd:
		var other: DragonView = _herd[id]
		if other != self and other != beside and other._place().distance_to(spot) < (CUDDLE[_age] + CUDDLE[other._age]) * 0.9:
			return true
	return false


## Việc kế tiếp: về đúng chỗ nếu đang ở xa, không thì đi dạo.
func _next() -> void:
	if held:
		return
	if _is_walking() and not Settings.reduced_motion:
		if not _walk.is_running():
			_walk.play()
			_step_out(_pace)
		return
	var free: bool = mood == MoodRules.Mood.FREE and roaming and not Settings.reduced_motion
	# Chỉ hoãn việc đi dạo tự do. Lệnh giao việc vẫn có hiệu lực ngay.
	if free and _model._is_acting():
		_rest.start(maxf(0.05, _clips.current_animation_length - _clips.current_animation_position))
		return
	var reach: float = WANDER * 1.5 if free else 0.2
	if position.distance_to(_place()) > reach:
		_travel(_place(), _arrive)
	elif free:
		_amble()
	else:
		_halt()
		_arrive()


func _arrive() -> void:
	match mood:
		MoodRules.Mood.WORKING: _model.rest = &"work"
		MoodRules.Mood.ASLEEP: _lie_down()
		MoodRules.Mood.FREE: _model.rest = _stance()
		_: _model.rest = &"idle"
	if not _job.is_empty():
		# Quay nửa về công trình, nửa về camera để còn thấy mặt.
		_turn_to(lerp_angle(_paths.facing(_job, _post), deg_to_rad(REST_YAW), 0.45))
	if mood == MoodRules.Mood.FREE and not Settings.reduced_motion:
		_wait()


## Rồng lười hay nằm ườn, rồng hiếu động đứng không yên.
func _stance() -> StringName:
	return TemperRules.stance(_activity, _random.randf()) if roaming else &"idle"


## Nằm cạnh người nhà thì hai bên tựa vào nhau.
func _lie_down() -> void:
	_model.rest = &"sleep"
	if _job.is_empty():
		_turn_to(deg_to_rad(REST_YAW))
	if _bed == Vector3.INF:
		return
	for id: String in kin:
		var other: DragonView = _herd.get(id)
		if other != null and other._model.rest.begins_with("sleep") and other._job.is_empty() and other.position.distance_to(position) < (CUDDLE[_age] + CUDDLE[other._age]) * 1.1:
			_lean(other)
			if other._model.rest == &"sleep":
				other._lean(self)
			return


func _lean(other: DragonView) -> void:
	var toward: Vector3 = (other.position - position).rotated(Vector3.UP, -deg_to_rad(REST_YAW))
	_model.rest = &"sleep_left" if toward.x > 0.0 else &"sleep_right"


func _wait() -> void:
	var pause: Vector2 = TemperRules.PAUSE[_activity]
	_rest.start(_random.randf_range(pause.x, pause.y))
	_notice()


## Có bạn ở gần thì ngoái nhìn bạn một lúc, con càng thân thiện nhìn càng lâu.
func _notice() -> void:
	var best: DragonView = null
	var least: float = NOTICE
	for id: String in _herd:
		var friend: DragonView = _herd[id]
		var far: float = position.distance_to(friend.position)
		if friend != self and far < least:
			least = far
			best = friend
	if best != null and _random.randf() < 0.6:
		watch(best, best._model.height * 0.8, 1.5 + _sociability)


## Nhìn theo [param other], kể cả khi nó đang đi.
func watch(other: Node3D, tall: float, seconds: float) -> void:
	_model.spirit().look_at_node(other, Vector3.UP * tall, seconds)


## Người chơi chạm vào: ngẩng lên nhìn thẳng ra màn hình.
func notice_player() -> void:
	var camera: Camera3D = get_viewport().get_camera_3d() if is_inside_tree() else null
	if camera != null:
		watch(camera, 0.0, 3.0)


## Rảnh thì tìm bạn hoặc tự chơi, nhiều hay ít tùy tính cách. Con nhỏ hay tìm về bố mẹ.
func _amble() -> void:
	var napped: bool = _model.rest == &"sleep"
	_model.rest = &"idle"
	if _random.randf() < 0.4 and _seek_parent():
		return
	if _random.randf() < TemperRules.social(_sociability):
		if _random.randf() < 0.4 and _play_chase():
			return
		var friend: DragonView = _idle_friend(WANDER * 2.0)
		if friend != null and _visit(friend):
			return
	match TemperRules.act(_activity, _random.randf()):
		TemperRules.Act.REST:
			if not napped:
				_model.rest = &"sleep"
				_rest.start(_random.randf_range(12.0, 24.0))
				return
		TemperRules.Act.OBSERVE:
			_turn_to(deg_to_rad(REST_YAW + _random.randf_range(-70.0, 70.0)))
			if _activity == 0 and MoodRules.is_night(Session.server_now()):
				_model.play(&"look_sky")
			else:
				_model.play(OBSERVES[_random.randi() % OBSERVES.size()])
			_wait()
			return
		TemperRules.Act.SIGNATURE:
			var acts: Array = SIGNATURES[_activity]
			_model.play(acts[_random.randi() % acts.size()])
			_wait()
			return
	var near: Vector2i = IslandPaths.cell_of(home) + Vector2i(_random.randi_range(-WANDER, WANDER), _random.randi_range(-WANDER, WANDER))
	if not _paths.is_free(near) or _is_crowded(RoadView.middle(near)):
		_rest.start(1.5)
		return
	var way: PackedVector3Array = _paths.route(position, RoadView.middle(near))
	if way.is_empty():
		_rest.start(3.0)
		return
	# Bố mẹ đi đâu thì con đang rảnh ở gần đi theo, cả nhà đi theo bước con nhỏ nhất.
	var young: Array[DragonView] = _children_near()
	var pace: float = _speed()
	for child: DragonView in young:
		pace = minf(pace, child._speed())
	var gap: float = BEHIND
	for child: DragonView in young:
		if child._follow(self, way, pace, gap, child._pause):
			child._gait = &"walk_young"
			gap += BEHIND
	_go(way, pace, _pause)


func _children_near() -> Array[DragonView]:
	var out: Array[DragonView] = []
	for id: String in kin:
		var child: DragonView = _herd.get(id)
		if child != null and child.parents.has(dragon_id) and child._age != DragonState.Age.ADULT and child.is_idle() and position.distance_to(child.position) < FOLLOW_FROM:
			out.append(child)
	return out


## Con chưa lớn mà ở xa thì chạy về bên bố mẹ đang rảnh.
func _seek_parent() -> bool:
	if _age == DragonState.Age.ADULT:
		return false
	for id: String in parents:
		var parent: DragonView = _herd.get(id)
		if parent != null and parent.is_idle() and position.distance_to(parent.position) > FOLLOW_FROM * 0.6 and _visit(parent):
			return true
	return false


## Bạn đang rảnh gần nhất, người nhà được ưu tiên.
func _idle_friend(reach: float, same_age: bool = false) -> DragonView:
	var best: DragonView = null
	var least: float = INF
	for id: String in _herd:
		var friend: DragonView = _herd[id]
		var far: float = position.distance_to(friend.position)
		if friend == self or not friend.is_idle() or far > reach or same_age and friend._age != _age:
			continue
		if kin.has(id):
			far *= 0.5
		if far < least:
			least = far
			best = friend
	return best


## AN12: chừa chỗ cho cả hai đầu ngay khi chọn đích, trước khi kiểm tra vật cản.
func _nose_gap(friend: DragonView) -> float:
	return _model.reach + friend._model.reach + 0.1


## Sang đứng bên phía còn trống của bạn; false khi quanh bạn đã đông.
func _visit(friend: DragonView) -> bool:
	var side: Vector3 = (position - friend.position).normalized()
	if side == Vector3.ZERO:
		side = Vector3.RIGHT
	var distance := maxf(TALK_DISTANCE, _nose_gap(friend))
	for turn: float in [0.0, PI / 2, -PI / 2]:
		var spot: Vector3 = friend.position + side.rotated(Vector3.UP, turn) * distance
		if _paths.clear_segment(spot, friend.position) and not _is_crowded(spot, friend):
			_travel(spot, _meet.bind(friend))
			return true
	return false


## Rượt nhau: con này chạy trước qua hai chỗ, bạn cùng lứa đuổi theo, rồi cả hai nhảy mừng.
func _play_chase() -> bool:
	var friend: DragonView = _idle_friend(FOLLOW_FROM, true)
	# Con điềm tĩnh không ham chạy.
	if friend == null or _activity == 0 or friend._activity == 0:
		return false
	var way: PackedVector3Array = []
	var from: Vector3 = position
	for leg: int in 2:
		var cell: Vector2i = IslandPaths.cell_of(home) + Vector2i(_random.randi_range(-WANDER, WANDER), _random.randi_range(-WANDER, WANDER))
		if _paths.is_free(cell) and not _is_crowded(RoadView.middle(cell)):
			way.append_array(_paths.route(from, RoadView.middle(cell)))
			if not way.is_empty():
				from = way[-1]
	if way.is_empty():
		return false
	var pace: float = minf(_speed(), friend._speed()) * CHASE
	if not friend._follow(self, way, pace, BEHIND, friend._rejoice.bind(self)):
		return false
	_chased = true
	friend._chased = false
	_go(way, pace, _rejoice.bind(friend))
	return true


## Ai tới trước thì đợi. Khi cả hai đã đứng lại gần nhau, con đuổi vồ một cái, con chạy né sang bên.
func _rejoice(friend: DragonView) -> void:
	if not is_instance_valid(friend):
		_pause()
		return
	_face(friend.position)
	_wait()
	if not friend.is_idle() or position.distance_to(friend.position) > POUNCE_FROM or not _paths.clear_segment(position, friend.position):
		return
	if _chased:
		friend._pounce(self)
	else:
		_pounce(friend)


func _pounce(friend: DragonView) -> void:
	_halt()
	_face(friend.position)
	_model.play(&"play_pounce")
	var whole: float = _model.duration(&"play_pounce")
	var toward: Vector3 = friend.position - position
	var leap: float = clampf(toward.length() - _model.reach - friend._model.reach * 0.5, 0.0, POUNCE * _model.height / 1.9)
	_walk = create_tween()
	_walk.tween_interval(whole * 0.4)
	_walk.tween_callback(friend._dodge.bind(toward.normalized()))
	_walk.tween_property(self, "position", position + toward.normalized() * leap, whole * 0.27).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_SINE)
	_walk.tween_interval(whole * 0.33 + 0.2)
	_walk.tween_callback(_laugh)


## Nhảy sang bên còn trống; kẹt cả hai bên thì nhảy tại chỗ.
func _dodge(from: Vector3) -> void:
	if not is_idle():
		return
	_halt()
	_model.play(&"play_dodge")
	var whole: float = _model.duration(&"play_dodge")
	var spot: Vector3 = position
	for side: float in [1.0, -1.0]:
		var aside: Vector3 = position + from.rotated(Vector3.UP, side * PI / 2) * DODGE * _model.height / 1.9
		if _paths.clear_segment(position, aside):
			spot = aside
			break
	_walk = create_tween()
	_walk.tween_interval(whole * 0.25)
	_walk.tween_property(self, "position", spot, whole * 0.33).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_SINE)
	_walk.tween_interval(whole * 0.42)
	_walk.tween_callback(_laugh)


func _laugh() -> void:
	_walk = null
	_model.play(&"happy")
	_wait()


## Đi theo [param leader], dừng cách [param gap]. Không khởi hành nếu bị chặn hoặc đã đủ gần.
func _follow(leader: DragonView, way: PackedVector3Array, pace: float, gap: float, then: Callable) -> bool:
	var trail: PackedVector3Array = _paths.route(position, leader.position)
	if trail.is_empty():
		return false
	trail.append_array(way)
	var spare: float = gap
	# route() bỏ điểm xuất phát. Tính cả đoạn đầu từ chỗ đang đứng.
	while not trail.is_empty():
		var previous: Vector3 = trail[-2] if trail.size() > 1 else position
		var length: float = trail[-1].distance_to(previous)
		if length > spare:
			trail[-1] = trail[-1].move_toward(previous, spare)
			break
		spare -= length
		trail.remove_at(trail.size() - 1)
	if trail.is_empty():
		return false
	_halt()
	_model.rest = &"idle"
	_go(trail, pace, then, maxf(0.0, gap - position.distance_to(leader.position)) / pace)
	return true


## Có bạn đứng ngay đó thì chọn chỗ khác, khỏi chồng lên nhau.
func _is_crowded(spot: Vector3, beside: DragonView = null) -> bool:
	for id: String in _herd:
		if _herd[id] != self and _herd[id] != beside and _herd[id].position.distance_to(spot) < ROOM:
			return true
	return false


func _pause() -> void:
	_turn_to(deg_to_rad(REST_YAW))
	_wait()


func _speed() -> float:
	return SPEED[_age] * TemperRules.WALK[_activity] * (TIRED_PACE if _tired else 1.0)


## Tới bên bạn: thân thì bước sát lại cụng mũi, chưa thân hoặc cao thấp quá chênh thì cúi chào.
func _meet(friend: DragonView) -> void:
	_wait()
	if not is_instance_valid(friend) or not friend.is_idle():
		return
	var away: Vector3 = position - friend.position
	var gap := _nose_gap(friend)
	if away.length() > maxf(TALK_DISTANCE * 1.6, gap + 0.05) or not _paths.clear_segment(position, friend.position):
		return
	_face(friend.position)
	if not _is_close_to(friend) or not friend._is_close_to(self):
		watch(friend, friend._model.height * 0.8, 3.0)
		_model.play(&"greet_bow")
		friend.greet(self)
		return
	# Bạn có thể đã bước lại gần trong lúc đi. Không cụng mũi khi hai đầu chồng lên nhau.
	if away.length() < gap - 0.05:
		return
	friend._face(position)
	friend._wait()
	if away.length() > gap + 0.05:
		_go(PackedVector3Array([friend.position + away.normalized() * gap]), _speed(), _nuzzle.bind(friend))
	else:
		_nuzzle(friend)


## Người nhà, hoặc rồng thân thiện với mọi bạn; và đầu phải cao gần bằng nhau.
func _is_close_to(friend: DragonView) -> bool:
	return (kin.has(friend.dragon_id) or _sociability == 2) and _model.height < friend._model.height * SAME_HEIGHT


func _nuzzle(friend: DragonView) -> void:
	_wait()
	if is_instance_valid(friend) and friend.is_idle():
		_model.play(&"nose_touch")
		friend._model.play(&"nose_touch")
		friend._wait()


## Đi theo đường vòng qua nhà cửa rồi gọi [param then]. Khi giảm chuyển động thì hiện thẳng ở nơi đến.
func _travel(goal: Vector3, then: Callable) -> void:
	_halt()
	_model.rest = &"idle"
	if Settings.reduced_motion:
		position = goal
		then.call()
		return
	var way: PackedVector3Array = _paths.route(position, goal)
	if way.is_empty():
		# Bị quây kín: việc và chỗ ngủ thì vẫn phải tới, đi dạo thì thôi.
		if goal != _place():
			_rest.start(3.0)
			return
		way = PackedVector3Array([goal])
	_go(way, _speed(), then)


func _go(way: PackedVector3Array, pace: float, then: Callable, delay: float = 0.0) -> void:
	_halt()
	_gait = &"walk_tired" if _tired else &"walk"
	if _soars(way):
		_gait = &"fly"
		pace *= SOAR_PACE
	_pace = pace
	_walk = create_tween()
	_walk.tween_callback(_first_step).set_delay(delay)
	var from: Vector3 = position
	var yaw: float = rotation.y
	_look_ahead(way)
	for stop: Vector3 in way:
		var step: Vector3 = stop - from
		if step.length() < 0.05:
			continue
		var facing: float = yaw + angle_difference(yaw, atan2(step.x, step.z))
		var seconds: float = step.length() / pace
		if from == position and absf(angle_difference(yaw, facing)) > deg_to_rad(SHARP):
			# Quay lưng lại đích: xoay người trước, khỏi trượt lùi.
			_walk.tween_property(self, "rotation:y", facing, _turning(yaw, facing)).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)
			yaw = facing
		_walk.tween_property(self, "position", stop, seconds)
		_walk.parallel().tween_property(self, "rotation:y", facing, minf(TURN_TIME, seconds))
		from = stop
		yaw = facing
	_walk.tween_callback(_finish.bind(then))


## Rồng không chân trườn những quãng ngắn, còn đường xa thì nhấc mình bay lượn. Con non và con mệt chưa bay được.
func _soars(way: PackedVector3Array) -> bool:
	if _tired or _age == DragonState.Age.BABY or not _clips.has_animation(&"fly"):
		return false
	var far: float = 0.0
	var from: Vector3 = position
	for stop: Vector3 in way:
		far += from.distance_to(stop)
		from = stop
	return far > SOAR_FROM


## Mắt và đầu tìm tới đích trước khi chân bước.
func _look_ahead(way: PackedVector3Array) -> void:
	if not way.is_empty():
		_model.spirit().look_at_point(_in_world(way[-1]) + Vector3.UP * _model.height * 0.6, 1.2)


func _in_world(spot: Vector3) -> Vector3:
	var parent: Node3D = get_parent() as Node3D
	return parent.global_transform * spot if parent != null and is_inside_tree() else spot


static func _turning(from: float, to: float) -> float:
	return clampf(absf(rad_to_deg(angle_difference(from, to))) / TURN_SPEED, TURN_TIME, TURN_LONGEST)


func _first_step() -> void:
	# Đường mới có thể được tính ngay trước lúc rồng lớn lên, cả khi không chờ theo đàn.
	# Chỉ hoãn bước tự do, không trì hoãn lệnh giao việc.
	if mood == MoodRules.Mood.FREE and _model._is_acting():
		_walk.pause()
		_rest.start(maxf(0.05, _clips.current_animation_length - _clips.current_animation_position))
		return
	_step_out(_pace)


## Gọi qua đây vì model có thể đã thay lúc rồng lớn lên.
func _step_out(pace: float) -> void:
	# Chân ngắn hơn thì bước nhanh hơn, khỏi trượt trên cỏ.
	_model.play(_gait, _model.step_rate(_gait, pace))


func _finish(then: Callable) -> void:
	_walk = null
	_model.play(&"idle")
	# Người bạn đang tìm tới có thể đã rời đảo giữa đường.
	for bound: Variant in then.get_bound_arguments():
		if typeof(bound) == TYPE_OBJECT and not is_instance_valid(bound):
			_wait()
			return
	then.call()


func _face(point: Vector3) -> void:
	_turn_to(atan2(point.x - position.x, point.z - position.z))


func _turn_to(yaw: float) -> void:
	if _turn != null:
		_turn.kill()
	if Settings.reduced_motion or not is_inside_tree():
		rotation.y = yaw
		return
	_turn = create_tween()
	_turn.tween_property(self, "rotation:y", rotation.y + angle_difference(rotation.y, yaw), _turning(rotation.y, yaw)).set_ease(Tween.EASE_IN_OUT).set_trans(Tween.TRANS_SINE)

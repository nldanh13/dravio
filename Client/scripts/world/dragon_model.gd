class_name DragonModel
extends Node3D
## Hình một con rồng có xương và chuyển động, dùng chung cho đảo và sân đấu. Mặt nhìn về +Z, chân ở y = 0.

const FOLDER: String = "res://assets/models/dragons/"
const FALLBACK: String = "DRG_001"
const WoodPaws := preload("res://scripts/world/wood_paws.gd")
const CLIPS: PackedStringArray = ["clips_forest.res", "clips_winged.res", "clips_heavy.res", "clips_serpent.res", "clips_feathered.res", "clips_aquatic.res"]
## Con non đầu to hơn (stage_offsets); cỡ được nâng so với tỷ lệ sinh học 35/65/100 để còn nhìn rõ và chạm được.
const AGE_SIZE: PackedFloat32Array = [0.95, 1.2, 1.45]
const AGE_HEAD: PackedFloat32Array = [1.22, 1.1, 1.0]
## Cánh, sừng và vật ở chót đuôi lớn dần theo tuổi.
const AGE_WING: PackedFloat32Array = [0.42, 0.72, 1.12]
const AGE_HORN: PackedFloat32Array = [0.5, 0.78, 1.0]
const STANDARD_TIP: PackedFloat32Array = [0.55, 0.8, 1.0]
## Bóng riêng dưới chân và sừng, chót đuôi lớn chậm hơn: chỉ chạy thử trên một đại diện mỗi họ
## cho tới khi kiểm xong trên máy thật.
const PILOTS: PackedStringArray = ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026"]
const AGE_CROWN: PackedFloat32Array = [0.42, 0.78, 1.15]
const AGE_TIP: PackedFloat32Array = [0.58, 0.82, 1.15]
## Khung đầu ở góc chân dung 18°. X, Y dời tâm so với mắt,
## Z là cỡ khung tối thiểu. Đơn vị là chiều cao mẫu khi chưa phóng đầu.
## Đo sẵn ở ba tuổi với sừng thường và sừng dài, chừa ít nhất 4 px trên ảnh 200×200.
## Loài đã vừa khung mặc định không cần bù. Không đọc lưới từ GPU khi chụp.
const FACE_FRAME: Dictionary[String, Vector3] = {
	"DRG_001": Vector3(-0.01, 0.0, 0.0),
	"DRG_002": Vector3(-0.12, 0.0, 0.0),
	"DRG_003": Vector3(-0.04, 0.01, 0.0),
	"DRG_004": Vector3(-0.04, 0.015, 0.91),
	"DRG_005": Vector3(-0.06, 0.07, 0.9),
	"DRG_006": Vector3(-0.045, 0.0, 0.90),
	"DRG_007": Vector3(-0.045, -0.045, 0.92),
	"DRG_008": Vector3(-0.05, 0.05, 0.0),
	"DRG_009": Vector3(-0.035, 0.075, 0.89),
	"DRG_010": Vector3(-0.10, -0.075, 1.18),
	"DRG_011": Vector3(-0.045, -0.05, 0.93),
	"DRG_012": Vector3(0.02, 0.018, 0.0),
	"DRG_013": Vector3(-0.045, -0.04, 0.88),
	"DRG_014": Vector3(-0.05, -0.075, 1.05),
	"DRG_015": Vector3(-0.04, 0.0, 0.83),
	"DRG_016": Vector3(0.022, 0.0, 1.14),
	"DRG_017": Vector3(0.0, 0.155, 0.0),
	"DRG_018": Vector3(-0.02, 0.02, 0.92),
	"DRG_019": Vector3(-0.035, 0.035, 0.83),
	"DRG_021": Vector3(0.0, -0.045, 0.0),
	"DRG_022": Vector3(-0.02, -0.03, 0.0),
	"DRG_024": Vector3(-0.035, -0.005, 0.0),
	"DRG_026": Vector3(0.06, -0.03, 0.96),
	"DRG_027": Vector3(-0.045, 0.005, 0.0),
	"DRG_028": Vector3(0.045, -0.09, 1.04),
	"DRG_029": Vector3(0.08, -0.12, 0.86),
	"DRG_030": Vector3(0.04, 0.0, 0.87),
}
## Tỷ lệ hiển thị theo họ trên đảo (ART_BIBLE §9), đã thu hẹp để rồng lớn không tràn ô.
const FAMILY_SIZE: PackedFloat32Array = [1.0, 1.1, 1.25, 1.12, 1.02, 1.12]

## Clip của họ thay bằng bản đã đặt chân đúng khớp từng loài (tools/models/dragon_feet.gd). Ba độ tuổi dùng chung.
static var _books: Dictionary[String, AnimationLibrary] = {}
static var _paints: Dictionary[String, WeakRef] = {}

## Chiều cao tới đỉnh đầu, tính cả cỡ theo tuổi.
var height: float
var face_frame := Vector3.ZERO
## Từ gốc tới chỗ nhô ra trước nhất, để hai con cụng mũi mà không chồng lên nhau.
var reach: float
## Dáng trở về sau mỗi chuyển động: idle và hai kiểu đứng theo tính cách, sleep, sleep_left, sleep_right hoặc work.
var rest: StringName = &"idle":
	set(value):
		rest = value
		if not is_node_ready():
			return
		if _is_acting():
			# Đang chào hay nhảy mừng dở thì làm nốt đã.
			_player.clear_queue()
			_player.queue(rest)
		else:
			_apply_motion()
## Nhịp thở lúc đứng yên, theo tính cách.
var calm: float = 1.0
## Hướng liếc mắt, mỗi trục từ -1 đến 1: x sang phải của người đứng trước mặt rồng, y lên trên. Đầu vẫn đứng yên.
var gaze: Vector2 = Vector2.ZERO:
	set(value):
		gaze = value.clampf(-1.0, 1.0)
		_body.set_instance_shader_parameter(&"gaze", gaze)
## Đứng im hẳn để chụp ảnh.
var still: bool = false
var _player: AnimationPlayer
var _body: MeshInstance3D
var _look: ShaderMaterial
var _contact: MeshInstance3D
var _fire: TailFire
var _living: ShaderMaterial
var _spirit: DragonSpirit
## Từ mét trong clip ra mét trên đảo hoặc sân đấu.
var _stride_scale: float
var _pace_scale: float
var _breather: Skeleton3D
var _head_bone: int
## Từ khớp đầu tới chót mũi ở dáng nghỉ.
var _snout: Vector3
var _species: Catalog.Species
var _age: DragonState.Age


func _init(species_id: String, age: DragonState.Age = DragonState.Age.ADULT, form: String = "", genes: Dictionary[String, String] = {}, size: float = 1.0) -> void:
	var id: String = species_id if ResourceLoader.exists(FOLDER + species_id + ".scn") else FALLBACK
	var family: int = (id.trim_prefix("DRG_").to_int() - 1) / 5
	var model: Node3D = (load(FOLDER + id + ".scn") as PackedScene).instantiate()
	model.scale = Vector3.ONE * AGE_SIZE[age] * FAMILY_SIZE[family] * size
	_stride_scale = model.scale.z
	_pace_scale = size
	add_child(model)
	_species = Catalog.p1().species(species_id)
	var skeleton: Skeleton3D = model.get_node("Skeleton")
	var head_bone := skeleton.find_bone("head")
	skeleton.set_bone_pose_scale(head_bone, Vector3.ONE * AGE_HEAD[age])
	var body: MeshInstance3D = skeleton.get_node("Body")
	_body = body
	height = body.mesh.get_aabb().end.y * model.scale.y
	# AABB là dáng nghỉ. Đầu rồng nhỏ phóng quanh khớp head, chỉ phần từ khớp tới mũi dài thêm.
	var front := body.mesh.get_aabb().end.z
	var snout := maxf(0.0, front - skeleton.get_bone_global_rest(head_bone).origin.z)
	_age = age
	_breather = skeleton
	_head_bone = head_bone
	_snout = Vector3(0, 0, snout)
	reach = (front + snout * (AGE_HEAD[age] - 1.0)) * model.scale.z
	_living = LivingSkin.dress(body, id, age)
	EvolvedLook.dress(skeleton, body, Catalog.p1().evolution(form))
	var paint: ShaderMaterial
	if form.is_empty() and body.has_meta("hand_painted"):
		paint = body.get_meta("hand_painted")
	elif form.is_empty():
		paint = _paint(id, body.material_override as StandardMaterial3D)
	if paint != null:
		for eye: StringName in [&"eye_left", &"eye_right"]:
			if body.has_meta(eye):
				paint.set_shader_parameter(eye, body.get_meta(eye))
	_look = GeneLook.dress(skeleton, body, id, genes, paint)
	if _look == null and paint != null:
		body.material_override = paint
	if FACE_FRAME.has(id):
		face_frame = FACE_FRAME[id] * height * AGE_HEAD[age]
	elif id == "DRG_023" and age == DragonState.Age.ADULT:
		# Cánh đã bung ở tuổi cuối. Chừa lề cả hai bên trong chân dung 200 px.
		face_frame = Vector3(-0.018, 0.0, 1.06) * height
	# Áp gen trước, sau đó nhân mỗi xương đúng một lần theo tuổi.
	var pilot := PILOTS.has(id)
	_grow(skeleton, "wing_l_upper", AGE_WING[age])
	_grow(skeleton, "wing_r_upper", AGE_WING[age])
	_grow(skeleton, "horns", AGE_CROWN[age] if pilot else AGE_HORN[age])
	var tip_scale := AGE_TIP[age] if pilot else STANDARD_TIP[age]
	_grow(skeleton, "tip", tip_scale)
	_fire = TailFire.light(skeleton, id, age)
	if _fire != null:
		# Lửa gắn dưới xương tip và đã có chiều cao riêng cho từng tuổi.
		_fire.scale /= tip_scale
	if pilot:
		_contact = WoodPaws.shadow(skeleton, body, id)
	_player = model.get_node("Clips")
	# Clip không ghi khớp nào thì khớp ấy về dáng nghỉ, để bàn chân đã dời trong bước đi trở lại chỗ cũ.
	_player.deterministic = true
	_player.add_animation_library("", _book(id, family))
	_player.playback_default_blend_time = 0.2
	for clip: StringName in [&"sleep", &"idle_sit", &"idle_lazy"]:
		# Ngồi xuống, nằm xuống và đứng dậy đều phải từ từ.
		for other: StringName in [&"idle", &"idle_restless", &"idle_sit", &"idle_lazy", &"walk", &"walk_young", &"walk_tired"]:
			if other != clip:
				_player.set_blend_time(clip, other, 0.5)
				_player.set_blend_time(other, clip, 0.6)
	if _player.has_animation(&"fly"):
		# Xổ vòng cuộn, cất mình và hạ xuống cần thời gian hơn đổi bước chân.
		for clip: StringName in [&"walk", &"walk_young", &"walk_tired", &"fly"]:
			_player.set_blend_time(&"idle", clip, 0.5)
			_player.set_blend_time(clip, &"idle", 0.6)
	_player.current_animation_changed.connect(_on_clip)
	_spirit = DragonSpirit.new(self, skeleton, _player)
	skeleton.add_child(_spirit)


static func _book(id: String, family: int) -> AnimationLibrary:
	if _books.has(id):
		return _books[id]
	var book: AnimationLibrary = load(FOLDER + CLIPS[family])
	var steps: String = FOLDER + "steps/" + id + ".res"
	if ResourceLoader.exists(steps):
		var own: AnimationLibrary = load(steps)
		var shared: AnimationLibrary = book
		book = AnimationLibrary.new()
		for clip: StringName in shared.get_animation_list():
			book.add_animation(clip, _fitted(shared.get_animation(clip), own.get_animation(clip)) if own.has_animation(clip) else shared.get_animation(clip))
	_books[id] = book
	return book


## Clip của họ, riêng những khớp có trong [param feet] thì lấy theo loài.
static func _fitted(shared: Animation, feet: Animation) -> Animation:
	var made: Animation = shared.duplicate()
	made.set_meta("ground_speed", feet.get_meta("ground_speed", 0.0))
	for track: int in feet.get_track_count():
		var old: int = made.find_track(feet.track_get_path(track), feet.track_get_type(track))
		if old >= 0:
			made.remove_track(old)
		feet.copy_track(track, made)
	return made


## Lớp nhìn quanh và đong đưa chồng lên clip.
func spirit() -> DragonSpirit:
	return _spirit


## Tốc độ phát để bàn chân của clip đi [param clip] không trượt khi thân đi [param pace] mét mỗi giây.
func step_rate(clip: StringName, pace: float) -> float:
	var ground: float = _player.get_animation(clip).get_meta("ground_speed", 0.0)
	return pace / (ground * _stride_scale) if ground > 0.0 else pace / _pace_scale


## Dùng chung vật liệu theo loài, nhả ảnh khi con cuối cùng rời cảnh.
static func _paint(id: String, source: StandardMaterial3D) -> ShaderMaterial:
	if _paints.has(id):
		var existing := _paints[id].get_ref() as ShaderMaterial
		if existing != null:
			return existing
	var paint := ShaderMaterial.new()
	paint.shader = preload("res://assets/shaders/dragon_hand_painted.gdshader")
	if source.albedo_texture != null:
		paint.set_shader_parameter(&"albedo_tex", source.albedo_texture)
		if source.roughness_texture != null and source.roughness_texture_channel == BaseMaterial3D.TEXTURE_CHANNEL_GREEN:
			paint.set_shader_parameter(&"orm_tex", source.roughness_texture)
	else:
		paint.set_shader_parameter(&"vertex_paint", true)
	_paints[id] = weakref(paint)
	return paint


## Nhân thêm vào cỡ gen đã đặt cho xương.
static func _grow(skeleton: Skeleton3D, title: String, share: float) -> void:
	var bone: int = skeleton.find_bone(title)
	if bone >= 0:
		skeleton.set_bone_pose_scale(bone, skeleton.get_bone_pose_scale(bone) * share)


## Giữa đầu, trong không gian của model này khi đứng yên.
func head() -> Vector3:
	var skeleton: Skeleton3D = find_child("Skeleton", true, false)
	var eyes: Vector3 = skeleton.get_bone_global_rest(skeleton.find_bone("eyes")).origin
	# Đứng yên thì gối hơi chùng, nên cả thân thấp hơn dáng gốc của lưới một chút.
	var base: int = maxi(skeleton.find_bone("pelvis"), skeleton.find_bone("spine_04"))
	var idle: Animation = _player.get_animation(&"idle")
	eyes.y += idle.position_track_interpolate(idle.find_track("Skeleton:" + skeleton.get_bone_name(base), Animation.TYPE_POSITION_3D), 0.0).y - skeleton.get_bone_global_rest(base).origin.y
	return transform * ((skeleton.get_parent() as Node3D).transform * eyes)


func element() -> String:
	return _species.element if _species != null else ""


## Rồng cỡ lớn đã trưởng thành, bước nặng chân.
func is_heavy() -> bool:
	return DragonView.footfall(_species, _age) == "stomp"


func clips() -> AnimationPlayer:
	return _player


## Miệng theo dáng đang diễn, trong không gian của nút cha: ngay trước mũi, bám xương đầu.
func muzzle() -> Vector3:
	var skeleton: Skeleton3D = _breather
	return transform * ((skeleton.get_parent() as Node3D).transform * (skeleton.get_bone_global_pose(_head_bone) * _snout))


## Cho rồng ngậm [param thing] ở chót mũi mà vật vẫn nằm nguyên chỗ trong cây. Trả về móc giữ, xóa móc là nhả.
func hold(thing: Node3D) -> Node3D:
	var hook: BoneAttachment3D = BoneAttachment3D.new()
	hook.bone_name = "head"
	var grip: RemoteTransform3D = RemoteTransform3D.new()
	grip.position = _snout
	grip.update_scale = false
	hook.add_child(grip)
	_breather.add_child(hook)
	grip.remote_path = grip.get_path_to(thing)
	return hook


## Khi chụp chân dung, tính cả phần sừng cao thêm do tuổi và gen.
## Giữ nguyên height dùng cho vùng chạm và chuyển động trên đảo.
func portrait_height() -> float:
	var skeleton: Skeleton3D = find_child("Skeleton", true, false)
	var body: MeshInstance3D = skeleton.get_node("Body")
	if not body.has_meta("hand_painted"):
		return height
	var horns := skeleton.find_bone("horns")
	if horns < 0:
		return height
	var rest := skeleton.get_bone_global_rest(horns)
	var tip := Vector3.UP * body.mesh.get_aabb().end.y
	var posed := skeleton.get_bone_global_pose(horns) * (rest.affine_inverse() * tip)
	return maxf(height, posed.y * (skeleton.get_parent() as Node3D).scale.y)


func _ready() -> void:
	Settings.reduced_motion_changed.connect(_apply_motion)
	_apply_motion()
	if _player.is_playing():
		# Mỗi con thở và ngó nghiêng lệch nhịp nhau, khỏi như một đội đồng diễn.
		_player.seek(randf() * _player.current_animation_length)
	if _contact != null and _contact.get_parent().has_node(^"Evolved"):
		Settings.changed.connect(_adjust_shadow)
		_adjust_shadow()


func _adjust_shadow() -> void:
	WoodPaws.shadow_range(_contact, PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW)


## Bóng gắn với xương chân chỉ dùng khi còn đứng trên mặt đất.
func lift_off() -> void:
	if _contact != null:
		_contact.hide()


func duration(clip: StringName) -> float:
	return _player.get_animation(clip).length


## Đang diễn một clip không lặp.
func _is_acting() -> bool:
	return not Settings.reduced_motion and _player.is_playing() and _player.current_animation != "defeat" \
			and _player.get_animation(_player.current_animation).loop_mode == Animation.LOOP_NONE


## Clip: tên trong tools/models/dragon_clips.gd; attack chạm đòn ở 0,5 s. Clip không lặp tự về [member rest], trừ defeat.
## [param rate] là tốc độ phát. Khi giảm chuyển động chỉ còn đổi sang tư thế gục, hoặc tư thế của [member rest].
func play(clip: StringName, rate: float = 1.0) -> void:
	if Settings.reduced_motion and clip != &"defeat":
		return
	_player.clear_queue()
	# play() cùng clip giữ mốc cũ. Mỗi lần chạm hay ra đòn cần tính lại từ đầu.
	if _player.current_animation == clip and _is_acting():
		_player.seek(0.0)
	_player.play(clip, -1, rate)
	if clip == &"defeat":
		if Settings.reduced_motion:
			_player.play(clip, 0.0)
			_player.seek(_player.current_animation_length, true)
	elif _player.get_animation(clip).loop_mode == Animation.LOOP_NONE:
		_player.queue(rest)


## Gen hiệu ứng chỉ sáng lúc rồng thong thả (species_phenotypes: idle_signature_only).
func _on_clip(clip: String) -> void:
	var idle: bool = clip.begins_with("idle") or clip == "guard" or clip.is_empty()
	_player.speed_scale = calm if idle else 1.0
	if _look != null:
		_look.set_shader_parameter(&"glowing", idle)


func _apply_motion() -> void:
	_spirit.set_alive(not Settings.reduced_motion and not still)
	if _living != null:
		_living.set_shader_parameter(&"speed", 0.0 if Settings.reduced_motion or still else 1.0)
	if _fire != null:
		_fire.set_moving(not Settings.reduced_motion and not still)
	if _look != null:
		_look.set_shader_parameter(&"pulse", 0.0 if Settings.reduced_motion else 1.0)
	if _player.assigned_animation == &"defeat":
		return
	if Settings.reduced_motion or still:
		# Khi dừng ngay, không có khung hình tiếp theo để pha hết dáng cũ.
		_player.play(rest, 0.0)
		_player.seek(0.0, true)
		_player.stop(true)
	else:
		_player.play(rest)

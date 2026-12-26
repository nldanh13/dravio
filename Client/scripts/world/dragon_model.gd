class_name DragonModel
extends Node3D
## Hình một con rồng có xương và chuyển động, dùng chung cho đảo và sân đấu. Mặt nhìn về +Z, chân ở y = 0.

const FOLDER: String = "res://assets/models/dragons/"
const FALLBACK: String = "DRG_001"
const CLIPS: PackedStringArray = ["clips_forest.res", "clips_winged.res", "clips_heavy.res", "clips_serpent.res", "clips_feathered.res", "clips_aquatic.res"]
## Con non đầu to hơn (stage_offsets); cỡ được nâng so với tỷ lệ sinh học 35/65/100 để còn nhìn rõ và chạm được.
const AGE_SIZE: PackedFloat32Array = [0.95, 1.2, 1.45]
const AGE_HEAD: PackedFloat32Array = [1.22, 1.1, 1.0]
## Cánh, sừng và vật ở chót đuôi lớn dần theo tuổi.
const AGE_WING: PackedFloat32Array = [0.42, 0.72, 1.12]
const AGE_HORN: PackedFloat32Array = [0.5, 0.78, 1.0]
const AGE_TIP: PackedFloat32Array = [0.55, 0.8, 1.0]
## Tỷ lệ hiển thị theo họ trên đảo (ART_BIBLE §9), đã thu hẹp để rồng lớn không tràn ô.
const FAMILY_SIZE: PackedFloat32Array = [1.0, 1.1, 1.25, 1.12, 1.02, 1.12]

## Chiều cao tới đỉnh đầu, tính cả cỡ theo tuổi.
var height: float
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
## Đứng im hẳn để chụp ảnh.
var still: bool = false
var _player: AnimationPlayer
var _look: ShaderMaterial
var _fire: TailFire
var _living: ShaderMaterial


func _init(species_id: String, age: DragonState.Age = DragonState.Age.ADULT, form: String = "", genes: Dictionary[String, String] = {}, size: float = 1.0) -> void:
	var id: String = species_id if ResourceLoader.exists(FOLDER + species_id + ".scn") else FALLBACK
	var family: int = (id.trim_prefix("DRG_").to_int() - 1) / 5
	var model: Node3D = (load(FOLDER + id + ".scn") as PackedScene).instantiate()
	model.scale = Vector3.ONE * AGE_SIZE[age] * FAMILY_SIZE[family] * size
	add_child(model)
	var skeleton: Skeleton3D = model.get_node("Skeleton")
	skeleton.set_bone_pose_scale(skeleton.find_bone("head"), Vector3.ONE * AGE_HEAD[age])
	var body: MeshInstance3D = skeleton.get_node("Body")
	height = body.mesh.get_aabb().end.y * model.scale.y
	reach = body.mesh.get_aabb().end.z * model.scale.z
	_living = LivingSkin.dress(body, id, age)
	EvolvedLook.dress(skeleton, body, Catalog.p1().evolution(form))
	_look = GeneLook.dress(skeleton, body, id, genes)
	_grow(skeleton, "wing_l_upper", AGE_WING[age])
	_grow(skeleton, "wing_r_upper", AGE_WING[age])
	_grow(skeleton, "horns", AGE_HORN[age])
	_fire = TailFire.light(skeleton, id, age)
	if _living != null and _fire != null and TailFire.SPECIES.has(id):
		var holder: BoneAttachment3D = skeleton.get_node("sk_tail_tip")
		_living.set_shader_parameter(&"fire_at", skeleton.get_bone_global_rest(skeleton.find_bone(holder.bone_name)) * (holder.get_node("sk_tail_tip") as Marker3D).position)
		_living.set_shader_parameter(&"fire", TailFire.HEIGHT[age])
	if not TailFire.SPECIES.has(id):
		_grow(skeleton, "tip", AGE_TIP[age])
	_player = model.get_node("Clips")
	_player.add_animation_library("", load(FOLDER + CLIPS[family]) as AnimationLibrary)
	_player.playback_default_blend_time = 0.2
	_player.set_blend_time(&"idle", &"sleep", 0.5)
	_player.set_blend_time(&"sleep", &"idle", 0.5)
	_player.current_animation_changed.connect(_on_clip)


## Nhân thêm vào cỡ gen đã đặt cho xương.
static func _grow(skeleton: Skeleton3D, title: String, share: float) -> void:
	var bone: int = skeleton.find_bone(title)
	if bone >= 0:
		skeleton.set_bone_pose_scale(bone, skeleton.get_bone_pose_scale(bone) * share)


## Giữa đầu, trong không gian của model này khi đứng yên.
func head() -> Vector3:
	var skeleton: Skeleton3D = find_child("Skeleton", true, false)
	return transform * ((skeleton.get_parent() as Node3D).transform * skeleton.get_bone_global_rest(skeleton.find_bone("eyes")).origin)


func _ready() -> void:
	Settings.changed.connect(_apply_motion)
	_apply_motion()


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
	_player.play(clip, -1, rate)
	if clip == &"defeat":
		if Settings.reduced_motion:
			_player.play(clip, 0.0)
			_player.seek(_player.current_animation_length, true)
	elif _player.get_animation(clip).loop_mode == Animation.LOOP_NONE:
		_player.queue(rest)


## Gen hiệu ứng chỉ sáng lúc rồng thong thả (species_phenotypes: idle_signature_only).
func _on_clip(clip: String) -> void:
	var idle: bool = clip.begins_with("idle") or clip.is_empty()
	_player.speed_scale = calm if idle else 1.0
	if _look != null:
		_look.set_shader_parameter(&"glowing", idle)


func _apply_motion() -> void:
	if _living != null:
		_living.set_shader_parameter(&"speed", 0.0 if Settings.reduced_motion or still else 1.0)
	if _fire != null:
		_fire.set_moving(not Settings.reduced_motion and not still)
	if _look != null:
		_look.set_shader_parameter(&"pulse", 0.0 if Settings.reduced_motion else 1.0)
	if _player.assigned_animation == &"defeat":
		return
	if Settings.reduced_motion or still:
		_player.play(rest)
		_player.seek(0.0, true)
		_player.stop(true)
	else:
		_player.play(rest)

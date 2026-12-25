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
## Chỉ chạy thử trên một đại diện mỗi họ cho tới khi kiểm xong trên máy thật.
const PILOTS: PackedStringArray = ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026"]
const AGE_CROWN: PackedFloat32Array = [0.42, 0.78, 1.15]
const AGE_TIP: PackedFloat32Array = [0.58, 0.82, 1.15]
## Khung đầu của lưới tạm ở góc chân dung 18°. X, Y dời tâm so với mắt,
## Z là cỡ khung tối thiểu. Đơn vị là chiều cao mẫu khi chưa phóng đầu.
## Đo sẵn ở ba tuổi với sừng thường và sừng dài, chừa ít nhất 4 px trên ảnh 200×200.
## Loài đã vừa khung mặc định không cần bù. Không đọc lưới từ GPU khi chụp.
const FACE_FRAME: Dictionary[String, Vector3] = {
	"DRG_003": Vector3(-0.04, 0.01, 0.0),
	"DRG_004": Vector3(-0.04, 0.015, 0.91),
	"DRG_005": Vector3(-0.06, 0.07, 0.9),
	"DRG_006": Vector3(-0.045, 0.0, 0.90),
	"DRG_007": Vector3(-0.045, -0.045, 0.92),
	"DRG_008": Vector3(-0.05, 0.05, 0.0),
	"DRG_009": Vector3(-0.035, 0.075, 0.89),
	"DRG_010": Vector3(-0.10, -0.075, 1.18),
	"DRG_011": Vector3(-0.045, -0.05, 0.93),
	"DRG_012": Vector3(-0.045, -0.02, 0.84),
	"DRG_013": Vector3(-0.045, -0.04, 0.88),
	"DRG_014": Vector3(-0.05, -0.075, 1.05),
	"DRG_015": Vector3(-0.04, 0.0, 0.83),
	"DRG_016": Vector3(0.022, 0.0, 1.14),
	"DRG_017": Vector3(0.02, -0.05, 0.0),
	"DRG_018": Vector3(0.005, -0.16, 1.03),
	"DRG_019": Vector3(-0.035, 0.035, 0.83),
	"DRG_022": Vector3(-0.02, -0.03, 0.0),
	"DRG_024": Vector3(-0.035, -0.005, 0.0),
	"DRG_026": Vector3(-0.04, -0.01, 0.85),
	"DRG_027": Vector3(-0.045, 0.03, 0.0),
	"DRG_028": Vector3(-0.045, 0.03, 0.84),
	"DRG_029": Vector3(-0.04, -0.04, 0.86),
	"DRG_030": Vector3(-0.04, 0.04, 0.87),
}
## Tỷ lệ hiển thị theo họ trên đảo (ART_BIBLE §9), đã thu hẹp để rồng lớn không tràn ô.
const FAMILY_SIZE: PackedFloat32Array = [1.0, 1.1, 1.25, 1.12, 1.02, 1.12]

## Ba độ tuổi dùng chung khóa chân. Chỉ tính một lần khi nạp Rồng Mộc đầu tiên.
static var _wood_clips: AnimationLibrary
static var _vertex_paint: ShaderMaterial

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
## Đứng im hẳn để chụp ảnh.
var still: bool = false
var _player: AnimationPlayer
var _look: ShaderMaterial
var _contact: MeshInstance3D


func _init(species_id: String, age: DragonState.Age = DragonState.Age.ADULT, form: String = "", genes: Dictionary[String, String] = {}) -> void:
	var id: String = species_id if ResourceLoader.exists(FOLDER + species_id + ".scn") else FALLBACK
	var family: int = (id.trim_prefix("DRG_").to_int() - 1) / 5
	var model: Node3D = (load(FOLDER + id + ".scn") as PackedScene).instantiate()
	model.scale = Vector3.ONE * AGE_SIZE[age] * FAMILY_SIZE[family]
	add_child(model)
	var skeleton: Skeleton3D = model.get_node("Skeleton")
	var head_bone := skeleton.find_bone("head")
	skeleton.set_bone_pose_scale(head_bone, Vector3.ONE * AGE_HEAD[age])
	var body: MeshInstance3D = skeleton.get_node("Body")
	height = body.mesh.get_aabb().end.y * model.scale.y
	# AABB là dáng nghỉ. Đầu rồng nhỏ phóng quanh khớp head, chỉ phần từ khớp tới mũi dài thêm.
	var front := body.mesh.get_aabb().end.z
	var snout := maxf(0.0, front - skeleton.get_bone_global_rest(head_bone).origin.z)
	reach = (front + snout * (AGE_HEAD[age] - 1.0)) * model.scale.z
	EvolvedLook.dress(skeleton, body, Catalog.p1().evolution(form))
	_look = GeneLook.dress(skeleton, body, id, genes)
	if _look == null and form.is_empty() and body.has_meta("hand_painted"):
		body.material_override = body.get_meta("hand_painted") as ShaderMaterial
	if not body.has_meta("hand_painted") and FACE_FRAME.has(id):
		face_frame = FACE_FRAME[id] * height * AGE_HEAD[age]
	if PILOTS.has(id):
		_grow(skeleton, age)
		_contact = WoodPaws.shadow(skeleton, body, id)
		if _look == null and form.is_empty() and not body.has_meta("hand_painted"):
			# Năm lưới tạm lưu màu ở đỉnh. Giữ nguyên shader riêng của gen và tiến hóa.
			if _vertex_paint == null:
				_vertex_paint = ShaderMaterial.new()
				_vertex_paint.shader = preload("res://assets/shaders/dragon_hand_painted.gdshader")
				_vertex_paint.set_shader_parameter(&"vertex_paint", true)
			body.material_override = _vertex_paint
	_player = model.get_node("Clips")
	if id == "DRG_001" and body.has_meta("hand_painted"):
		if _wood_clips == null:
			_wood_clips = WoodPaws.fit(skeleton, load(FOLDER + CLIPS[family]) as AnimationLibrary)
		_player.add_animation_library("", _wood_clips)
	else:
		_player.add_animation_library("", load(FOLDER + CLIPS[family]) as AnimationLibrary)
	_player.playback_default_blend_time = 0.2
	_player.set_blend_time(&"idle", &"sleep", 0.5)
	_player.set_blend_time(&"sleep", &"idle", 0.5)
	_player.current_animation_changed.connect(_on_clip)


## Nhân sau khi áp gen. Cánh chỉ đổi từ khớp vai, các đốt con tự đi theo.
static func _grow(skeleton: Skeleton3D, age: DragonState.Age) -> void:
	for part: String in ["horns", "tip", "wing_l_upper", "wing_r_upper"]:
		var bone := skeleton.find_bone(part)
		if bone >= 0:
			var amount := AGE_TIP[age] if part == "tip" else AGE_CROWN[age]
			skeleton.set_bone_pose_scale(bone, skeleton.get_bone_pose_scale(bone) * amount)


## Giữa đầu, trong không gian của model này khi đứng yên.
func head() -> Vector3:
	var skeleton: Skeleton3D = find_child("Skeleton", true, false)
	return transform * ((skeleton.get_parent() as Node3D).transform * skeleton.get_bone_global_rest(skeleton.find_bone("eyes")).origin)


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
	Settings.changed.connect(_apply_motion)
	_apply_motion()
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

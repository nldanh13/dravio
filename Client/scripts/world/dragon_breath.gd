class_name DragonBreath
extends Node3D
## Hơi thở nhẹ theo nguyên tố, chỉ bay ra đúng lúc con rồng thở mạnh: thở ra khi ngủ, ngáp, vươn vai, mừng rỡ.
## Rồng lớn đã trưởng thành giậm bước thì tung chút bụi. Không có gì chạy thường trực; bật Giảm chuyển động thì tắt.

## Phần của clip lúc hơi ra khỏi miệng. Ngủ: ngực xẹp từ giữa vòng thở.
const BEATS: Dictionary[StringName, PackedFloat32Array] = {
	&"sleep": [0.55], &"sleep_left": [0.55], &"sleep_right": [0.55],
	&"yawn": [0.45], &"stretch": [0.6], &"happy": [0.18, 0.6], &"evolve_pose": [0.4],
}
const STEPS: PackedFloat32Array = [0.25, 0.75]
const BITS: int = 6

## Vẻ của hơi thở từng nguyên tố. rise là độ nổi: âm thì rơi.
class Look extends RefCounted:
	var bit: FxLibrary.Bit
	var color: Color
	var size: float
	var rise: float

	func _init(p_bit: FxLibrary.Bit, p_color: Color, p_size: float, p_rise: float) -> void:
		bit = p_bit
		color = p_color
		size = p_size
		rise = p_rise

static var LOOKS: Dictionary[String, Look] = {
	"fire": Look.new(FxLibrary.Bit.DOT, Color("ff9a3c"), 0.11, 0.7),
	"wood": Look.new(FxLibrary.Bit.LEAF, Color("8fcb5a"), 0.24, -0.25),
	"earth": Look.new(FxLibrary.Bit.PUFF, Color("d9bd93", 0.7), 0.68, 0.1),
	"lightning": Look.new(FxLibrary.Bit.SHARD, Color("ffe978"), 0.21, 0.15),
	"water": Look.new(FxLibrary.Bit.BUBBLE, Color("c4efff"), 0.26, 0.5),
	"ice": Look.new(FxLibrary.Bit.PUFF, Color("eefaff", 0.85), 0.71, 0.2),
	"wind": Look.new(FxLibrary.Bit.PUFF, Color("d5f5e4", 0.7), 0.68, 0.3),
	"light": Look.new(FxLibrary.Bit.DOT, Color("fff0a8"), 0.13, 0.4),
	"dark": Look.new(FxLibrary.Bit.PUFF, Color("8d72c4", 0.6), 0.65, 0.35),
}
static var DUST: Look = Look.new(FxLibrary.Bit.PUFF, Color("e3cfa4", 0.75), 0.71, 0.15)

## Những con đang được theo dõi.
var near: Array[DragonModel] = []
var _emitters: Array[CPUParticles3D] = []
var _next: int = 0
var _clips: Dictionary[int, StringName] = {}
var _parts: Dictionary[int, float] = {}


## [param most] là số luồng hơi cùng lúc.
func _init(most: int) -> void:
	for i: int in most:
		var made: CPUParticles3D = CPUParticles3D.new()
		made.emitting = false
		made.one_shot = true
		made.amount = BITS
		made.explosiveness = 0.55
		made.spread = 16.0
		made.angle_min = -180.0
		made.angle_max = 180.0
		made.damping_min = 0.5
		made.damping_max = 0.8
		made.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		made.color_ramp = _fade()
		made.scale_amount_curve = _swell()
		made.finished.connect(made.hide)
		made.hide()
		add_child(made)
		_emitters.append(made)


func _process(_delta: float) -> void:
	if Settings.reduced_motion:
		return
	for model: DragonModel in near:
		if is_instance_valid(model) and model.is_inside_tree():
			_follow(model)


## Đổi nhóm theo dõi. Con vừa rời nhóm thì quên nhịp cũ của nó.
func watch(models: Array[DragonModel]) -> void:
	near = models
	for id: int in _clips.keys():
		if not is_instance_id_valid(id) or not models.has(instance_from_id(id) as DragonModel):
			_clips.erase(id)
			_parts.erase(id)


func _follow(model: DragonModel) -> void:
	var id: int = model.get_instance_id()
	var clip: StringName = StringName(model.clips().current_animation)
	var walking: bool = clip.begins_with("walk")
	if not BEATS.has(clip) and not (walking and model.is_heavy()):
		_clips.erase(id)
		return
	var part: float = model.clips().current_animation_position / model.clips().current_animation_length
	if _clips.get(id, &"") == clip:
		var before: float = _parts[id]
		if part < before and not walking and not clip.begins_with("sleep"):
			before = 0.0
		if NearSounds.passed(STEPS if walking else BEATS[clip], before, part):
			if walking:
				stomp(model)
			else:
				blow(model, clip.begins_with("sleep"))
	_clips[id] = clip
	_parts[id] = part


## Một hơi từ miệng. [param softly] là hơi thở lúc ngủ: chậm và nhỏ hơn.
func blow(model: DragonModel, softly: bool) -> void:
	# Trong khung hồ sơ, rồng đứng thẳng dưới khung nhìn chứ không dưới một nút 3D.
	var body: Transform3D = model.global_transform * model.transform.affine_inverse()
	var way: Vector3 = model.global_basis.z.normalized() + Vector3.UP * 0.25
	_puff(LOOKS.get(model.element(), DUST), body * model.muzzle(), way, 0.05 * model.height, model.height * (0.4 if softly else 0.75), model.height / 1.6 * (0.8 if softly else 1.0), 1.6 if softly else 1.1)


func stomp(model: DragonModel) -> void:
	_puff(DUST, model.global_position + Vector3(0, 0.08, 0), Vector3.UP, model.reach * 0.55, 0.25, model.height / 1.6, 0.7)


func _puff(look: Look, at: Vector3, way: Vector3, spread_from: float, speed: float, share: float, seconds: float) -> void:
	var made: CPUParticles3D = _emitters[_next]
	_next = (_next + 1) % _emitters.size()
	made.mesh = FxPool.bit_mesh(look.bit)
	made.color = look.color
	made.lifetime = seconds
	made.global_position = at
	made.direction = way
	made.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	made.emission_sphere_radius = spread_from
	made.initial_velocity_min = speed * 0.5
	made.initial_velocity_max = speed
	made.gravity = Vector3(0, look.rise, 0)
	made.scale_amount_min = look.size * share * 0.6
	made.scale_amount_max = look.size * share
	made.show()
	made.restart()


static func _fade() -> Gradient:
	var out: Gradient = Gradient.new()
	out.offsets = PackedFloat32Array([0.0, 0.15, 0.5, 1.0])
	out.colors = PackedColorArray([Color(1, 1, 1, 0), Color.WHITE, Color(1, 1, 1, 0.8), Color(1, 1, 1, 0)])
	return out


static func _swell() -> Curve:
	var out: Curve = Curve.new()
	out.add_point(Vector2(0, 0.35))
	out.add_point(Vector2(0.5, 0.9))
	out.add_point(Vector2(1, 1))
	return out

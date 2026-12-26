class_name Burning
extends Node3D
## Lửa bén trên lưng và đuôi một con rồng, kèm khói. Tắt xèo khi xuống nước, khi được phun nước, hoặc tự tàn.

const TITLE: NodePath = ^"Burning"
const LONGEST: float = 22.0
## Xương để lửa bám, tùy họ có xương nào.
const PLACES: Array[Array] = [["tail_03", "spine_12"], ["pelvis", "spine_07"], ["chest", "spine_04"]]
const TALL: PackedFloat32Array = [0.85, 0.7, 0.55]

var _view: DragonView
var _flames: Array[Node3D] = []
var _smoke: PrankFx
var _age: float = 0.0
var _out: bool = false


static func of(view: DragonView) -> Burning:
	var fire: Burning = view.get_node_or_null(TITLE) as Burning
	return fire if fire != null and not fire._out else null


func _init(view: DragonView) -> void:
	name = "Burning"
	_view = view
	var skeleton: Skeleton3D = view.model().find_child("Skeleton", true, false)
	for i: int in PLACES.size():
		for bone: String in PLACES[i] as Array:
			if skeleton.find_bone(bone) < 0:
				continue
			var hook: BoneAttachment3D = BoneAttachment3D.new()
			hook.bone_name = bone
			skeleton.add_child(hook)
			var flame: TailFire = TailFire.new(TALL[i] * 1.3)
			flame.set_moving(true)
			hook.add_child(flame)
			flame.position = Vector3.UP * (0.0 if i == 0 else 0.22)
			_flames.append(hook)
			break
	_smoke = PrankFx.new(PrankFx.Kind.SMOKE, 12, 1.1, 0.9)
	_smoke.one_shot = false
	_smoke.direction = Vector3.UP
	_smoke.spread = 20.0
	_smoke.initial_velocity_max = 0.8
	_smoke.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	_smoke.emission_sphere_radius = 0.2
	_smoke.position = Vector3.UP * view.model().height * 0.85
	add_child(_smoke)


func _ready() -> void:
	_smoke.emitting = true


func _process(delta: float) -> void:
	_age += delta
	var dip: DragonDip = DragonDip.of(_view)
	if dip != null and dip.phase == DragonDip.Phase.FALL and _view.position.y < DragonDip.WATER:
		put_out()
	elif _age > LONGEST:
		put_out()


## Tắt lửa, bốc một cụm hơi nước.
func put_out() -> void:
	if _out:
		return
	_out = true
	name = "Ashes"
	set_process(false)
	for flame: Node3D in _flames:
		if is_instance_valid(flame):
			flame.queue_free()
	_smoke.emitting = false
	if _view.is_inside_tree() and not Settings.reduced_motion:
		var at: Vector3 = _view.position
		at.y = maxf(at.y, DragonDip.WATER) + _view.model().height * 0.4
		PrankFx.burst(_view.get_parent(), PrankFx.Kind.STEAM, at, 0.4, 14, 1.4)
	var gone: Tween = create_tween()
	gone.tween_interval(1.2)
	gone.tween_callback(queue_free)

class_name IslandFx
extends RefCounted
## Hiệu ứng ngắn trên đảo sau khi máy chủ xác nhận. Mỗi cái tự dọn; bật Giảm chuyển động thì không chạy.

const LAND_TIME: float = 0.24
const DUST_TIME: float = 0.5
const DUST_PUFFS: int = 8
const HEART_TIME: float = 0.9

static var _heart: ArrayMesh


## Công trình vừa đặt nhún một nhịp rồi đứng yên, bụi tỏa quanh chân rộng [param side] ô.
static func land(view: Node3D, bodies: Array[Node3D], side: float) -> void:
	if Settings.reduced_motion:
		return
	for body: Node3D in bodies:
		var tween: Tween = body.create_tween().set_trans(Tween.TRANS_SINE)
		for height: float in [0.88, 1.05, 1.0]:
			tween.tween_property(body, "scale", Vector3(1, height, 1), LAND_TIME / 3)
	var dust: Node3D = Node3D.new()
	view.add_child(dust)
	var spread: Tween = dust.create_tween().set_parallel().set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	for i: int in DUST_PUFFS:
		var way: Vector3 = Vector3.FORWARD.rotated(Vector3.UP, TAU * i / DUST_PUFFS)
		var puff: MeshInstance3D = MeshKit.ball(dust, Palette.SAND, Vector3(0.6, 0.45, 0.6), way * side * 0.5 + Vector3(0, 0.15, 0))
		puff.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		spread.tween_property(puff, "position", way * side * 0.8 + Vector3(0, 0.5, 0), DUST_TIME)
		spread.tween_property(puff, "scale", Vector3.ONE * 0.05, DUST_TIME).set_ease(Tween.EASE_IN)
	spread.chain().tween_callback(dust.queue_free)


## Trái tim bay lên từ [param from], tính theo [param parent].
static func heart(parent: Node3D, from: Vector3) -> void:
	if Settings.reduced_motion:
		return
	if _heart == null:
		var parts: Node3D = Node3D.new()
		MeshKit.ball(parts, Palette.HEALTH, Vector3(0.36, 0.36, 0.2), Vector3(-0.125, 0.125, 0))
		MeshKit.ball(parts, Palette.HEALTH, Vector3(0.36, 0.36, 0.2), Vector3(0.125, 0.125, 0))
		MeshKit.ball(parts, Palette.HEALTH, Vector3(0.34, 0.56, 0.2), Vector3(-0.08, 0, 0), Vector3(0, 0, 42))
		MeshKit.ball(parts, Palette.HEALTH, Vector3(0.34, 0.56, 0.2), Vector3(0.08, 0, 0), Vector3(0, 0, -42))
		_heart = DecorModel.merge(parts)
		parts.free()
	var node: MeshInstance3D = MeshInstance3D.new()
	node.name = "Heart"
	node.mesh = _heart
	node.material_override = DecorModel.paint()
	node.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(node)
	node.position = from
	# Rồng quay hướng nào thì trái tim vẫn quay mặt về máy quay.
	node.global_rotation_degrees = Vector3(IslandCamera.PITCH, IslandCamera.YAW, 0)
	node.scale = Vector3.ONE * 0.2
	var tween: Tween = node.create_tween().set_parallel()
	tween.tween_property(node, "position", from + Vector3(0, 1.0, 0), HEART_TIME).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	tween.tween_property(node, "scale", Vector3.ONE * 1.5, HEART_TIME * 0.35).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	tween.tween_property(node, "scale", Vector3.ONE * 0.05, HEART_TIME * 0.3).set_delay(HEART_TIME * 0.7)
	tween.chain().tween_callback(node.queue_free)

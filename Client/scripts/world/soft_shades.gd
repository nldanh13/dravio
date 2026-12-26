class_name SoftShades
extends MultiMeshInstance3D
## Vệt bóng mờ dưới chân rồng và người, thay cho bóng nắng khi máy không vẽ nổi. Cả đàn chỉ tốn một lượt vẽ.
## Mức thấp không có bóng nắng nên lúc nào cũng dùng; mức trung bình chỉ dùng khi đàn đông.

## Tới chừng này rồng thì máy tầm trung vẫn vẽ bóng nắng thật.
const FEW: int = 10
## Cao hơn mặt đường một chút để không bị đường che.
const LIFT: float = 0.13
const PERSON: Vector2 = Vector2(0.55, 0.45)

var _dragons: Dictionary[String, DragonView]
var _people: IslandPeople
var _casters: Array[Node3D] = []


func _init(dragons: Dictionary[String, DragonView], people: IslandPeople) -> void:
	_dragons = dragons
	_people = people
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# Các vệt di chuyển suốt, nên khỏi tính lại khung bao mỗi khung hình.
	custom_aabb = AABB(Vector3(-200, -1, -200), Vector3(400, 3, 400))
	var mesh: PlaneMesh = PlaneMesh.new()
	mesh.size = Vector2.ONE
	var paint: ShaderMaterial = ShaderMaterial.new()
	paint.shader = preload("res://shaders/soft_shade.gdshader")
	mesh.material = paint
	multimesh = MultiMesh.new()
	multimesh.transform_format = MultiMesh.TRANSFORM_3D
	multimesh.mesh = mesh


func _ready() -> void:
	Settings.changed.connect(refresh)
	# Tween di chuyển và đổi cỡ sau _process. Đo ngay trước lúc vẽ để bóng không trễ một khung.
	RenderingServer.frame_pre_draw.connect(_update_shades)


static func needed(level: String, herd: int, software: bool) -> bool:
	return software or level == PaceKeeper.LOW or level == PaceKeeper.MEDIUM and herd > FEW


## Gọi sau khi đàn rồng hoặc người trên đảo đổi.
func refresh() -> void:
	var on: bool = needed(PaceKeeper.level(Settings.quality, PaceKeeper.memory()), _dragons.size(), Gpu.is_software())
	_casters.clear()
	for view: DragonView in _dragons.values() as Array[DragonView]:
		_take(view, on)
	for person: PersonView in _people.everyone():
		_take(person, on)
	visible = on
	if on:
		multimesh.instance_count = _casters.size()
		_update_shades()


func _take(caster: Node3D, on: bool) -> void:
	_casters.append(caster)
	for node: Node in caster.find_children("*", "MeshInstance3D", true, false):
		# Mào và vầng sáng vốn đã tắt bóng thì để nguyên.
		if node.name == &"Body":
			(node as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF if on else GeometryInstance3D.SHADOW_CASTING_SETTING_ON
		elif caster is DragonView and node.name == &"Contact":
			# Chỉ vẽ bóng theo chân khi đảo không dùng vệt chung của cả đàn.
			(node as MeshInstance3D).visible = not on


## Bề ngang và bề dài của vệt bóng. Cánh xòe không tính, để vệt ôm lấy thân.
static func footprint(model: DragonModel) -> Vector2:
	# Khi lớn lên, rồng đã mặc hình mới nhưng còn đang vươn từ cỡ cũ.
	var long: float = model.reach * 1.9 * model.scale.x
	return Vector2(long * 0.62, long)


func _update_shades() -> void:
	if not is_visible_in_tree() or not can_process():
		return
	for i: int in _casters.size():
		var size: Vector2 = Vector2.ZERO
		if is_instance_valid(_casters[i]) and _casters[i].is_visible_in_tree():
			if _casters[i] is DragonView:
				size = footprint((_casters[i] as DragonView).model())
			elif _casters[i] is PersonView:
				# Người mờ dần bằng cách thu nhỏ, vệt bóng nhỏ theo.
				size = PERSON * ((_casters[i] as PersonView).model.scale.x / PersonView.SIZE.x)
		if size.x < 0.01:
			multimesh.set_instance_transform(i, Transform3D(Basis.from_scale(Vector3.ZERO), Vector3.ZERO))
			continue
		var spot: Vector3 = _casters[i].global_position
		var ground: float = (_casters[i] as DragonView).floor_y if _casters[i] is DragonView else 0.0
		var turn: Basis = Basis(Vector3.UP, _casters[i].rotation.y) * Basis.from_scale(Vector3(size.x, 1, size.y))
		multimesh.set_instance_transform(i, Transform3D(turn, Vector3(spot.x, ground + LIFT, spot.z)))

class_name EvolvedLook
extends RefCounted
## Hình TẠM cho rồng đã tiến hóa, tới khi có model riêng được duyệt: ngả màu theo bảng màu của nhánh,
## thêm mào trên đầu và chót đuôi. Bậc hai có mào lớn hai màu, chót đuôi lớn hơn và thêm bờm gáy. Nhánh Chiến đấu nhọn, nhánh Hộ vệ tròn. Kích thước thân không đổi (D08.13).
## Thay hình thật thì chỉ cần bỏ lời gọi [method dress] trong DragonModel.

## Theo bậc, từ bậc một: độ ngả màu, và số mảnh của mào xếp thành hình quạt sau gáy.
const TINTS: Array[float] = [0.4, 0.55]
const CRESTS: Array[int] = [5, 7]
## Bờm gáy của bậc hai: mỗi mảnh một độ nghiêng sang bên.
const MANE: Array[float] = [-78.0, -40.0, 0.0, 40.0, 78.0]

## Theo màu, độ ngả nằm ở kênh alpha.
static var _skins: Dictionary[Color, StandardMaterial3D] = {}


static func dress(skeleton: Skeleton3D, body: MeshInstance3D, node: Catalog.Evolution) -> void:
	if node == null:
		return
	body.material_override = _skin(body.material_override as StandardMaterial3D, node.accent, TINTS[node.tier - 1])
	var sharp: bool = node.branch == "assault"
	var head: BoneAttachment3D = _on_bone(skeleton, "head")
	var grown: float = 1.0 + 0.3 * (node.tier - 1)
	var second: Color = node.accent.lightened(0.45)
	var crest: int = CRESTS[node.tier - 1]
	for i: int in crest:
		var lean: float = (i - (crest - 1) / 2.0) * 120.0 / (crest - 1)
		var color: Color = node.accent if node.tier == 1 or i % 2 == 0 else second
		var spoke: Node3D = Node3D.new()
		spoke.position = Vector3(0, 0.2, -0.14)
		spoke.rotation_degrees = Vector3(-14, 0, -lean)
		head.add_child(spoke)
		var reach: float = 0.36 + 0.1 * (1.0 - absf(lean) / 60.0)
		if sharp:
			MeshKit.cylinder(spoke, color, 0.1, 0.0, 0.46 * grown, Vector3(0, reach - 0.1 + 0.23 * (grown - 1.0), 0))
		else:
			MeshKit.ball(spoke, color, Vector3(0.27, 0.36 * grown, 0.1), Vector3(0, reach + 0.08 + 0.18 * (grown - 1.0), 0))
	var tip: Node3D = _on_bone(skeleton, _last_tail(skeleton))
	if sharp:
		MeshKit.cylinder(tip, node.accent, 0.1 * grown, 0.0, 0.36 * grown, Vector3(0, 0.05, 0), Vector3(-35, 0, 0))
	else:
		MeshKit.ball(tip, node.accent, Vector3.ONE * 0.26 * grown, Vector3(0, 0.08, 0))
	if node.tier > 1:
		_mane(_on_bone(skeleton, _nape(skeleton)), node.accent, second, sharp)


static func _mane(nape: Node3D, main: Color, second: Color, sharp: bool) -> void:
	for i: int in MANE.size():
		var lock: Node3D = Node3D.new()
		lock.rotation_degrees = Vector3(-50, 0, -MANE[i])
		nape.add_child(lock)
		var color: Color = main if i % 2 == 0 else second
		if sharp:
			MeshKit.cylinder(lock, color, 0.08, 0.0, 0.34, Vector3(0, 0.34, 0))
		else:
			MeshKit.ball(lock, color, Vector3(0.22, 0.26, 0.12), Vector3(0, 0.32, 0))


## Họ rắn không có xương cổ riêng nên lấy đốt sống ngay dưới đầu.
static func _nape(skeleton: Skeleton3D) -> String:
	return "neck_01" if skeleton.find_bone("neck_01") >= 0 else "spine_02"


## Xương đuôi cuối; họ rắn không có đuôi riêng nên lấy đốt sống cuối.
static func _last_tail(skeleton: Skeleton3D) -> String:
	var last: String = ""
	for i: int in skeleton.get_bone_count():
		var title: String = skeleton.get_bone_name(i)
		if (title.begins_with("tail_") or title.begins_with("spine_")) and title > last:
			last = title
	return last


static func _on_bone(skeleton: Skeleton3D, title: String) -> BoneAttachment3D:
	var node: BoneAttachment3D = BoneAttachment3D.new()
	node.bone_name = title
	skeleton.add_child(node)
	return node


static func _skin(plain: StandardMaterial3D, tint: Color, share: float) -> StandardMaterial3D:
	var key: Color = Color(tint, share)
	if not _skins.has(key):
		var made: StandardMaterial3D = plain.duplicate()
		made.albedo_color = Color.WHITE.lerp(tint, share)
		_skins[key] = made
	return _skins[key]

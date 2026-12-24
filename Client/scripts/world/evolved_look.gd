class_name EvolvedLook
extends RefCounted
## Hình TẠM cho rồng đã tiến hóa bậc một, tới khi có model riêng được duyệt: ngả màu theo bảng màu của nhánh,
## thêm mào trên đầu và chót đuôi. Nhánh Chiến đấu nhọn, nhánh Hộ vệ tròn. Kích thước thân không đổi (D08.13).
## Thay hình thật thì chỉ cần bỏ lời gọi [method dress] trong DragonModel.

const TINT: float = 0.4
## Số mảnh của mào, xếp thành hình quạt sau gáy.
const CREST: int = 5

static var _skins: Dictionary[Color, StandardMaterial3D] = {}


static func dress(skeleton: Skeleton3D, body: MeshInstance3D, node: Catalog.Evolution) -> void:
	if node == null:
		return
	body.material_override = _skin(body.material_override as StandardMaterial3D, node.accent)
	var sharp: bool = node.branch == "assault"
	var head: BoneAttachment3D = _on_bone(skeleton, "head")
	for i: int in CREST:
		var lean: float = (i - (CREST - 1) / 2.0) * 30.0
		var spoke: Node3D = Node3D.new()
		spoke.position = Vector3(0, 0.2, -0.14)
		spoke.rotation_degrees = Vector3(-14, 0, -lean)
		head.add_child(spoke)
		var reach: float = 0.36 + 0.1 * (1.0 - absf(lean) / 60.0)
		if sharp:
			MeshKit.cylinder(spoke, node.accent, 0.1, 0.0, 0.46, Vector3(0, reach - 0.1, 0))
		else:
			MeshKit.ball(spoke, node.accent, Vector3(0.27, 0.36, 0.1), Vector3(0, reach + 0.08, 0))
	var tip: Node3D = _on_bone(skeleton, _last_tail(skeleton))
	if sharp:
		MeshKit.cylinder(tip, node.accent, 0.1, 0.0, 0.36, Vector3(0, 0.05, 0), Vector3(-35, 0, 0))
	else:
		MeshKit.ball(tip, node.accent, Vector3.ONE * 0.26, Vector3(0, 0.08, 0))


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


static func _skin(plain: StandardMaterial3D, tint: Color) -> StandardMaterial3D:
	if not _skins.has(tint):
		var made: StandardMaterial3D = plain.duplicate()
		made.albedo_color = Color.WHITE.lerp(tint, TINT)
		_skins[tint] = made
	return _skins[tint]

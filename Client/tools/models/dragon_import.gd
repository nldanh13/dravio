extends RefCounted
## Đổi một con rồng xuất từ Blender (.glb) thành cảnh DRG_xxx.scn mà DragonModel nạp được, và kiểm các quy ước.
## Xương Blender có hướng riêng, còn clip dùng chung của họ cần khớp nghỉ không xoay: ở đây dựng lại bộ xương
## chuẩn tại đúng vị trí khớp của họa sĩ, nên một bộ clip chạy được cho cả năm loài trong họ.

const TRIANGLES: PackedInt32Array = [4500, 1800, 450]
const TEXTURE_SIZE: int = 1024
const FPS: float = 30.0
const BREATH_FORMAT: int = Mesh.ARRAY_CUSTOM_R_FLOAT << Mesh.ARRAY_FORMAT_CUSTOM0_SHIFT
## Da nở nhiều nhất chừng này (mét) khi hít căng, và phần của mỗi xương quanh lồng ngực.
const BREATH: float = 0.035
const LUNGS: Dictionary[String, float] = {
	"chest": 1.0, "pelvis": 0.5, "spine_02": 0.5, "spine_03": 1.0, "spine_04": 1.0, "spine_05": 0.8, "spine_06": 0.4,
}
## Sai số cho phép của LOD1 và LOD2, tính bằng mét ở cỡ gốc. Godot đổi mức khi sai số ấy nhỏ hơn một điểm ảnh.
## LOD2 làm nhòe mặt và sừng, nên chỉ được hiện khi con rồng còn rất nhỏ trên màn hình.
const LOD_ERRORS: PackedFloat32Array = [0.012, 0.12]
## Hai mức Godot tự rút giữ nguyên chỗ trên ảnh màu, nhiều mặt hơn LOD vẽ sẵn nên cho hiện sớm hơn một chút.
const MADE_ERRORS: PackedFloat32Array = [0.018, 0.09]
## Chỉ LOD của Rồng Mộc được dựng tay và kiểm ảnh màu. LOD rút sẵn của loài khác lấy nhầm chỗ trên ảnh,
## nhìn như tranh bị kéo méo, nên bỏ qua và để Godot rút lại từ LOD0.
const DRAWN_LEVELS: PackedStringArray = ["DRG_001"]
const REPRESENTATIVES: PackedStringArray = ["DRG_001", "DRG_006", "DRG_011", "DRG_016", "DRG_021", "DRG_026"]
const CLIPS: PackedStringArray = ["idle", "walk", "eat", "happy", "attack", "hit", "defeat"]
const ATTACK_CONTACT: float = 0.5

## Xương chuẩn từng họ, "tên:cha", cha luôn đứng trước con.
const FOUR_LEGS: String = "root pelvis:root chest:pelvis neck_01:chest head:neck_01 leg_fl_upper:chest leg_fl_lower:leg_fl_upper leg_hl_upper:pelvis leg_hl_lower:leg_hl_upper leg_fr_upper:chest leg_fr_lower:leg_fr_upper leg_hr_upper:pelvis leg_hr_lower:leg_hr_upper tail_01:pelvis tail_02:tail_01 tail_03:tail_02 tail_04:tail_03 eyes:head lids:head horns:head tip:tail_04"
const RIGS: PackedStringArray = [
	FOUR_LEGS,
	FOUR_LEGS + " wing_l_upper:chest wing_l_fore:wing_l_upper wing_r_upper:chest wing_r_fore:wing_r_upper",
	FOUR_LEGS,
	"root spine_04:root spine_03:spine_04 spine_02:spine_03 spine_01:spine_02 head:spine_01 spine_05:spine_04 spine_06:spine_05 spine_07:spine_06 spine_08:spine_07 spine_09:spine_08 spine_10:spine_09 spine_11:spine_10 spine_12:spine_11 spine_13:spine_12 spine_14:spine_13 eyes:head lids:head horns:head tip:spine_14",
	"root pelvis:root chest:pelvis neck_01:chest head:neck_01 leg_l_thigh:pelvis leg_l_shin:leg_l_thigh leg_r_thigh:pelvis leg_r_shin:leg_r_thigh tail_01:pelvis tail_02:tail_01 eyes:head lids:head horns:head tip:tail_02 wing_l_upper:chest wing_l_lower:wing_l_upper wing_r_upper:chest wing_r_lower:wing_r_upper",
	"root pelvis:root chest:pelvis neck_01:chest head:neck_01 fin_fl_upper:chest fin_fl_lower:fin_fl_upper fin_hl_upper:pelvis fin_hl_lower:fin_hl_upper fin_fr_upper:chest fin_fr_lower:fin_fr_upper fin_hr_upper:pelvis fin_hr_lower:fin_hr_upper tail_01:pelvis tail_02:tail_01 tail_03:tail_02 tail_04:tail_03 eyes:head lids:head horns:head tip:tail_04",
]
## Khớp mang cả thân (clip dời khớp này) và chỗ của nó trong clip dùng chung.
const BASES: PackedStringArray = ["pelvis", "pelvis", "pelvis", "spine_04", "pelvis", "pelvis"]
const BASE_PLACES: PackedVector3Array = [Vector3(0, 0.52, -0.3), Vector3(0, 0.52, -0.3), Vector3(0, 0.52, -0.3), Vector3(0, 0.21, 0.1), Vector3(0, 0.56, -0.1), Vector3(0, 0.52, -0.3)]
const HEAD_HEIGHTS: PackedFloat32Array = [0.98, 0.98, 0.98, 1.04, 1.08, 0.98]
## Thiếu thì tự thêm; giá trị là phần sẽ không hoạt động.
const OPTIONAL: Dictionary[String, String] = {"root": "", "eyes": "rồng không chớp mắt", "lids": "rồng không khép mi", "horns": "gen sừng không kéo dài sừng", "tip": "gen đuôi không đổi chót đuôi"}
## Clip không xoay các xương này; code trong game tự co giãn chúng.
const STILL: PackedStringArray = ["root", "eyes", "lids", "horns", "tip"]
const SOCKETS: Dictionary[String, String] = {"sk_mouth": "head", "sk_chest": "chest", "sk_ground": "root", "sk_head_top": "head", "sk_hit": "chest", "sk_tail_tip": "tip"}

const EYE_ZONE: float = 0.25
const RIM: float = 0.3
const RIM_TINT: float = 0.6
const MATTE: float = 0.75

var errors: PackedStringArray = []
var warnings: PackedStringArray = []
## Cảnh để lưu; null khi có lỗi.
var root: Node3D
## Bộ clip của họ sau khi trộn clip trong tệp; null khi tệp không đổi clip nào.
var library: AnimationLibrary
## Số tam giác được vượt: khoang miệng do game đắp thêm (dragon_face.gd) không tính vào phần của họa sĩ.
var room: int = 0
var triangles: PackedInt32Array = [0, 0, 0]

var _id: String
var _family: int
var _scene: Node
var _source: Skeleton3D
## Từ không gian bộ xương trong tệp sang không gian model trong game.
var _place: Transform3D
var _names: PackedStringArray = []
var _parents: PackedInt32Array = []
var _places: PackedVector3Array = []

var _points: PackedVector3Array = []
var _normals: PackedVector3Array = []
var _uvs: PackedVector2Array = []
var _guides: PackedVector2Array = []
var _colors: PackedColorArray = []
var _bones: PackedInt32Array = []
var _weights: PackedFloat32Array = []
var _levels: Array[PackedInt32Array] = [PackedInt32Array(), PackedInt32Array(), PackedInt32Array()]
## Khoảng đỉnh của lưới tròng mắt, đầu và cuối.
var _eyes: Vector2i
var _albedo: Texture2D
var _surface: Texture2D
var _skin: Color
var _belly: Color


static func family_of(id: String) -> int:
	return (id.trim_prefix("DRG_").to_int() - 1) / 5


## [param shared] là bộ clip hiện có của họ. Trả về true khi dùng được.
func convert_scene(scene: Node, id: String, shared: AnimationLibrary) -> bool:
	_scene = scene
	_id = id
	_family = family_of(id)
	for entry: String in RIGS[_family].split(" "):
		_names.append(entry.get_slice(":", 0))
		_parents.append(_names.find(entry.get_slice(":", 1)) if entry.contains(":") else -1)
	var found: Array[Node] = scene.find_children("*", "Skeleton3D", true, false)
	if found.size() != 1:
		errors.append("Cần đúng 1 bộ xương, tệp có %d" % found.size())
		return false
	_source = found[0]
	if not _fit_bones():
		return false
	_read_meshes()
	if _levels[0].is_empty() and errors.is_empty():
		errors.append("Không có lưới nào (hoặc mọi lưới đều tên _LOD1, _LOD2)")
	if not errors.is_empty():
		return false
	_check_shape()
	_mark_zones()
	_read_clips(shared)
	if not errors.is_empty():
		return false
	root = _build()
	return true


# ── Xương ───────────────────────────────────────────────────────────────────

func _fit_bones() -> bool:
	var missing: PackedStringArray = []
	for title: String in _names:
		if _source.find_bone(title) < 0:
			if not OPTIONAL.has(title):
				missing.append(title)
			elif not OPTIONAL[title].is_empty():
				warnings.append("Thiếu xương %s: %s" % [title, OPTIONAL[title]])
	if not missing.is_empty():
		errors.append("Thiếu xương: " + ", ".join(missing))
		return false
	var before: Transform3D = _relative(_source)
	var base: Vector3 = before * _source.get_bone_global_rest(_source.find_bone(BASES[_family])).origin
	var head: Vector3 = before * _source.get_bone_global_rest(_source.find_bone("head")).origin
	if head.z <= base.z or head.y <= base.y:
		errors.append("Đầu phải ở phía +Z và cao hơn %s (trong Blender: mặt quay về -Y, Z hướng lên, xuất với +Y Up)" % BASES[_family])
		return false
	if base.y <= 0.001:
		errors.append("Xương %s nằm dưới mặt đất" % BASES[_family])
		return false
	# Clip dùng chung đặt khớp này ở một chỗ cố định, nên đưa cả con về đúng cỡ đó.
	var goal: Vector3 = BASE_PLACES[_family]
	var ratio: float = goal.y / base.y
	if absf(ratio - 1.0) < 0.01:
		ratio = 1.0
	else:
		warnings.append("Đổi cỡ cả con ×%.3f để xương %s cao %.2f như khung mẫu" % [ratio, BASES[_family], goal.y])
	_place = Transform3D(Basis.from_scale(Vector3.ONE * ratio), Vector3(0, 0, goal.z - base.z * ratio)) * before
	if absf(head.y * ratio / HEAD_HEIGHTS[_family] - 1.0) > 0.25:
		warnings.append("Khớp đầu cao %.2f, khung mẫu là %.2f: xem lại tỷ lệ" % [head.y * ratio, HEAD_HEIGHTS[_family]])
	for i: int in _names.size():
		var index: int = _source.find_bone(_names[i])
		if index >= 0 and _names[i] != "root":
			_places.append(_place * _source.get_bone_global_rest(index).origin)
		else:
			_places.append(_places[_parents[i]] if _parents[i] >= 0 else Vector3.ZERO)
	return true


func _relative(node: Node) -> Transform3D:
	var total: Transform3D = Transform3D.IDENTITY
	while node != null and node != _scene:
		if node is BoneAttachment3D:
			total = _source.get_bone_global_rest(_source.find_bone((node as BoneAttachment3D).bone_name)) * total
		elif node is Node3D:
			total = (node as Node3D).transform * total
		node = node.get_parent()
	return total


## Xương chuẩn gần nhất ở phía trên, để xương phụ của họa sĩ không làm hỏng lưới.
func _standard(index: int) -> int:
	while index >= 0:
		var found: int = _names.find(_source.get_bone_name(index))
		if found >= 0:
			return found
		index = _source.get_bone_parent(index)
	return 0


# ── Lưới ────────────────────────────────────────────────────────────────────

func _read_meshes() -> void:
	var extra: Dictionary[String, bool] = {}
	for node: Node in _scene.find_children("*", "MeshInstance3D", true, false):
		var shape: MeshInstance3D = node
		if shape.mesh == null:
			continue
		var level: int = 0
		for i: int in [1, 2]:
			if shape.name.to_upper().contains("_LOD%d" % i):
				level = i
		if level > 0 and not DRAWN_LEVELS.has(_id):
			continue
		var holders: PackedInt32Array = []
		var moves: Array[Transform3D] = []
		if shape.skin != null:
			for i: int in shape.skin.get_bind_count():
				var bone: int = shape.skin.get_bind_bone(i)
				if bone < 0:
					bone = _source.find_bone(shape.skin.get_bind_name(i))
				holders.append(bone)
				moves.append(_place * _source.get_bone_global_rest(bone) * shape.skin.get_bind_pose(i))
		elif shape.get_parent() is BoneAttachment3D:
			var bone: int = _source.find_bone((shape.get_parent() as BoneAttachment3D).bone_name)
			holders.append(bone)
			moves.append(_place * _source.get_bone_global_rest(bone) * shape.transform)
		else:
			errors.append("Lưới %s chưa gắn vào xương (Armature Deform)" % shape.name)
			continue
		var first: int = _points.size()
		for surface: int in shape.mesh.get_surface_count():
			if shape.mesh is ArrayMesh and (shape.mesh as ArrayMesh).surface_get_primitive_type(surface) != Mesh.PRIMITIVE_TRIANGLES:
				continue
			_read_surface(shape.mesh.surface_get_arrays(surface), shape.get_active_material(surface) as BaseMaterial3D, holders, moves, level, extra)
		if shape.name.begins_with("Eyes_LOD0"):
			_eyes = Vector2i(first, _points.size())
	if not extra.is_empty():
		warnings.append("Xương ngoài bộ chuẩn, đã gộp vào xương cha: " + ", ".join(extra.keys()))


func _read_surface(arrays: Array, material: BaseMaterial3D, holders: PackedInt32Array, moves: Array[Transform3D], level: int, extra: Dictionary[String, bool]) -> void:
	var points: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
	var normals: PackedVector3Array = arrays[Mesh.ARRAY_NORMAL]
	var uvs: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV] if arrays[Mesh.ARRAY_TEX_UV] != null else PackedVector2Array()
	var colors: PackedColorArray = arrays[Mesh.ARRAY_COLOR] if arrays[Mesh.ARRAY_COLOR] != null else PackedColorArray()
	var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES] if arrays[Mesh.ARRAY_BONES] != null else PackedInt32Array()
	var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS] if arrays[Mesh.ARRAY_WEIGHTS] != null else PackedFloat32Array()
	var tint: Color = Color.WHITE
	var zone: float = 1.0
	# Model tự dựng đã ghi sẵn vùng ở alpha; model của họa sĩ thì xem tên vật liệu.
	var zoned: bool = material != null and material.resource_name.is_empty() and not colors.is_empty()
	if material != null:
		var title: String = material.resource_name.to_lower()
		if title.contains("eye"):
			zone = EYE_ZONE
		elif title.contains("hard"):
			zone = 0.0
		tint = material.albedo_color.srgb_to_linear()
		_take_textures(material, uvs)
	elif _albedo != null:
		errors.append("Có phần lưới không có vật liệu")
	var srgb: bool = material != null and material.vertex_color_is_srgb
	var first: int = _points.size()
	var width: int = weights.size() / points.size()
	for i: int in points.size():
		var share: Dictionary[int, float] = {}
		var point: Vector3 = Vector3.ZERO
		var normal: Vector3 = Vector3.ZERO
		var total: float = 0.0
		for k: int in maxi(width, 1):
			var weight: float = weights[i * width + k] if width > 0 else 1.0
			if weight <= 0.0:
				continue
			var bind: int = bones[i * width + k] if width > 0 else 0
			point += moves[bind] * points[i] * weight
			normal += moves[bind].basis * normals[i] * weight
			total += weight
			var bone: int = _standard(holders[bind])
			if _names[bone] != _source.get_bone_name(holders[bind]):
				extra[_source.get_bone_name(holders[bind])] = true
			share[bone] = share.get(bone, 0.0) + weight
		if total <= 0.0:
			errors.append("Có đỉnh không thuộc xương nào")
			return
		var ranked: Array[int] = share.keys()
		ranked.sort_custom(func(a: int, b: int) -> bool: return share[a] > share[b])
		ranked.resize(mini(ranked.size(), 4))
		var kept: float = 0.0
		for bone: int in ranked:
			kept += share[bone]
		for k: int in 4:
			_bones.append(ranked[k] if k < ranked.size() else 0)
			_weights.append(share[ranked[k]] / kept if k < ranked.size() else 0.0)
		_points.append(point / total)
		_normals.append(normal.normalized())
		_uvs.append(uvs[i] if not uvs.is_empty() else Vector2.ZERO)
		var color: Color = Color.WHITE
		if not colors.is_empty():
			color = colors[i].srgb_to_linear() if srgb else colors[i]
		color = (color * tint).linear_to_srgb()
		color.a = colors[i].a if zoned else zone
		_colors.append(color)
	if arrays[Mesh.ARRAY_INDEX] == null:
		for i: int in points.size():
			_levels[level].append(first + i)
	else:
		for index: int in arrays[Mesh.ARRAY_INDEX] as PackedInt32Array:
			_levels[level].append(first + index)


func _take_textures(material: BaseMaterial3D, uvs: PackedVector2Array) -> void:
	var paint: Texture2D = material.albedo_texture
	if _points.is_empty():
		_albedo = paint
		_surface = material.roughness_texture
	elif paint != _albedo:
		errors.append("Mọi vật liệu phải dùng chung một ảnh màu (vật liệu %s khác)" % material.resource_name)
	elif material.roughness_texture != _surface:
		errors.append("Mọi vật liệu phải dùng chung một ảnh ORM (vật liệu %s khác)" % material.resource_name)
	if paint != null and uvs.is_empty():
		errors.append("Có ảnh màu nhưng lưới không có UV")


func _check_shape() -> void:
	for i: int in 3:
		triangles[i] = _levels[i].size() / 3
		if triangles[i] > TRIANGLES[i] + room:
			errors.append("LOD%d có %d tam giác, tối đa %d" % [i, triangles[i], TRIANGLES[i] + room])
	if triangles[2] > 0 and triangles[1] == 0:
		errors.append("Có LOD2 mà thiếu LOD1")
	var low: float = INF
	for index: int in _levels[0]:
		low = minf(low, _points[index].y)
	if absf(low) > 0.08:
		errors.append("Điểm thấp nhất ở y = %.2f; bàn chân phải chạm y = 0" % low)
	for picture: Texture2D in [_albedo, _surface]:
		if picture != null and maxi(picture.get_width(), picture.get_height()) > TEXTURE_SIZE:
			errors.append("Ảnh %d × %d, tối đa %d" % [picture.get_width(), picture.get_height(), TEXTURE_SIZE])
	if _albedo == null:
		warnings.append("Chưa có ảnh màu, dùng màu đỉnh")
	if _surface == null:
		warnings.append("Chưa có ảnh ORM, cả con lì như nhau (roughness %.2f)" % MATTE)


## Ghi thứ gen ngoại hình cần: chỗ trên thân (UV2) và vùng da, bụng, mắt (alpha của màu đỉnh). Xem dragon_genes.gdshaderinc.
func _mark_zones() -> void:
	var path: PackedVector3Array = []
	for title: String in (["head", "spine_01", "spine_02", "spine_03", "spine_04"] if BASES[_family] == "spine_04" else ["head", "neck_01", "chest", "pelvis"]) as Array[String]:
		path.append(_places[_names.find(title)])
	for i: int in _names.size():
		if _names[i].begins_with("tail_") or (_names[i].begins_with("spine_") and _names[i] > "spine_05") or _names[i] == "tip":
			path.append(_places[i])
	# Xương tip đứng trước cánh trong danh sách nhưng luôn sau đuôi, nên đường đi đúng thứ tự.
	var lengths: PackedFloat32Array = [0.0]
	for i: int in range(1, path.size()):
		lengths.append(lengths[-1] + path[i].distance_to(path[i - 1]))
	var skull: int = _names.find("head")
	var picture: Image = _albedo.get_image() if _albedo != null else null
	if picture != null and picture.is_compressed():
		picture = picture.duplicate()
		picture.decompress()
	# Màu lưng và màu bụng lấy ở thân mình, vì mặt dưới của chân và đuôi thường cùng màu lưng.
	var trunk: Dictionary[int, bool] = {}
	for i: int in _names.size():
		if _names[i] in ["pelvis", "chest", "neck_01"] or _names[i].begins_with("spine_"):
			trunk[i] = true
	var paints: PackedColorArray = []
	var sums: Array[Vector3] = [Vector3.ZERO, Vector3.ZERO]
	var counts: PackedInt32Array = [0, 0]
	for i: int in _points.size():
		var best: float = INF
		var along: float = 0.0
		for k: int in path.size() - 1:
			var step: Vector3 = path[k + 1] - path[k]
			if step.length_squared() < 0.000001:
				continue
			var t: float = clampf((_points[i] - path[k]).dot(step) / step.length_squared(), 0, 1)
			var gap: float = _points[i].distance_squared_to(path[k] + step * t)
			if gap < best:
				best = gap
				along = lerpf(lengths[k], lengths[k + 1], t) / lengths[-1]
		for j: int in 4:
			if _bones[i * 4 + j] == skull:
				along -= _weights[i * 4 + j]
		var down: float = acos(clampf(_normals[i].y, -1, 1)) / PI
		_guides.append(Vector2(along, down))
		var paint: Color = _colors[i]
		if picture != null:
			var at: Vector2i = Vector2i(int(fposmod(_uvs[i].x, 1.0) * picture.get_width()), int(fposmod(_uvs[i].y, 1.0) * picture.get_height()))
			paint *= picture.get_pixelv(at)
		paints.append(paint)
		if _colors[i].a == 1.0 and trunk.has(_bones[i * 4]) and (down < 0.4 or down > 0.7):
			var side: int = 0 if down < 0.4 else 1
			sums[side] += Vector3(paint.r, paint.g, paint.b)
			counts[side] += 1
	var back: Vector3 = sums[0] / maxi(counts[0], 1)
	var belly: Vector3 = sums[1] / maxi(counts[1], 1) if counts[1] > 0 else back
	_skin = Color(back.x, back.y, back.z)
	_belly = Color(belly.x, belly.y, belly.z)
	var span: Vector3 = back - belly
	for i: int in _points.size():
		if _colors[i].a != 1.0:
			continue
		var on_back: float = 1.0 - smoothstep(0.6, 0.8, _guides[i].y)
		if span.length() > 0.1:
			on_back = clampf((Vector3(paints[i].r, paints[i].g, paints[i].b) - belly).dot(span) / span.length_squared(), 0, 1)
		_colors[i].a = 0.5 + 0.5 * on_back


# ── Chuyển động ─────────────────────────────────────────────────────────────

func _read_clips(shared: AnimationLibrary) -> void:
	var found: Dictionary[String, Animation] = {}
	for node: Node in _scene.find_children("*", "AnimationPlayer", true, false):
		for title: String in (node as AnimationPlayer).get_animation_list():
			var clip: String = title.get_slice("/", title.get_slice_count("/") - 1)
			clip = clip.get_slice("@", clip.get_slice_count("@") - 1)
			clip = clip.get_slice("|", clip.get_slice_count("|") - 1).to_lower()
			if clip == "reset":
				continue
			if CLIPS.has(clip) or shared.has_animation(clip):
				found[clip] = (node as AnimationPlayer).get_animation(title)
			else:
				warnings.append("Bỏ qua clip lạ: " + title)
	if found.is_empty():
		return
	if not REPRESENTATIVES.has(_id):
		warnings.append("Bỏ qua clip trong tệp: cả họ dùng chung clip của " + REPRESENTATIVES[_family])
		return
	var missing: PackedStringArray = []
	for clip: String in CLIPS:
		if not found.has(clip):
			missing.append(clip)
	if not missing.is_empty():
		warnings.append("Thiếu clip %s: giữ clip đang có" % ", ".join(missing))
	if found.has("attack") and found["attack"].length <= ATTACK_CONTACT:
		errors.append("Clip attack dài %.2f giây, mà chạm đòn ở giây 0,5" % found["attack"].length)
		return
	library = AnimationLibrary.new()
	for clip: String in shared.get_animation_list():
		if not found.has(clip):
			library.add_animation(clip, shared.get_animation(clip))
	for clip: String in found:
		library.add_animation(clip, _retarget(clip, found[clip], shared.get_animation(clip) if shared.has_animation(clip) else null))


## Chép clip sang bộ xương chuẩn: mỗi khớp giữ đúng độ xoay so với dáng nghỉ trong không gian model.
func _retarget(clip: String, from: Animation, old: Animation) -> Animation:
	var tracks: Dictionary[String, int] = {}
	for i: int in from.get_track_count():
		var path: NodePath = from.track_get_path(i)
		if path.get_subname_count() == 1:
			tracks["%s %d" % [path.get_subname(0), from.track_get_type(i)]] = i
	var made: Animation = Animation.new()
	made.length = from.length
	made.loop_mode = old.loop_mode if old != null else from.loop_mode
	made.set_meta("from_glb", _id)
	var base: int = _names.find(BASES[_family])
	var turns: Dictionary[int, int] = {}
	for i: int in _names.size():
		if not STILL.has(_names[i]):
			turns[i] = made.add_track(Animation.TYPE_ROTATION_3D)
			made.track_set_path(turns[i], "Skeleton:" + _names[i])
	var body: int = made.add_track(Animation.TYPE_POSITION_3D)
	made.track_set_path(body, "Skeleton:" + _names[base])
	var blinks: Dictionary[int, int] = {}
	for title: String in ["eyes", "lids"]:
		if tracks.has("%s %d" % [title, Animation.TYPE_SCALE_3D]):
			var index: int = _names.find(title)
			blinks[index] = made.add_track(Animation.TYPE_SCALE_3D)
			made.track_set_path(blinks[index], "Skeleton:" + title)
		elif old != null:
			var track: int = old.find_track("Skeleton:" + title, Animation.TYPE_SCALE_3D)
			if track >= 0:
				old.copy_track(track, made)
	var back: Basis = _place.basis.inverse()
	var steps: int = maxi(ceili(from.length * FPS - 0.01), 1)
	for step: int in steps + 1:
		var t: float = minf(step / FPS, from.length)
		var poses: Array[Transform3D] = []
		var ready: PackedByteArray = []
		poses.resize(_source.get_bone_count())
		ready.resize(_source.get_bone_count())
		var bends: Array[Basis] = []
		for i: int in _names.size():
			var index: int = _source.find_bone(_names[i])
			if index < 0:
				bends.append(bends[_parents[i]] if _parents[i] >= 0 else Basis.IDENTITY)
				continue
			_pose(from, tracks, t, index, poses, ready)
			bends.append(_place.basis * poses[index].basis * _source.get_bone_global_rest(index).basis.inverse() * back)
			var local: Basis = (bends[_parents[i]].inverse() if _parents[i] > 0 else Basis.IDENTITY) * bends[i]
			if turns.has(i):
				made.rotation_track_insert_key(turns[i], t, local.get_rotation_quaternion())
			if blinks.has(i):
				made.scale_track_insert_key(blinks[i], t, local.get_scale())
			if i == base:
				made.position_track_insert_key(body, t, _place * poses[index].origin)
	made.optimize(0.002, 0.01, 4)
	return made


func _pose(from: Animation, tracks: Dictionary[String, int], t: float, index: int, poses: Array[Transform3D], ready: PackedByteArray) -> void:
	if ready[index] == 1:
		return
	var title: String = _source.get_bone_name(index)
	var rest: Transform3D = _source.get_bone_rest(index)
	var spot: Vector3 = rest.origin
	var turn: Quaternion = rest.basis.get_rotation_quaternion()
	var size: Vector3 = rest.basis.get_scale()
	var track: int = tracks.get("%s %d" % [title, Animation.TYPE_POSITION_3D], -1)
	if track >= 0:
		spot = from.position_track_interpolate(track, t)
	track = tracks.get("%s %d" % [title, Animation.TYPE_ROTATION_3D], -1)
	if track >= 0:
		turn = from.rotation_track_interpolate(track, t)
	track = tracks.get("%s %d" % [title, Animation.TYPE_SCALE_3D], -1)
	if track >= 0:
		size = from.scale_track_interpolate(track, t)
	poses[index] = Transform3D(Basis(turn) * Basis.from_scale(size), spot)
	var parent: int = _source.get_bone_parent(index)
	if parent >= 0:
		_pose(from, tracks, t, parent, poses, ready)
		poses[index] = poses[parent] * poses[index]
	ready[index] = 1


# ── Cảnh ────────────────────────────────────────────────────────────────────

func _build() -> Node3D:
	var made: Node3D = Node3D.new()
	made.name = "Dragon"
	var skeleton: Skeleton3D = Skeleton3D.new()
	skeleton.name = "Skeleton"
	made.add_child(skeleton)
	for i: int in _names.size():
		skeleton.add_bone(_names[i])
		skeleton.set_bone_parent(i, _parents[i])
		skeleton.set_bone_rest(i, Transform3D(Basis.IDENTITY, _places[i] - (_places[_parents[i]] if _parents[i] >= 0 else Vector3.ZERO)))
	skeleton.reset_bone_poses()
	var body: MeshInstance3D = MeshInstance3D.new()
	body.name = "Body"
	body.mesh = _mesh()
	body.material_override = _material()
	body.set_meta("skin", _skin)
	body.set_meta("belly", _belly)
	_note_eyes(body)
	skeleton.add_child(body)
	body.skin = skeleton.create_skin_from_rest_transforms()
	body.skeleton = NodePath("..")
	for title: String in SOCKETS:
		_socket(skeleton, title)
	var player: AnimationPlayer = AnimationPlayer.new()
	player.name = "Clips"
	made.add_child(player)
	for node: Node in made.find_children("*", "", true, false):
		node.owner = made
	return made


## Ghi chỗ hai con mắt trong ảnh màu (tâm và bán kính, tính theo UV), để shader dời tròng khi rồng liếc.
func _note_eyes(body: MeshInstance3D) -> void:
	# Đầu có thể nghiêng trong dáng gốc, nên chia hai mắt theo chính tròng mắt chứ không theo xương.
	var span: Rect2 = Rect2(_points[_eyes.x].x, 0.0, 0.0, 0.0)
	for i: int in range(_eyes.x, _eyes.y):
		span = span.expand(Vector2(_points[i].x, 0.0))
	var middle: float = span.get_center().x
	var tiles: Array[Vector3] = []
	for title: String in ["eye_left", "eye_right"]:
		var box: Rect2 = Rect2()
		for i: int in range(_eyes.x, _eyes.y):
			if (_points[i].x < middle) == (title == "eye_left"):
				box = box.expand(_uvs[i]) if box != Rect2() else Rect2(_uvs[i], Vector2.ONE * 0.0001)
		var tile: Vector3 = Vector3(box.get_center().x, box.get_center().y, maxf(box.size.x, box.size.y) * 0.5)
		# Hai mắt chung một ô (Rồng Mộc) thì chỉ ghi một lần, để shader không dời hai lần.
		if box != Rect2() and not tiles.any(func(other: Vector3) -> bool: return other.distance_to(tile) < 0.01):
			tiles.append(tile)
			body.set_meta(title, tile)


## Mỗi đỉnh nở ra bao nhiêu mét khi rồng hít căng: ngực nhiều nhất, bụng vừa, lưng và mai rất ít; đầu, chân, cánh, đuôi không nở.
func _breath() -> PackedFloat32Array:
	var room: PackedFloat32Array = []
	for title: String in _names:
		room.append(LUNGS.get(title, 0.0) as float)
	var chest: int = _source.find_bone("chest")
	# Thân rắn uốn cao thấp tùy chỗ nên không tính theo độ cao.
	var ridge: float = (_place * _source.get_bone_global_rest(chest).origin).y if chest >= 0 else INF
	var swell: PackedFloat32Array = []
	for i: int in _points.size():
		var share: float = 0.0
		for k: int in 4:
			share += room[_bones[i * 4 + k]] * _weights[i * 4 + k]
		var down: float = acos(clampf(_normals[i].y, -1, 1)) / PI
		# Gai, lá và mai trên lưng đứng yên; ức nhô ra trước thì vẫn nở dù ở cao.
		var soft: float = maxf(1.0 - smoothstep(0.05, 0.28, _points[i].y - ridge), smoothstep(0.1, 0.7, _normals[i].z))
		swell.append(BREATH * share * lerpf(0.15, 1.0, smoothstep(0.2, 0.55, down) * soft))
	return swell


func _mesh() -> ArrayMesh:
	var arrays: Array = []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = _points
	arrays[Mesh.ARRAY_NORMAL] = _normals
	arrays[Mesh.ARRAY_COLOR] = _colors
	arrays[Mesh.ARRAY_TEX_UV] = _uvs
	arrays[Mesh.ARRAY_TEX_UV2] = _guides
	arrays[Mesh.ARRAY_BONES] = _bones
	arrays[Mesh.ARRAY_WEIGHTS] = _weights
	arrays[Mesh.ARRAY_CUSTOM0] = _breath()
	arrays[Mesh.ARRAY_INDEX] = _levels[0]
	var levels: Dictionary = {}
	for i: int in 2:
		if not _levels[i + 1].is_empty():
			levels[LOD_ERRORS[i]] = _levels[i + 1]
	var importer: ImporterMesh = ImporterMesh.new()
	importer.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays, [], levels, null, "", BREATH_FORMAT)
	if levels.is_empty():
		importer.generate_lods(25.0, 60.0, [])
		for i: int in mini(importer.get_surface_lod_count(0), MADE_ERRORS.size()):
			levels[MADE_ERRORS[i]] = importer.get_surface_lod_indices(0, i)
			triangles[i + 1] = importer.get_surface_lod_indices(0, i).size() / 3
		importer = ImporterMesh.new()
		importer.add_surface(Mesh.PRIMITIVE_TRIANGLES, arrays, [], levels, null, "", BREATH_FORMAT)
		if DRAWN_LEVELS.has(_id):
			warnings.append("Tệp không có _LOD1, _LOD2: Godot tự tạo mức chi tiết")
	return importer.get_mesh()


## StandardMaterial3D chứ không phải shader riêng, vì hình tiến hóa và gen ngoại hình đọc vật liệu này để ngả màu.
func _material() -> StandardMaterial3D:
	var made: StandardMaterial3D = StandardMaterial3D.new()
	made.vertex_color_use_as_albedo = true
	made.vertex_color_is_srgb = true
	made.albedo_texture = _albedo
	made.diffuse_mode = BaseMaterial3D.DIFFUSE_TOON
	made.roughness = MATTE
	if _surface != null:
		made.roughness = 1.0
		made.roughness_texture = _surface
		made.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_GREEN
	made.rim_enabled = true
	made.rim = RIM
	made.rim_tint = RIM_TINT
	return made


## Điểm gắn hiệu ứng: BoneAttachment3D bám xương, nút con cùng tên ở đúng chỗ. Họa sĩ đặt Empty hoặc xương cùng tên thì theo đó.
func _socket(skeleton: Skeleton3D, title: String) -> void:
	var bone: String = SOCKETS[title]
	if _names.find(bone) < 0:
		bone = "spine_02"
	var holder: BoneAttachment3D = BoneAttachment3D.new()
	holder.name = title
	holder.bone_name = bone
	skeleton.add_child(holder)
	var point: Marker3D = Marker3D.new()
	point.name = title
	point.position = _socket_place(title, _names.find(bone)) - _places[_names.find(bone)]
	holder.add_child(point)


func _socket_place(title: String, bone: int) -> Vector3:
	var own: int = _source.find_bone(title)
	if own >= 0:
		return _place * _source.get_bone_global_rest(own).origin
	for node: Node in _scene.find_children(title + "*", "Node3D", true, false):
		if node is BoneAttachment3D:
			continue
		var fix: Transform3D = _place * _relative(_source).affine_inverse()
		return fix * _relative(node).origin
	var way: Vector3 = Vector3.ZERO
	match title:
		"sk_mouth", "sk_chest": way = Vector3.BACK
		"sk_head_top": way = Vector3.UP
		"sk_tail_tip": way = (_places[bone] - _places[_parents[bone]]).normalized()
	var best: Vector3 = _places[bone]
	if way == Vector3.ZERO:
		return best
	for index: int in _levels[0]:
		if _bones[index * 4] == bone and _colors[index].a >= (0.5 if way != Vector3.UP else 0.0) and (absf(_points[index].x) < 0.12 or title == "sk_tail_tip") and _points[index].dot(way) > best.dot(way):
			best = _points[index]
	return best

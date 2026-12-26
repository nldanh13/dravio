extends RefCounted
## Thêm khớp cho rồng có chân sau khi nhập model: eo, đốt cổ thứ hai, cổ chân (chim thêm bàn chân) và đuôi nhiều đốt hơn.
## Tệp .glb giữ bộ xương gốc của họ; ở đây chỉ tính chỗ khớp mới từ lưới và chia lại trọng số dọc theo từng đoạn, không đổi lưới.
## Khớp mới đứng yên thì con rồng y như trước. Họ rắn đã có mười bốn đốt nên không thêm.
## Hàm, tai và chót cánh thêm ở dragon_face.gd, gọi luôn từ đây.

const Face := preload("dragon_face.gd")
## Số đốt đuôi mới, chia đều từ gốc đuôi tới chót.
const TAIL: int = 6
const BIRD_TAIL: int = 4
## Chỗ khớp theo chiều cao khớp hông. Bốn chân: gối (khuỷu), cổ chân. Chim: gối nằm sát thân, cổ chân, gốc ngón.
const LEG: PackedFloat32Array = [0.57, 0.24]
const BIRD_LEG: PackedFloat32Array = [0.70, 0.40, 0.09]
## Độ rộng vùng chuyển tiếp quanh khớp, so với đoạn ngắn hơn trong hai đoạn kề.
const SOFT: float = 0.42

## Một chuỗi khớp nối tiếp, thay trọng số của [member old] bằng các đốt [member names].
class Chain:
	var old: PackedStringArray = []
	var names: PackedStringArray = []
	var places: PackedVector3Array = []
	## Đo theo độ cao (chân) thay vì theo chỗ gần nhất trên đường gấp khúc.
	var by_height: bool = false
	var _starts: PackedFloat32Array = []
	var _end: float

	## Chỗ của [param point] tính dọc theo chuỗi.
	func along(point: Vector3) -> float:
		if _starts.is_empty():
			var total: float = 0.0
			for i: int in names.size():
				_starts.append(total)
				total += _step(places[i], places[i + 1]) if i + 1 < places.size() else 0.0
			_end = total
		if by_height:
			return places[0].y - (point.y if names.size() < 4 else _bird_height(point))
		var best: float = INF
		var found: float = 0.0
		for i: int in places.size() - 1:
			var way: Vector3 = places[i + 1] - places[i]
			var t: float = (point - places[i]).dot(way) / way.length_squared()
			t = clampf(t, -INF if i == 0 else 0.0, 1.0)
			var gap: float = point.distance_squared_to(places[i] + way * t)
			if gap < best:
				best = gap
				found = _starts[i] + t * way.length()
		return found

	## Ngón chim xòe xa ống chân nên tính là thấp hơn: cả mặt trên lẫn gan ngón cùng theo một khớp, không bị xé khi nhấc chân.
	func _bird_height(point: Vector3) -> float:
		var ankle: Vector3 = places[2]
		var stalk: Vector3 = ankle.lerp(places[3], clampf((ankle.y - point.y) / (ankle.y - places[3].y), 0.0, 1.0))
		var away: float = Vector2(point.x - stalk.x, point.z - stalk.z).length() / places[0].y
		return point.y - maxf(away - 0.05, 0.0) * 2.0 * places[0].y * (1.0 - smoothstep(0.5, 0.95, (point.y - places[3].y) / (ankle.y - places[3].y)))

	func _step(from: Vector3, to: Vector3) -> float:
		return from.y - to.y if by_height else from.distance_to(to)

	func share(point: Vector3) -> PackedFloat32Array:
		var at: float = along(point)
		var steps: PackedFloat32Array = [1.0]
		for i: int in range(1, names.size()):
			var after: float = (_starts[i + 1] if i + 1 < _starts.size() else _end) - _starts[i]
			var before: float = _starts[i] - _starts[i - 1]
			var soft: float = SOFT * minf(before, after if after > 0.01 else before)
			steps.append(smoothstep(_starts[i] - soft, _starts[i] + soft, at))
		var out: PackedFloat32Array = []
		for i: int in names.size():
			out.append(steps[i] - (steps[i + 1] if i + 1 < steps.size() else 0.0))
		return out

var _skeleton: Skeleton3D
var _points: PackedVector3Array
var _bones: PackedInt32Array
var _weights: PackedFloat32Array
var _names: PackedStringArray = []


## [param scene] là cảnh của loài [param id] (nút Skeleton/Body). Trả về false khi không có gì để thêm.
static func add(scene: Node, id: String) -> bool:
	var skeleton: Skeleton3D = scene.get_node("Skeleton")
	var bare: bool = skeleton.find_bone("waist") < 0 and skeleton.find_bone("spine_04") < 0
	if bare:
		new()._add(skeleton, skeleton.get_node("Body") as MeshInstance3D)
	return Face.add(scene, id) or bare


## Tên xương của họ sau khi thêm khớp, đúng thứ tự trong cảnh; [param rig] là chuỗi "tên:cha" trong dragon_import.gd.
static func names_of(rig: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for entry: String in Face.entries(_extended(rig)):
		out.append(entry.get_slice(":", 0))
	return out


## Như [method names_of] nhưng còn cả xương cha: "tên:cha tên:cha ...".
static func rig_of(rig: String) -> String:
	return " ".join(Face.entries(_extended(rig)))


static func _extended(rig: String) -> PackedStringArray:
	var entries: PackedStringArray = rig.split(" ")
	if rig.contains("spine_04"):
		return entries
	var bird: bool = rig.contains("leg_l_thigh")
	var last: String = "tail_%02d" % (BIRD_TAIL if bird else TAIL)
	var out: PackedStringArray = []
	for entry: String in entries:
		var title: String = entry.get_slice(":", 0)
		match title:
			"chest": out.append_array(["waist:pelvis", "chest:waist"])
			"head": out.append_array(["neck_02:neck_01", "head:neck_02"])
			"tip": out.append("tip:" + last)
			_:
				if title.begins_with("tail_"):
					if title == "tail_01":
						out.append(entry)
						for i: int in range(2, last.right(2).to_int() + 1):
							out.append("tail_%02d:tail_%02d" % [i, i - 1])
					continue
				out.append(entry)
				if title.ends_with("_lower") and not title.begins_with("wing_"):
					out.append("%s:%s" % [title.replace("_lower", "_foot"), title])
				elif title.ends_with("_shin"):
					out.append_array(["%s:%s" % [title.replace("_shin", "_foot"), title], "%s:%s" % [title.replace("_shin", "_toes"), title.replace("_shin", "_foot")]])
	return out


func _add(skeleton: Skeleton3D, body: MeshInstance3D) -> void:
	_skeleton = skeleton
	var arrays: Array = body.mesh.surface_get_arrays(0)
	_points = arrays[Mesh.ARRAY_VERTEX]
	_weights = arrays[Mesh.ARRAY_WEIGHTS]
	for index: int in arrays[Mesh.ARRAY_BONES] as PackedInt32Array:
		_bones.append(body.skin.get_bind_bone(index))
	var entries: PackedStringArray = []
	var places: Dictionary[String, Vector3] = {}
	for i: int in skeleton.get_bone_count():
		var above: int = skeleton.get_bone_parent(i)
		_names.append(skeleton.get_bone_name(i))
		entries.append(_names[i] + (":" + skeleton.get_bone_name(above) if above >= 0 else ""))
		places[_names[i]] = skeleton.get_bone_global_rest(i).origin
	entries = _extended(" ".join(entries))
	var chains: Array[Chain] = _chains(places)
	for chain: Chain in chains:
		for i: int in chain.names.size():
			places[chain.names[i]] = chain.places[i]
	_weigh(body, entries, chains)
	_rebuild(entries, places)
	body.skin = skeleton.create_skin_from_rest_transforms()


func _chains(places: Dictionary[String, Vector3]) -> Array[Chain]:
	var out: Array[Chain] = []
	var trunk: Chain = Chain.new()
	trunk.old = ["pelvis", "chest"]
	trunk.names = ["pelvis", "waist", "chest"]
	trunk.places = [places["pelvis"], places["pelvis"].lerp(places["chest"], 0.5), places["chest"], places["chest"] + (places["chest"] - places["pelvis"]) * 0.5]
	out.append(trunk)
	var neck: Chain = Chain.new()
	neck.old = ["neck_01"]
	neck.names = ["neck_01", "neck_02"]
	neck.places = [places["neck_01"], places["neck_01"].lerp(places["head"], 0.5), places["head"]]
	out.append(neck)
	out.append(_tail(places))
	for tag: String in ["leg_fl", "leg_fr", "leg_hl", "leg_hr", "fin_fl", "fin_fr", "fin_hl", "fin_hr", "leg_l", "leg_r"]:
		if places.has(tag + "_upper") or places.has(tag + "_thigh"):
			out.append(_leg(tag, places))
	return out


func _tail(places: Dictionary[String, Vector3]) -> Chain:
	var made: Chain = Chain.new()
	var line: PackedVector3Array = []
	var i: int = 1
	while places.has("tail_%02d" % i):
		made.old.append("tail_%02d" % i)
		line.append(places["tail_%02d" % i])
		i += 1
	line.append(places["tip"])
	var total: float = 0.0
	for k: int in line.size() - 1:
		total += line[k].distance_to(line[k + 1])
	var count: int = BIRD_TAIL if places.has("leg_l_thigh") else TAIL
	for k: int in count + 1:
		if k < count:
			made.names.append("tail_%02d" % (k + 1))
		made.places.append(_walk(line, total * k / count))
	return made


static func _walk(line: PackedVector3Array, far: float) -> Vector3:
	for i: int in line.size() - 1:
		var step: float = line[i].distance_to(line[i + 1])
		if far <= step + 0.0001:
			return line[i].lerp(line[i + 1], minf(far / step, 1.0))
		far -= step
	return line[-1]


func _leg(tag: String, places: Dictionary[String, Vector3]) -> Chain:
	var made: Chain = Chain.new()
	var bird: bool = places.has(tag + "_thigh")
	made.by_height = true
	made.old = [tag + ("_thigh" if bird else "_upper"), tag + ("_shin" if bird else "_lower")]
	made.names = made.old.duplicate()
	made.names.append(tag + "_foot")
	if bird:
		made.names.append(tag + "_toes")
	var hip: Vector3 = places[made.old[0]]
	made.places = [hip]
	var heights: PackedFloat32Array = BIRD_LEG if bird else LEG
	# Chân sau: gối đưa ra trước, cổ chân lùi. Chân trước ngược lại: khuỷu lùi, cổ tay đưa ra trước.
	var fore: float = -1.0 if tag.contains("_f") else 1.0
	# Có loài đuôi chạm đất còn bàn chân cao hơn một chút, nên gốc ngón tính từ gan bàn chân thật.
	var sole: float = _sole(made.old) if bird else 0.0
	for i: int in heights.size():
		var at: Vector3 = _middle(made.old, hip, places[made.old[1]], hip.y * heights[i] + (sole if i == 2 else 0.0))
		at.z += [0.05, -0.03, 0.0][i] * fore * hip.y
		made.places.append(at)
	made.places.append(Vector3(made.places[-1].x, 0.0, made.places[-1].z))
	return made


## Độ cao thấp nhất của phần da theo hẳn xương chân.
func _sole(old: PackedStringArray) -> float:
	var low: float = INF
	for i: int in _points.size():
		var held: float = 0.0
		for k: int in range(i * 4, i * 4 + 4):
			if old.has(_names[_bones[k]]):
				held += _weights[k]
		if held > 0.6:
			low = minf(low, _points[i].y)
	return low if low < INF else 0.0


## Tâm của ống chân ở độ cao [param height].
func _middle(old: PackedStringArray, hip: Vector3, knee: Vector3, height: float) -> Vector3:
	var low: Vector3 = Vector3(INF, 0, INF)
	var high: Vector3 = Vector3(-INF, 0, -INF)
	for i: int in _points.size():
		if absf(_points[i].y - height) > hip.y * 0.07:
			continue
		var held: float = 0.0
		for k: int in range(i * 4, i * 4 + 4):
			if old.has(_names[_bones[k]]):
				held += _weights[k]
		if held > 0.6:
			low = low.min(_points[i])
			high = high.max(_points[i])
	var line: Vector3 = hip.lerp(knee, clampf((hip.y - height) / (hip.y - knee.y), 0.0, 1.3))
	if low.x == INF:
		return Vector3(line.x, height, line.z)
	var middle: Vector3 = (low + high) * 0.5
	# Lưới thưa có thể lệch, nên không để khớp chạy xa đường hông tới gối cũ.
	var most: float = hip.y * 0.16
	return Vector3(line.x + clampf(middle.x - line.x, -most, most), height, line.z + clampf(middle.z - line.z, -most, most))


func _weigh(body: MeshInstance3D, entries: PackedStringArray, chains: Array[Chain]) -> void:
	var index: Dictionary[String, int] = {}
	for i: int in entries.size():
		index[entries[i].get_slice(":", 0)] = i
	var owner: Dictionary[String, Chain] = {}
	for chain: Chain in chains:
		for title: String in chain.old:
			owner[title] = chain
	var data: PackedByteArray = []
	data.resize(_points.size() * 16)
	var boxes: Array[AABB] = []
	boxes.resize(entries.size())
	boxes.fill(AABB(Vector3.ZERO, -Vector3.ONE))
	for i: int in _points.size():
		var share: Dictionary[int, float] = {}
		var held: Dictionary[Chain, float] = {}
		for k: int in range(i * 4, i * 4 + 4):
			if _weights[k] <= 0.0:
				continue
			var title: String = _names[_bones[k]]
			if owner.has(title):
				held[owner[title]] = held.get(owner[title], 0.0) + _weights[k]
			else:
				share[index[title]] = share.get(index[title], 0.0) + _weights[k]
		for chain: Chain in held.keys():
			# Da giữa bụng cũng dính chút đùi, gập chân là bụng bị kéo theo. Phần đó trả về cho thân.
			# Họ chim chỉ từ gối trở lên: ngón chân bên trong cũng gần giữa thân, trả về thì bàn chân bị kéo thành mảng.
			if chain.by_height:
				var part: float = held[chain] * (1.0 - smoothstep(0.2, 0.6, _points[i].x / chain.places[0].x))
				if chain.names.size() > 3:
					part *= smoothstep(0.45, 0.7, _points[i].y / chain.places[0].y)
				held[chain] -= part
				held[chains[0]] = held.get(chains[0], 0.0) + part
		for chain: Chain in held:
			var parts: PackedFloat32Array = chain.share(_points[i])
			for j: int in parts.size():
				if parts[j] > 0.0:
					share[index[chain.names[j]]] = share.get(index[chain.names[j]], 0.0) + parts[j] * held[chain]
		var ranked: Array[int] = share.keys()
		ranked.sort_custom(func(a: int, b: int) -> bool: return share[a] > share[b])
		ranked.resize(mini(ranked.size(), 4))
		var total: float = 0.0
		for bone: int in ranked:
			total += share[bone]
		var left: int = 65535
		for j: int in range(ranked.size() - 1, -1, -1):
			# Phần làm tròn dồn vào xương nặng nhất để tổng luôn đủ.
			var part: int = left if j == 0 else mini(roundi(share[ranked[j]] / total * 65535.0), left)
			left -= part
			data.encode_u16(i * 16 + j * 2, ranked[j])
			data.encode_u16(i * 16 + 8 + j * 2, part)
			if part > 0:
				boxes[ranked[j]] = AABB(_points[i], Vector3.ZERO) if boxes[ranked[j]].size.x < 0.0 else boxes[ranked[j]].expand(_points[i])
	# Chỉ thay phần trọng số trong bề mặt, nên lưới, UV và ba mức chi tiết giữ nguyên từng byte.
	var surfaces: Array = body.mesh.get(&"_surfaces")
	var surface: Dictionary = surfaces[0].duplicate()
	surface["skin_data"] = data
	surface["bone_aabbs"] = boxes
	var made: ArrayMesh = ArrayMesh.new()
	made.set(&"_surfaces", [surface])
	body.mesh = made


func _rebuild(entries: PackedStringArray, places: Dictionary[String, Vector3]) -> void:
	var holders: Dictionary[BoneAttachment3D, String] = {}
	for node: Node in _skeleton.get_children():
		if node is BoneAttachment3D:
			holders[node as BoneAttachment3D] = (node as BoneAttachment3D).bone_name
	_skeleton.clear_bones()
	for i: int in entries.size():
		var title: String = entries[i].get_slice(":", 0)
		_skeleton.add_bone(title)
		var above: String = entries[i].get_slice(":", 1) if entries[i].contains(":") else ""
		if not above.is_empty():
			_skeleton.set_bone_parent(i, _skeleton.find_bone(above))
		_skeleton.set_bone_rest(i, Transform3D(Basis.IDENTITY, places[title] - (places[above] if not above.is_empty() else Vector3.ZERO)))
	_skeleton.reset_bone_poses()
	for holder: BoneAttachment3D in holders:
		holder.bone_name = holders[holder]

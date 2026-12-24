extends RefCounted
## Nặn thân liền khối từ các khối tròn hòa vào nhau, rồi phủ lưới (surface nets) lên bề mặt.
## Màu và trọng số xương ở mỗi đỉnh lấy theo khối gần nhất.

const FAR: float = 9.0

class Part extends RefCounted:
	var a: Vector3
	var b: Vector3
	var ra: float
	var rb: float
	## Khác 0 thì là khối bầu dục tâm a.
	var radius: Vector3 = Vector3.ZERO
	var to_local: Basis = Basis.IDENTITY
	var bone: int = 0
	var color: Color
	var belly: Color
	## Hướng mặt bụng; Vector3.ZERO là không có bụng.
	var belly_side: Vector3 = Vector3.ZERO
	var belly_edge: float = 0.45

## Vệt màu loang trên da: má hồng, đốm, tất chân.
class Stain extends RefCounted:
	var center: Vector3
	var radius: float
	var color: Color

var parts: Array[Part] = []
var stains: Array[Stain] = []
var blend: float = 0.07


func ball(center: Vector3, radius: Vector3, bone: int, color: Color, basis: Basis = Basis.IDENTITY) -> Part:
	var part: Part = Part.new()
	part.a = center
	part.radius = radius
	part.to_local = basis.transposed()
	return _add(part, bone, color)


func limb(from: Vector3, to: Vector3, from_radius: float, to_radius: float, bone: int, color: Color) -> Part:
	var part: Part = Part.new()
	part.a = from
	part.b = to
	part.ra = from_radius
	part.rb = to_radius
	return _add(part, bone, color)


func stain(center: Vector3, radius: float, color: Color) -> void:
	var made: Stain = Stain.new()
	made.center = center
	made.radius = radius
	made.color = color
	stains.append(made)


func _add(part: Part, bone: int, color: Color) -> Part:
	part.bone = bone
	part.color = color
	part.belly = color
	parts.append(part)
	return part


static func _distance(part: Part, p: Vector3) -> float:
	if part.radius != Vector3.ZERO:
		var q: Vector3 = part.to_local * (p - part.a)
		var k0: float = (q / part.radius).length()
		var k1: float = (q / (part.radius * part.radius)).length()
		return k0 * (k0 - 1.0) / k1 if k1 > 0.0001 else -minf(part.radius.x, minf(part.radius.y, part.radius.z))
	var axis: Vector3 = part.b - part.a
	var t: float = clampf((p - part.a).dot(axis) / axis.length_squared(), 0, 1)
	return p.distance_to(part.a + axis * t) - lerpf(part.ra, part.rb, t)


func distance(p: Vector3) -> float:
	var result: float = FAR
	for part: Part in parts:
		var d: float = _distance(part, p)
		var h: float = maxf(blend - absf(result - d), 0.0) / blend
		result = minf(result, d) - h * h * blend * 0.25
	return result


func _normal(p: Vector3) -> Vector3:
	const E: float = 0.004
	return (Vector3(1, -1, -1) * distance(p + Vector3(E, -E, -E)) + Vector3(-1, -1, 1) * distance(p + Vector3(-E, -E, E))
		+ Vector3(-1, 1, -1) * distance(p + Vector3(-E, E, -E)) + Vector3.ONE * distance(p + Vector3(E, E, E))).normalized()


## Kéo điểm bất kỳ về đúng mặt da, để gắn mắt, sừng, đốm.
func surface(p: Vector3, direction: Vector3) -> Vector3:
	var spot: Vector3 = p
	for i: int in 24:
		spot -= direction * distance(spot) * 0.8
	return spot


func normal_at(p: Vector3) -> Vector3:
	return _normal(p)


func mesh_into(builder: RefCounted, cell: float) -> void:
	var low: Vector3 = Vector3.ONE * FAR
	var high: Vector3 = -low
	for part: Part in parts:
		var spread: Vector3 = Vector3.ONE * maxf(part.radius.x, maxf(part.radius.y, part.radius.z)) if part.radius != Vector3.ZERO else Vector3.ONE * maxf(part.ra, part.rb)
		low = low.min(part.a - spread)
		high = high.max(part.a + spread)
		if part.radius == Vector3.ZERO:
			low = low.min(part.b - spread)
			high = high.max(part.b + spread)
	low -= Vector3.ONE * cell * 2
	# Lưới đối xứng qua mặt phẳng x = 0.
	low.x = -ceilf(maxf(-low.x, high.x + cell * 2) / cell) * cell
	high.x = -low.x
	var size: Vector3i = Vector3i(((high - low) / cell).ceil()) + Vector3i.ONE * 3
	var field: PackedFloat32Array = []
	field.resize(size.x * size.y * size.z)
	field.fill(FAR)
	const BLOCK: int = 4
	for bz: int in range(0, size.z, BLOCK):
		for by: int in range(0, size.y, BLOCK):
			for bx: int in range(0, size.x, BLOCK):
				var middle: Vector3 = low + (Vector3(bx, by, bz) + Vector3.ONE * BLOCK * 0.5) * cell
				var gap: float = distance(middle)
				if absf(gap) > cell * BLOCK * 1.5:
					if gap < 0:
						for z: int in range(bz, mini(bz + BLOCK, size.z)):
							for y: int in range(by, mini(by + BLOCK, size.y)):
								for x: int in range(bx, mini(bx + BLOCK, size.x)):
									field[x + size.x * (y + size.y * z)] = -FAR
					continue
				for z: int in range(bz, mini(bz + BLOCK, size.z)):
					for y: int in range(by, mini(by + BLOCK, size.y)):
						for x: int in range(bx, mini(bx + BLOCK, size.x)):
							field[x + size.x * (y + size.y * z)] = distance(low + Vector3(x, y, z) * cell)
	var step: PackedInt32Array = [1, size.x, size.x * size.y]
	var made: Dictionary[int, int] = {}
	for z: int in size.z - 1:
		for y: int in size.y - 1:
			for x: int in size.x - 1:
				var at: int = x + size.x * (y + size.y * z)
				var inside: int = 0
				for corner: int in 8:
					if field[at + (corner & 1) * step[0] + (corner >> 1 & 1) * step[1] + (corner >> 2 & 1) * step[2]] < 0:
						inside += 1
				if inside == 0 or inside == 8:
					continue
				var sum: Vector3 = Vector3.ZERO
				var crossings: int = 0
				for axis: int in 3:
					var u: int = (axis + 1) % 3
					var v: int = (axis + 2) % 3
					for side: int in 4:
						var origin: Vector3i = Vector3i.ZERO
						origin[u] = side & 1
						origin[v] = side >> 1
						var first: int = at + origin.x * step[0] + origin.y * step[1] + origin.z * step[2]
						var da: float = field[first]
						var db: float = field[first + step[axis]]
						if (da < 0) != (db < 0):
							var spot: Vector3 = Vector3(origin)
							spot[axis] = da / (da - db)
							sum += spot
							crossings += 1
				var place: Vector3 = low + (Vector3(x, y, z) + sum / crossings) * cell
				for i: int in 2:
					place -= _normal(place) * distance(place)
				made[at] = _vertex(builder, place)
	for at: int in made:
		var x: int = at % size.x
		var y: int = at / size.x % size.y
		var z: int = at / step[2]
		var here: Vector3i = Vector3i(x, y, z)
		for axis: int in 3:
			var u: int = (axis + 1) % 3
			var v: int = (axis + 2) % 3
			if here[u] == 0 or here[v] == 0 or (field[at] < 0) == (field[at + step[axis]] < 0):
				continue
			var b: int = made[at - step[u]]
			var c: int = made[at - step[u] - step[v]]
			var d: int = made[at - step[v]]
			builder.add_face(made[at], b, c)
			builder.add_face(made[at], c, d)


func _vertex(builder: RefCounted, place: Vector3) -> int:
	var normal: Vector3 = _normal(place)
	var color: Color = Color(0, 0, 0)
	var total: float = 0.0
	var under: float = 0.0
	var pull: Dictionary[int, float] = {}
	for part: Part in parts:
		var d: float = maxf(_distance(part, place), 0.0)
		var near: float = exp(-d / (blend * 0.28))
		var skin: Color = part.color
		if part.belly_side != Vector3.ZERO:
			var share: float = smoothstep(part.belly_edge - 0.07, part.belly_edge + 0.07, normal.dot(part.belly_side))
			skin = skin.lerp(part.belly, share)
			under += share * near
		color += skin * near
		total += near
		var hold: float = exp(-d / (blend * 0.75))
		pull[part.bone] = maxf(pull.get(part.bone, 0.0), hold)
	color /= maxf(total, 1e-9)
	builder.zone = 1.0 - 0.5 * under / maxf(total, 1e-9)
	for spot: Stain in stains:
		var cover: float = 1.0 - smoothstep(0.55, 1.0, place.distance_to(spot.center) / spot.radius)
		color = color.lerp(spot.color, cover * spot.color.a)
	color.a = 1.0
	var index: int = builder.add_vertex(place, normal, color)
	builder.zone = 0.0
	var names: Array[int] = pull.keys()
	names.sort_custom(func(a: int, b: int) -> bool: return pull[a] > pull[b])
	var sum: float = 0.0
	for i: int in mini(4, names.size()):
		sum += pull[names[i]]
	for i: int in 4:
		var used: bool = i < names.size() and sum > 0
		builder.bones[index * 4 + i] = names[i] if used else 0
		builder.weights[index * 4 + i] = pull[names[i]] / sum if used else 0.0
	return index

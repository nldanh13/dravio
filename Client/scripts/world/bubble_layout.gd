class_name BubbleLayout
extends RefCounted
## Xếp bong bóng thu hoạch trên màn hình: nhìn xa thì nhỏ lại, và không cái nào đè lên cái nào.

const LARGEST: float = 84.0
const SMALLEST: float = 50.0
const GAP: float = 4.0
const PASSES: int = 24


## Đường kính bong bóng theo khoảng cách camera.
static func diameter(distance: float) -> float:
	return clampf(78.0 * IslandCamera.START_DISTANCE / distance, SMALLEST, LARGEST)


## Đẩy các điểm ra xa nhau cho tới khi cách nhau ít nhất [param apart]. Điểm đứng riêng thì giữ nguyên chỗ.
static func spread(points: PackedVector2Array, apart: float) -> PackedVector2Array:
	var out: PackedVector2Array = points.duplicate()
	for turn: int in PASSES:
		var moved: bool = false
		for i: int in out.size():
			for j: int in range(i + 1, out.size()):
				var way: Vector2 = out[j] - out[i]
				var gap: float = way.length()
				if gap >= apart - 0.5:
					continue
				# Trùng hẳn chỗ thì tách theo hướng riêng của từng cặp.
				var push: Vector2 = way / gap if gap > 0.01 else Vector2.from_angle(j * 2.4)
				out[i] -= push * (apart - gap) / 2
				out[j] += push * (apart - gap) / 2
				moved = true
		if not moved:
			break
	return out

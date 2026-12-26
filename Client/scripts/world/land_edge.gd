class_name LandEdge
extends Node3D
## Biển "Mở rộng" ở mép đảo phía camera, và viền của vùng mới trong lúc đang mở rộng.

const ID: String = "land"
## Khoảng cách từ vùng xây tới biển báo lúc đảo nhỏ nhất: trên cát, ngoài hàng cây.
const OUT: float = 4.4
const BARK: Color = Color("8a6240")

var _shown: Vector3i = Vector3i(-1, -1, -1)


func refresh(state: IslandState) -> void:
	var now: Vector3i = Vector3i(state.land_step, int(LandRules.has_sign(state)), int(state.land_ends_at > 0))
	if now == _shown:
		return
	_shown = now
	for child: Node in get_children():
		child.queue_free()
	if now.y == 0:
		return
	var area: Rect2i = LandRules.area(state)
	var spot: Node3D = Node3D.new()
	spot.position = Vector3(area.position.x + area.size.x / 2.0, -0.4, -(area.position.y - OUT * area.size.y / Catalog.UNLOCKED_GRID))
	spot.rotation_degrees.y = IslandCamera.YAW
	add_child(spot)
	for side: float in [-0.7, 0.7]:
		MeshKit.box(spot, BARK, Vector3(0.16, 2.5, 0.16), Vector3(side, -0.6, 0))
	MeshKit.box(spot, Palette.HONEY, Vector3(2.0, 0.9, 0.14), Vector3(0, 0.95, 0.06))
	# Mũi tên hai đầu: đảo rộng ra.
	for way: float in [-1.0, 1.0]:
		for tilt: float in [-45.0, 45.0]:
			MeshKit.box(spot, BARK, Vector3(0.42, 0.12, 0.06), Vector3(way * 0.62, 1.34 + tilt / 45.0 * 0.12, 0.16), Vector3(0, 0, -way * tilt))
	MeshKit.box(spot, BARK, Vector3(1.3, 0.12, 0.06), Vector3(0, 1.34, 0.16))
	spot.add_child(WorldTarget.new(WorldTarget.Kind.EDGE, ID, Vector3(2.6, 2.2, 1.6)))
	if state.land_ends_at > 0:
		_frame(LandRules.square(LandRules.next(state).grid))


## Chân biển báo, INF khi chưa có biển.
func sign_place() -> Vector3:
	for child: Node in get_children():
		if child is Node3D and child is not MeshInstance3D and not child.is_queued_for_deletion():
			return (child as Node3D).position
	return Vector3.INF


func _frame(area: Rect2i) -> void:
	var middle: Vector2 = Vector2(area.get_center())
	var half: float = area.size.x / 2.0
	for side: float in [-1.0, 1.0]:
		MeshKit.box(self, Color(Palette.HONEY, 0.7), Vector3(area.size.x, 0.08, 0.25), Vector3(middle.x, 0, -middle.y + side * half))
		MeshKit.box(self, Color(Palette.HONEY, 0.7), Vector3(0.25, 0.08, area.size.x), Vector3(middle.x + side * half, 0, -middle.y))

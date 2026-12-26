class_name DragonSigns
extends RefCounted
## Dấu trên đầu những con rồng cần người chơi để ý: đói, kiệt sức, yếu, hoặc vừa tiến hóa xong (UX05 C-21).

## Đàn bị bỏ quên lâu thì chỉ treo chừng này dấu, để cảnh không rối và không tốn lượt vẽ.
const MOST: int = 12
## So với bong bóng thu hoạch.
const SHARE: float = 0.62
const ABOVE: float = 1.0

var _dragons: Dictionary[String, DragonView]
var _signs: Dictionary[String, Sprite3D] = {}


func _init(dragons: Dictionary[String, DragonView]) -> void:
	_dragons = dragons


## Chỉ chia số dấu có hạn cho rồng hiện trên đảo, việc gấp hơn đứng trước.
static func wanted(state: IslandState, now: int, shown: Array[String]) -> Dictionary[String, String]:
	var done: PackedStringArray = []
	for item: EvolutionRules.Running in EvolutionRules.finished(state, now):
		done.append(item.dragon)
	var found: Dictionary[String, String] = {}
	for dragon: DragonState in state.dragons:
		if not shown.has(dragon.id) or ExpeditionRules.is_away(dragon):
			continue
		var mark: String = MoodRules.sign_of(dragon, done.has(dragon.id))
		if not mark.is_empty():
			found[dragon.id] = mark
	var out: Dictionary[String, String] = {}
	for kind: String in ["hungry", "tired", "sick", "evolved"]:
		for id: String in found:
			if found[id] == kind and out.size() < MOST:
				out[id] = kind
	return out


func refresh(state: IslandState) -> void:
	var marks: Dictionary[String, String] = wanted(state, Session.server_now(), _dragons.keys())
	for id: String in _signs.keys():
		# Rồng rời đảo thì dấu đã bị xóa cùng nó.
		if not is_instance_valid(_signs[id]):
			_signs.erase(id)
		elif not marks.has(id) or _signs[id].get_parent() != _dragons[id]:
			_signs[id].queue_free()
			_signs.erase(id)
	for id: String in marks:
		if not _signs.has(id):
			_signs[id] = _hang(_dragons[id])
		_signs[id].texture = Art.sign_of(marks[id])
		_signs[id].position.y = _dragons[id].height() + ABOVE


static func _hang(dragon: DragonView) -> Sprite3D:
	var node: Sprite3D = Sprite3D.new()
	node.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	node.no_depth_test = true
	node.fixed_size = true
	node.render_priority = 1
	dragon.add_child(node)
	return node


## Cỡ dấu theo khoảng cách camera; nhìn cả đảo thì cất hết.
func fit(camera: IslandCamera) -> void:
	for id: String in _signs:
		var node: Sprite3D = _signs[id]
		if is_instance_valid(node):
			node.visible = not camera.is_overview()
			node.pixel_size = _side(camera) / node.texture.get_width() * camera.pixel_unit()


static func _side(camera: IslandCamera) -> float:
	return BubbleLayout.diameter(camera.distance()) * SHARE


## Khi rồng đi ngang nhau, ưu tiên dấu có tâm gần ngón tay nhất.
func at(screen: Vector2, camera: IslandCamera) -> WorldTarget:
	var radius := _side(camera) * 0.5
	var closest := INF
	var picked: WorldTarget
	for id: String in _signs:
		var node: Sprite3D = _signs[id]
		if not is_instance_valid(node) or not node.is_visible_in_tree() or not _dragons.has(id):
			continue
		var away := camera.unproject_position(node.global_position).distance_squared_to(screen)
		if away <= radius * radius and away < closest:
			closest = away
			picked = _dragons[id].target()
	return picked

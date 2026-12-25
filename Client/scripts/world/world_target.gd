class_name WorldTarget
extends StaticBody3D
## Vùng chạm của một công trình, con rồng, chướng ngại hoặc ô đất. Camera bắn tia vào đây.

enum Kind { BUILDING, DRAGON, SPOT, OBSTACLE, EDGE, DECOR, LEADER }

const LAYER: int = 2
const DRAGON_SHAPES: StringName = &"island_dragon_shapes"

var kind: Kind
var id: String


func _init(p_kind: Kind, p_id: String, size: Vector3) -> void:
	kind = p_kind
	id = p_id
	collision_layer = LAYER
	collision_mask = 0
	var shape: BoxShape3D = BoxShape3D.new()
	shape.size = size
	var node: CollisionShape3D = CollisionShape3D.new()
	node.shape = shape
	node.position.y = size.y / 2
	if kind == Kind.DRAGON:
		node.add_to_group(DRAGON_SHAPES)
	add_child(node)

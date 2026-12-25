class_name ObstacleState
extends RefCounted
## Một bụi cây, cây đổ hoặc tảng đá trên đảo.

var id: String = ""
var type_id: String = ""
var cell: Vector2i = Vector2i.ZERO
## Lúc dọn xong, 0 khi chưa ai dọn.
var clear_at: int = 0
var reward: int = 0

class_name Decoration
extends RefCounted
## Một món trang trí đang đứng trên đảo.

var id: String = ""
var type_id: String = ""
var cell: Vector2i = Vector2i.ZERO
## Góc xoay theo chiều kim đồng hồ: 0, 90, 180 hoặc 270.
var turn: int = 0

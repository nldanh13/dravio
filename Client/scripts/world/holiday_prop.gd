class_name HolidayProp
extends MeshInstance3D
## Món trang trí ngày lễ đứng ở góc Nhà chính. Chỉ để ngắm: không chiếm ô, không chạm được.

const SHAPES: Dictionary[String, String] = {
	"christmas": "ChristmasTree",
	"halloween": "PumpkinTrio",
	"tet": "TetBlossom",
	"valentine": "HeartBlossom",
	"mid_autumn": "StarLantern",
}
const PARTY: String = "BalloonGift"


func _init(holiday: String) -> void:
	name = "HolidayProp"
	mesh = load("%s%s.res" % [BuildingView.PROPS, SHAPES.get(holiday, PARTY)])

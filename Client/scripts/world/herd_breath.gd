class_name HerdBreath
extends DragonBreath
## Hơi thở của đàn rồng trên đảo: chỉ vài con gần tâm nhìn nhất, và chỉ khi máy quay đủ gần để thấy.

const FARTHEST: float = 46.0
## Nhìn được tới bao xa quanh tâm nhìn, so với khoảng cách máy quay.
const REACH: float = 0.45
const LOOK_EVERY: float = 0.35
## Số con được theo dõi theo mức đồ họa.
const MOST: Dictionary[String, int] = {PaceKeeper.LOW: 2, PaceKeeper.MEDIUM: 4, PaceKeeper.HIGH: 6}

var _camera: IslandCamera
var _dragons: Dictionary[String, DragonView]


func _init(camera: IslandCamera, dragons: Dictionary[String, DragonView]) -> void:
	super(MOST[PaceKeeper.HIGH])
	_camera = camera
	_dragons = dragons


func _ready() -> void:
	var clock: Timer = Timer.new()
	clock.timeout.connect(look)
	add_child(clock)
	clock.start(LOOK_EVERY)


## Chọn lại những con đang ở gần.
func look() -> void:
	var out: Array[DragonModel] = []
	if Router.depth() == 0 and not Settings.reduced_motion and _camera.distance() < FARTHEST:
		var seen: Vector3 = _camera.view()
		var middle: Vector3 = Vector3(seen.x, 0, seen.y)
		var found: Array[DragonView] = []
		for id: String in _dragons:
			if _dragons[id].is_visible_in_tree() and _dragons[id].global_position.distance_to(middle) < seen.z * REACH:
				found.append(_dragons[id])
		found.sort_custom(func(a: DragonView, b: DragonView) -> bool:
			return a.global_position.distance_squared_to(middle) < b.global_position.distance_squared_to(middle))
		found.resize(mini(found.size(), MOST[PaceKeeper.level(Settings.quality, PaceKeeper.memory())]))
		for view: DragonView in found:
			out.append(view.model())
	watch(out)

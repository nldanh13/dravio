class_name HerdNeeds
extends Node
## Rồng rảnh tỏ ra mình đang đói hay vừa no: đói thì ngó về nông trại hoặc giậm chân đòi ăn khi máy quay ở gần,
## vừa được cho ăn thì vui thêm hai phút (IMP §9, AN12 §5). Chỉ để nhìn, suy từ trạng thái máy chủ gửi.

enum Wish { NONE, FOOD, PLAY }

## Mỗi lượt chỉ một con tỏ ý, để đàn đông không cùng nhún một lúc.
const TICK: float = 4.0
## Máy quay gần hơn chừng này thì rồng đói xin thẳng người chơi, xa hơn thì ngó về nông trại.
const CLOSE: float = 40.0
const HAPPY_FOR: int = 120_000
## Mỗi con tối đa một lần trong chừng này mili giây.
const REST: Dictionary[Wish, int] = {Wish.FOOD: 60_000, Wish.PLAY: 25_000}

var _camera: IslandCamera
var _dragons: Dictionary[String, DragonView]
var _fed_at: Dictionary[String, int] = {}
var _shown_at: Dictionary[String, int] = {}


func _init(camera: IslandCamera, dragons: Dictionary[String, DragonView]) -> void:
	_camera = camera
	_dragons = dragons


func _ready() -> void:
	var clock: Timer = Timer.new()
	clock.timeout.connect(tell)
	add_child(clock)
	clock.start(TICK)


func fed(id: String) -> void:
	_fed_at[id] = Time.get_ticks_msec()
	# Vừa ăn đã có động tác riêng, một lúc sau mới tới lượt nhảy mừng.
	_shown_at[id] = Time.get_ticks_msec() - REST[Wish.PLAY] / 2


## [param since_fed] là số mili giây từ lần ăn gần nhất, âm nếu chưa thấy ăn.
static func wish(dragon: DragonState, since_fed: int) -> Wish:
	if dragon.satiety < MoodRules.HUNGRY:
		return Wish.FOOD
	return Wish.PLAY if since_fed >= 0 and since_fed < HAPPY_FOR else Wish.NONE


func tell() -> void:
	if Settings.reduced_motion or Session.state == null or not Session.state.account.tutorial_done or _camera.is_overview():
		return
	var now: int = Time.get_ticks_msec()
	var ids: Array[String] = _dragons.keys()
	ids.shuffle()
	for id: String in ids:
		var dragon: DragonState = Session.state.dragon(id)
		var view: DragonView = _dragons[id]
		if dragon == null or not view.can_be_petted() or not _camera.is_position_in_frustum(view.global_position):
			continue
		var want: Wish = wish(dragon, now - _fed_at[id] if _fed_at.has(id) else -1)
		if want == Wish.NONE or _shown_at.has(id) and now - _shown_at[id] < REST[want]:
			continue
		_shown_at[id] = now
		_show(view, want)
		return


func _show(view: DragonView, want: Wish) -> void:
	var farm: BuildingState = Session.state.building_of_type(IslandState.FARM)
	if want == Wish.PLAY:
		view.gesture_at(deg_to_rad(DragonView.REST_YAW), &"happy")
	elif farm == null or _camera.distance() <= CLOSE:
		view.gesture_at(deg_to_rad(DragonView.REST_YAW), &"beg_food")
	else:
		var way: Vector3 = RoadView.middle(Vector2i(farm.x, farm.y)) - view.position
		view.gesture_at(atan2(way.x, way.z), &"beg_food")

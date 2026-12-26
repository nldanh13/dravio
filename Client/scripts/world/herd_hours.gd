class_name HerdHours
extends Node
## Đàn rồng đáp lại lúc trời đổi buổi: vươn vai khi bình minh, ngáp khi hoàng hôn, ngước nhìn trời khi vào đêm (AN11 §8).
## Mỗi buổi chỉ vài con, lệch giờ nhau, và chỉ con đang rảnh trong khung hình.

const CLIPS: Dictionary[SkyRules.Phase, StringName] = {
	SkyRules.Phase.DAWN: &"stretch",
	SkyRules.Phase.DUSK: &"yawn",
	SkyRules.Phase.NIGHT: &"look_sky",
}
const MOST: int = 5
const MOST_LOW: int = 3
const SPREAD: float = 60.0

## Trễ nhất bao nhiêu giây sau đầu buổi; bài kiểm rút ngắn lại.
static var spread: float = SPREAD

var _dragons: Dictionary[String, DragonView]
var _turn: int = 0


func _init(dragons: Dictionary[String, DragonView]) -> void:
	_dragons = dragons


func greet(phase: SkyRules.Phase) -> void:
	_turn += 1
	if not CLIPS.has(phase) or Settings.reduced_motion:
		return
	var ids: Array[String] = _dragons.keys()
	ids.shuffle()
	var left: int = MOST_LOW if PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW else MOST
	for id: String in ids:
		if left == 0:
			return
		if _can_play(_dragons[id], CLIPS[phase]):
			left -= 1
			get_tree().create_timer(randf() * spread).timeout.connect(_play.bind(id, CLIPS[phase], _turn))


func _play(id: String, clip: StringName, turn: int) -> void:
	# Trong lúc chờ, người chơi có thể đã kéo sang chỗ khác, mở màn con hoặc bật giảm chuyển động.
	if turn != _turn or Settings.reduced_motion:
		return
	var view: DragonView = _dragons.get(id)
	if _can_play(view, clip):
		view.gesture(clip)


static func _can_play(view: DragonView, clip: StringName) -> bool:
	if not is_instance_valid(view) or not view.is_visible_in_tree() or not view.can_process() or not view.can_gesture(clip):
		return false
	var camera := view.get_viewport().get_camera_3d()
	return camera != null and camera.is_position_in_frustum(view.global_position)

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
	var camera: Camera3D = get_viewport().get_camera_3d()
	var left: int = MOST_LOW if PaceKeeper.level(Settings.quality, PaceKeeper.memory()) == PaceKeeper.LOW else MOST
	for id: String in ids:
		if left == 0:
			return
		var view: DragonView = _dragons[id]
		if camera.is_position_in_frustum(view.global_position) and view.can_gesture(CLIPS[phase]):
			left -= 1
			get_tree().create_timer(randf() * spread).timeout.connect(_play.bind(id, CLIPS[phase], _turn))


func _play(id: String, clip: StringName, turn: int) -> void:
	# Trong lúc chờ, con rồng có thể đã đi làm, đi ngủ hoặc rời đảo.
	if turn == _turn and _dragons.has(id) and _dragons[id].can_gesture(clip):
		_dragons[id].gesture(clip)

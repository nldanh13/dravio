class_name TripFlights
extends Node3D
## Rồng đi thám hiểm cất cánh khỏi đảo và hạ cánh khi về (D15 §2.2), thay vì tự dưng biến mất hoặc hiện ra.
## Cảnh đợi tới khi người chơi nhìn thấy đảo. Con thật vẫn do đàn rồng quản, ở đây chỉ có con diễn thay.

const FLIGHT: float = 3.0
## Cả đội nối đuôi nhau, mỗi con chậm hơn con trước chừng này giây.
const GAP: float = 0.25
const FAR: float = 46.0
const HIGH: float = 11.0
## Bay chếch ngang màn hình (độ), về phía còn rộng chỗ, để thấy được lâu.
const SLANT: float = 55.0
## Quay về đảo trễ hơn chừng này giây thì coi như đội đã đi khuất.
const FRESH: int = 30_000

class Trip extends RefCounted:
	var dragon: DragonState
	var leaving: bool
	var at: Vector3
	var since: int = Time.get_ticks_msec()
	var landing: DragonView
	var tween: Tween

var _dragons: Dictionary[String, DragonView]
var _waiting: Array[Trip] = []
var _flying: Dictionary[DragonModel, Trip] = {}


func _init(dragons: Dictionary[String, DragonView]) -> void:
	_dragons = dragons


func _ready() -> void:
	Router.changed.connect(play)
	Settings.changed.connect(_apply_motion)


func _apply_motion() -> void:
	if not Settings.reduced_motion:
		return
	# Cài đặt có thể che đảo khi cả đội còn chờ, đang bay hoặc đang cách lượt nhau.
	_waiting.clear()
	for actor: DragonModel in _flying.keys():
		_flying[actor].tween.kill()
		_finish(actor)


func _finish(actor: DragonModel) -> void:
	var view := _flying[actor].landing
	_flying.erase(actor)
	actor.hide()
	actor.queue_free()
	if is_instance_valid(view) and not view.is_queued_for_deletion():
		view.show()
		if not Settings.reduced_motion:
			view.cheer()


## Mã rồng vừa đi hoặc vừa về giữa hai bản đảo; true là đi.
static func moves(before: IslandState, after: IslandState) -> Dictionary[String, bool]:
	var out: Dictionary[String, bool] = {}
	for dragon: DragonState in after.dragons:
		var old: DragonState = before.dragon(dragon.id)
		if old != null and ExpeditionRules.is_away(old) != ExpeditionRules.is_away(dragon):
			out[dragon.id] = ExpeditionRules.is_away(dragon)
	return out


## Gọi trước khi đàn rồng dựng lại, lúc con sắp đi còn đứng trên đảo.
func note(before: IslandState, after: IslandState) -> void:
	if Settings.reduced_motion:
		return
	var found: Dictionary[String, bool] = moves(before, after)
	for id: String in found:
		# Đi rồi về trong lúc màn khác còn che thì chỉ diễn lượt cuối.
		_waiting = _waiting.filter(func(trip: Trip) -> bool: return trip.dragon.id != id)
		var trip: Trip = Trip.new()
		trip.dragon = after.dragon(id)
		trip.leaving = found[id]
		if trip.leaving:
			# Rồng đang ẩn thì không có gì để tiễn.
			if not _dragons.has(id):
				continue
			trip.at = _dragons[id].position
		_waiting.append(trip)


func play() -> void:
	if Settings.reduced_motion or not is_inside_tree() or Router.depth() > 0 or _waiting.is_empty():
		return
	var trips: Array[Trip] = _waiting
	_waiting = []
	var turn: int = 0
	for trip: Trip in trips:
		if Time.get_ticks_msec() - trip.since > FRESH or not trip.leaving and not _dragons.has(trip.dragon.id):
			continue
		_fly(trip, turn * GAP)
		turn += 1


func _fly(trip: Trip, delay: float) -> void:
	var view: DragonView = null if trip.leaving else _dragons[trip.dragon.id]
	var spot: Vector3 = trip.at if trip.leaving else view.position
	var actor: DragonModel = DragonModel.new(trip.dragon.species_id, trip.dragon.age, trip.dragon.form, trip.dragon.known_genes, DragonView.SIZE)
	RarityGlow.dress(actor, trip.dragon)
	actor.lift_off()
	add_child(actor)
	# Bay ra xa máy quay, về phía chân trời.
	var roomy: float = -1.0 if get_viewport().get_camera_3d().unproject_position(spot).x < get_viewport().get_visible_rect().size.x * 0.5 else 1.0
	var out: Vector3 = Vector3.FORWARD.rotated(Vector3.UP, deg_to_rad(IslandCamera.YAW + SLANT * roomy))
	actor.rotation.y = atan2(out.x, out.z) if trip.leaving else atan2(-out.x, -out.z)
	var tilt := -0.4 if trip.leaving else 0.25
	var move: Callable = func(t: float) -> void:
		# Rời đất chậm rồi nhanh dần; về thì đi ngược lại.
		actor.position = spot + out * FAR * t * t + Vector3.UP * HIGH * sin(t * PI * 0.5) * t
		actor.rotation.x = tilt * minf(1.0, t * 3.0)
	move.call(0.0 if trip.leaving else 1.0)
	if view != null:
		view.hide()
	var tween: Tween = actor.create_tween()
	trip.landing = view
	trip.tween = tween
	_flying[actor] = trip
	tween.tween_interval(maxf(delay, 0.01))
	tween.tween_callback(actor.play.bind(&"happy", 1.2))
	if trip.leaving:
		tween.tween_method(move, 0.0, 1.0, FLIGHT)
	else:
		tween.tween_method(move, 1.0, 0.0, FLIGHT)
	tween.tween_callback(_finish.bind(actor))

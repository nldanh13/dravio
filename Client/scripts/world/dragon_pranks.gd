class_name DragonPranks
extends Node3D
## Rồng rảnh rỗi chọc phá nhau, mỗi hệ một kiểu: lửa đốt mông, nước phun ướt, băng đóng cục, sét giật, gió thổi…
## Con bị cháy chạy đi tìm rồng nước gần đó, không có thì chạy ra biển nhảy xuống. Chỉ để vui, máy chủ không biết.
## Người chơi thả một con xuống cạnh con khác cũng làm nó bày trò ngay.

## Nghỉ giữa hai trò, giây.
const REST: Vector2 = Vector2(22.0, 45.0)
## Không tìm được cặp nào thì thử lại sớm.
const RETRY: float = 6.0
const FROM: float = 9.0
const PROVOKED_FROM: float = 3.6
## Đứng cách mũi con kia chừng này để phun.
const GAP: float = 1.1
const LINGER: float = 7.0
## Rồng nước ở trong tầm này thì chạy tới nhờ, xa hơn thì ra biển.
const HELP_FROM: float = 9.0
const PANIC: PackedFloat32Array = [2.4, 2.9, 3.3]
## Đòn phun chạm con kia lúc này của clip breathe.
const CONTACT: float = 0.5
## Lúc trổ tài thì quay lệch khỏi hướng nhìn người chơi chừng này độ.
const ASIDE: float = 75.0
## Ném xa chừng này, gần dần khi vướng nhà cửa.
const THROWS: PackedFloat32Array = [5.0, 3.8, 2.8]
## Lúc đầu rồng chạm đất trong clip eat.
const BITE: float = 0.38
const POUR: float = 0.55
const FROZEN: float = 2.2

const STREAMS: Dictionary[String, PrankFx.Kind] = {
	"fire": PrankFx.Kind.FIRE, "water": PrankFx.Kind.WATER, "ice": PrankFx.Kind.ICE, "lightning": PrankFx.Kind.SPARK, "wind": PrankFx.Kind.WIND,
	"earth": PrankFx.Kind.DUST, "wood": PrankFx.Kind.LEAF, "light": PrankFx.Kind.GLOW, "dark": PrankFx.Kind.SHADE,
}

var _camera: IslandCamera
var _terrain: IslandTerrain
var _paths: IslandPaths
var _herd: Dictionary[String, DragonView]
var _edge: LandEdge
var _sounds: NearSounds
var _clock: Timer = Timer.new()
var _random: RandomNumberGenerator = RandomNumberGenerator.new()
## Trò đang diễn; mỗi lúc chỉ một trò.
var _play: Prank


## Một trò giữa hai con. Bị nhấc lên, rời đảo hay lớn lên giữa chừng thì thôi.
class Prank extends Node:
	var joker: DragonView
	var victim: DragonView
	var helper: DragonView
	var ice: IceBlock
	var ball: PlayBall
	var steps: Tween
	var on_break: Callable

	## Có con nào bị người chơi nhấc đi, biến mất hoặc được gọi về tổ thì ngừng trò.
	func is_broken() -> bool:
		for view: Variant in [joker, victim, helper]:
			# Vai để trống là NIL. Rồng đã rời đảo vẫn là OBJECT, dù so với null thì ra bằng.
			if typeof(view) != TYPE_OBJECT:
				continue
			if not is_instance_valid(view) or not DragonPranks.is_ours(view as DragonView) or (view as DragonView).is_awaited():
				return true
		return false

	func _process(_delta: float) -> void:
		if is_broken():
			on_break.call()


func _init(camera: IslandCamera, terrain: IslandTerrain, paths: IslandPaths, herd: Dictionary[String, DragonView], edge: LandEdge, sounds: NearSounds) -> void:
	_camera = camera
	_terrain = terrain
	_paths = paths
	_herd = herd
	_edge = edge
	_sounds = sounds


func _ready() -> void:
	_clock.one_shot = true
	_clock.timeout.connect(_think)
	add_child(_clock)
	_rest()
	Settings.reduced_motion_changed.connect(_on_motion_changed)


func _on_motion_changed() -> void:
	if Settings.reduced_motion and _play != null:
		_stop()


func is_busy() -> bool:
	return _play != null


## Con đang bị giữ để diễn, chưa bị người chơi nhấc đi.
static func is_ours(view: DragonView) -> bool:
	if not view.held or view.is_queued_for_deletion():
		return false
	var dip: DragonDip = DragonDip.of(view)
	return dip == null or dip.phase == DragonDip.Phase.WAIT


func _rest() -> void:
	_clock.start(_random.randf_range(REST.x, REST.y))


func _think() -> void:
	if _play != null:
		return
	if Settings.reduced_motion or Router.depth() > 0 or _camera.is_overview():
		_clock.start(RETRY)
		return
	var jokers: Array[DragonView] = []
	for view: DragonView in _herd.values() as Array[DragonView]:
		if view.can_be_petted() and view.is_naughty() and _camera.is_position_in_frustum(view.global_position):
			jokers.append(view)
	while not jokers.is_empty():
		var joker: DragonView = jokers.pop_at(_random.randi() % jokers.size())
		var victim: DragonView = _pick_victim(joker, FROM)
		if victim != null and _sneak(joker, victim):
			_rest()
			return
	_clock.start(RETRY)


## Vừa được thả xuống đất. Còn cháy thì chạy tìm nước tiếp, không thì chọc ngay con đứng gần nhất.
func provoke(joker: DragonView) -> void:
	if _play != null or Settings.reduced_motion:
		return
	if Burning.of(joker) != null:
		joker.take()
		_begin(null, joker)
		_seek_water()
		return
	var victim: DragonView = _pick_victim(joker, PROVOKED_FROM)
	if victim != null:
		start(joker, victim)


# ── Người chơi bảo chơi ─────────────────────────────────────────────────────

## Các trò con rồng này nhận lời ngay lúc này. Ngủ hay làm việc thì vẫn vuốt ve được.
func offers(view: DragonView) -> PackedStringArray:
	var out: PackedStringArray = []
	if view.held:
		return out
	out.append("stroke")
	if Settings.reduced_motion or not view.is_playful():
		return out
	out.append("show_off")
	if _play == null:
		if _pick_victim(view, FROM) != null:
			out.append("tease")
		if _far_spot(view) != Vector3.INF:
			out.append("fetch")
		out.append("bathe")
	return out


func ask(view: DragonView, trick: String) -> void:
	if not offers(view).has(trick):
		return
	match trick:
		"stroke":
			_stroke(view)
		"show_off":
			_show_off(view)
		"tease":
			var victim: DragonView = _pick_victim(view, FROM)
			view.attend(DragonView.TURN_TIME)
			# Không có lối tới gần bạn thì trổ tài tại chỗ.
			if not _sneak(view, victim):
				_show_off(view)
		"fetch":
			_fetch(view)
		"bathe":
			view.take()
			_begin(null, view)
			if not _run_to_sea(view, PANIC[view.age()] * 0.8, func() -> void: pass):
				_stop()
				_show_off(view)


## Chỗ trống đi tới được để ném bóng ra, ưu tiên ngang màn hình cho dễ nhìn. Vector3.INF nếu bị quây kín.
func _far_spot(view: DragonView) -> Vector3:
	for far: float in THROWS:
		for turn: float in [75.0, -75.0, 110.0, -110.0, 20.0, -20.0, 180.0]:
			var spot: Vector3 = view.position + Vector3.BACK.rotated(Vector3.UP, deg_to_rad(DragonView.REST_YAW + turn)) * far
			if _paths.clear_segment(view.position, spot):
				return spot
	return Vector3.INF


## Người chơi ném bóng: rồng dõi theo, chạy đi cúi ngậm, mang về chỗ cũ rồi nhả ra khoe.
func _fetch(view: DragonView) -> void:
	var home: Vector3 = view.position
	var spot: Vector3 = _far_spot(view)
	view.take()
	_begin(null, view)
	var ball: PlayBall = PlayBall.new(view.age())
	_play.ball = ball
	add_child(ball)
	ball.throw(home + Vector3.BACK.rotated(Vector3.UP, deg_to_rad(DragonView.REST_YAW)) * 2.6 + Vector3.UP * 1.6, spot)
	view.watch(ball, 0.0, 6.0)
	view.look_towards(spot)
	view.model().play(&"alert")
	# Đứng lại trước bóng một mũi rồng để cúi là vừa tới.
	var stop: Vector3 = spot - (spot - home).normalized() * view.model().reach * 0.9
	_then(PlayBall.FLIGHT * 0.8, func() -> void:
		view.dash(PackedVector3Array([stop]), PANIC[view.age()], _pick_up.bind(home)))


func _pick_up(home: Vector3) -> void:
	var view: DragonView = _play.victim
	view.model().play(&"eat")
	_then(BITE, func() -> void:
		_play.ball.carry(view)
		_sounds.play_prank("paw", view)
		_then(0.25, func() -> void:
			view.dash(PackedVector3Array([home]), PANIC[view.age()] * 0.75, _bring_back)))


func _bring_back() -> void:
	var view: DragonView = _play.victim
	view.look_towards(view.position + Vector3.BACK.rotated(Vector3.UP, deg_to_rad(DragonView.REST_YAW)))
	_then(DragonView.TURN_TIME, func() -> void:
		_play.ball.drop(view.basis.z)
		view.model().play(&"happy")
		PrankFx.burst(self, PrankFx.Kind.HEART, view.position + Vector3.UP * view.model().height * 0.7, 1.0, 7, 0.7)
		_then(view.model().duration(&"happy"), _stop))


func _stroke(view: DragonView) -> void:
	_sounds.play_prank("stroke", view)
	if Settings.reduced_motion:
		return
	PrankFx.burst(self, PrankFx.Kind.HEART, view.position + Vector3.UP * view.model().height * 0.7, 1.0, 9, 0.7)
	if view.is_playful():
		view.gesture_at(deg_to_rad(DragonView.REST_YAW), &"happy" if _random.randf() < 0.6 else &"stretch")


## Quay ngang màn hình, để thẻ nhanh không che, rồi phà một hơi theo hệ của mình.
func _show_off(view: DragonView) -> void:
	view.gesture_at(deg_to_rad(DragonView.REST_YAW + ASIDE), &"breathe")
	var wait: Tween = view.create_tween()
	wait.tween_interval(CONTACT)
	wait.tween_callback(func() -> void:
		if view.held or view.clips().current_animation != "breathe":
			return
		var from: Vector3 = mouth(view)
		var kind: PrankFx.Kind = STREAMS.get(view.model().element(), PrankFx.Kind.WIND)
		_sounds.play_prank("puff", view)
		PrankFx.stream(self, kind, from, from + view.basis.z * 1.8 + Vector3.UP * 0.35, POUR))


## Lửa thích đốt rồng mộc; các hệ khác chọn con gần nhất khác hệ mình.
func _pick_victim(joker: DragonView, reach: float) -> DragonView:
	var best: DragonView = null
	var least: float = INF
	var mine: String = joker.model().element()
	for view: DragonView in _herd.values() as Array[DragonView]:
		var far: float = joker.position.distance_to(view.position)
		if view == joker or not view.can_be_petted() or far > reach or view.model().element() == mine:
			continue
		if mine == "fire" and view.model().element() == "wood":
			far *= 0.3
		if far < least:
			least = far
			best = view
	return best


## Lén tới gần rồi mới ra tay.
func _sneak(joker: DragonView, victim: DragonView) -> bool:
	var away: Vector3 = joker.position - victim.position
	away = away.normalized() if away.length() > 0.1 else Vector3.RIGHT
	var gap: float = joker.closeness(victim) + GAP
	if joker.position.distance_to(victim.position) < gap * 1.3 and _paths.clear_segment(joker.position, victim.position):
		start(joker, victim)
		return true
	for turn: float in [0.0, 0.7, -0.7, 1.4, -1.4]:
		var spot: Vector3 = victim.position + away.rotated(Vector3.UP, turn) * gap
		if _paths.clear_segment(spot, victim.position) and not _paths.route(joker.position, spot).is_empty():
			joker.come_to(spot, _on_near.bind(joker, victim))
			return true
	return false


func _on_near(joker: DragonView, victim: DragonView) -> void:
	# Con kia có thể đã đi mất trong lúc lén tới.
	if _play != null or not joker.is_idle() or not victim.can_be_petted() or Settings.reduced_motion \
			or joker.position.distance_to(victim.position) > (joker.closeness(victim) + GAP) * 1.8 or not _paths.clear_segment(joker.position, victim.position):
		return
	start(joker, victim)


func start(joker: DragonView, victim: DragonView) -> void:
	joker.take()
	victim.take()
	_begin(joker, victim)
	joker.look_towards(victim.position)
	var kind: String = joker.model().element()
	var steps: Tween = _play.create_tween()
	_play.steps = steps
	steps.tween_interval(DragonView.TURN_TIME)
	steps.tween_callback(_step.bind(joker.model().play.bind(&"breathe")))
	steps.tween_interval(CONTACT - 0.1)
	steps.tween_callback(_step.bind(_pour.bind(joker, victim)))
	steps.tween_interval(0.25)
	steps.tween_callback(_step.bind(_react.bind(kind)))


func _begin(joker: DragonView, victim: DragonView) -> void:
	_play = Prank.new()
	_play.joker = joker
	_play.victim = victim
	_play.on_break = _stop
	add_child(_play)


func _pour(from: DragonView, to: DragonView) -> void:
	_sounds.play_prank("puff", from)
	PrankFx.stream(self, STREAMS.get(from.model().element(), PrankFx.Kind.WIND), mouth(from), _middle(to), POUR)
	if from.model().element() == "lightning":
		PrankBolt.strike(self, mouth(from), _middle(to))


## Mũi rồng theo dáng đang diễn.
static func mouth(view: DragonView) -> Vector3:
	return view.transform * view.model().muzzle()


static func _middle(view: DragonView) -> Vector3:
	return view.position + Vector3.UP * view.model().height * 0.45


func _then(seconds: float, step: Callable) -> void:
	if _play.steps != null:
		_play.steps.kill()
	_play.steps = _play.create_tween()
	_play.steps.tween_interval(seconds)
	_play.steps.tween_callback(_step.bind(step))


## Rồng có thể vừa rời đảo ngay trong khung hình này, nên xem lại trước mỗi bước.
func _step(step: Callable) -> void:
	if _play.is_broken():
		_stop()
	else:
		step.call()


# ── Mỗi hệ một kiểu ─────────────────────────────────────────────────────────

func _react(kind: String) -> void:
	var victim: DragonView = _play.victim
	var model: DragonModel = victim.model()
	var at: Vector3 = _middle(victim)
	var size: float = model.height * 0.3
	match kind:
		"fire":
			if model.element() == "water":
				# Rồng nước không bén lửa: phì hơi rồi phun trả.
				PrankFx.burst(self, PrankFx.Kind.STEAM, at, size)
				_then(0.5, _spit_back)
				return
			victim.add_child(Burning.new(victim))
			model.play(&"play_dodge")
			_play.joker.model().play(&"happy")
			_then(model.duration(&"play_dodge") * 0.8, _seek_water)
			return
		"water":
			PrankFx.burst(self, PrankFx.Kind.WATER, at, size, 22, 2.4)
			if model.element() == "fire":
				PrankFx.burst(self, PrankFx.Kind.STEAM, at, size)
			model.play(&"hit")
			_then(0.5, _shake_off.bind(PrankFx.Kind.WATER))
		"ice":
			_freeze()
			_then(FROZEN, _thaw)
		"lightning":
			model.play(&"play_dodge")
			PrankFx.burst(self, PrankFx.Kind.SPARK, at, size, 18, 2.6)
			_tremble(1.0)
			_then(1.1, _shake_off.bind(PrankFx.Kind.SPARK))
		"wind":
			_blow_away()
			_then(1.0, _shake_off.bind(PrankFx.Kind.WIND))
		"earth":
			PrankFx.burst(self, PrankFx.Kind.DUST, victim.position + Vector3.UP * 0.15, size * 1.6, 18, 1.4)
			_bounce()
			_then(1.0, _shake_off.bind(PrankFx.Kind.DUST))
		"dark":
			PrankFx.burst(self, PrankFx.Kind.SHADE, at, size, 18, 1.0)
			model.play(&"play_dodge")
			_then(model.duration(&"play_dodge") * 0.8, _run_off)
		"light":
			PrankFx.burst(self, PrankFx.Kind.GLOW, at + Vector3.UP * size, size, 14, 0.8)
			model.play(&"shy_turn")
			_then(model.duration(&"shy_turn"), _shake_off.bind(PrankFx.Kind.GLOW))
		_:
			PrankFx.burst(self, PrankFx.Kind.LEAF, at + Vector3.UP * size, size, 18, 1.4)
			_then(0.6, _shake_off.bind(PrankFx.Kind.LEAF))
	_play.joker.model().play(&"happy")


## Con bị chọc rũ mình, thứ vừa dính lên người văng ra, rồi vồ trả con bày trò.
func _shake_off(kind: PrankFx.Kind) -> void:
	var model: DragonModel = _play.victim.model()
	model.play(&"shake_dry")
	if kind == PrankFx.Kind.WATER:
		_sounds.play_prank("shake", _play.victim)
	PrankFx.burst(self, kind, _middle(_play.victim), model.height * 0.3, 16, 2.2)
	_then(model.duration(&"shake_dry"), _settle_score)


func _settle_score() -> void:
	var joker: DragonView = _play.joker
	var victim: DragonView = _play.victim
	_stop()
	if is_instance_valid(joker) and is_instance_valid(victim):
		victim.pay_back(joker)


func _spit_back() -> void:
	var water: DragonView = _play.victim
	_play.victim = _play.joker
	_play.joker = water
	water.look_towards(_play.victim.position)
	water.model().play(&"breathe")
	_then(CONTACT - 0.1, func() -> void:
		_pour(water, _play.victim)
		_then(0.25, _react.bind("water")))


func _freeze() -> void:
	var victim: DragonView = _play.victim
	victim.clips().pause()
	victim.model().spirit().set_alive(false)
	var tall: float = victim.model().height
	_play.ice = IceBlock.new(Vector2(tall * 0.52, maxf(victim.model().reach * 1.05, tall * 0.6)), tall * 1.12)
	victim.add_child(_play.ice)
	_play.ice.scale = Vector3(1, 0.05, 1)
	_play.ice.create_tween().tween_property(_play.ice, "scale", Vector3.ONE, 0.25).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	# Sắp vỡ thì khối băng rung lên.
	var shiver: Tween = _play.ice.create_tween()
	shiver.tween_interval(FROZEN - 0.6)
	for i: int in 8:
		shiver.tween_property(victim.model(), "position:x", 0.04 if i % 2 == 0 else -0.04, 0.07)
	shiver.tween_property(victim.model(), "position:x", 0.0, 0.04)


func _thaw() -> void:
	_drop_ice()
	PrankFx.burst(self, PrankFx.Kind.ICE, _middle(_play.victim), _play.victim.model().height * 0.4, 24, 3.0)
	_shake_off(PrankFx.Kind.ICE)


func _drop_ice() -> void:
	if is_instance_valid(_play.ice):
		_play.ice.queue_free()
	_play.ice = null
	if is_instance_valid(_play.victim):
		_play.victim.model().position = Vector3.ZERO
		_play.victim.model().spirit().set_alive(true)


func _tremble(seconds: float) -> void:
	var model: DragonModel = _play.victim.model()
	var shake: Tween = model.create_tween()
	for i: int in int(seconds / 0.05):
		shake.tween_property(model, "position:x", 0.05 if i % 2 == 0 else -0.05, 0.05)
	shake.tween_property(model, "position:x", 0.0, 0.05)


## Gió thổi lùi ra sau, vừa lùi vừa xoay một vòng.
func _blow_away() -> void:
	var victim: DragonView = _play.victim
	var out: Vector3 = (victim.position - _play.joker.position).normalized()
	var spot: Vector3 = victim.position
	for far: float in [1.8, 1.2, 0.6]:
		if _paths.clear_segment(victim.position, victim.position + out * far):
			spot = victim.position + out * far
			break
	victim.model().play(&"dangle", 1.5)
	var slide: Tween = _play.create_tween().set_parallel()
	slide.tween_property(victim, "position", spot, 0.9).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	slide.tween_property(victim, "rotation:y", victim.rotation.y + TAU, 0.9).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	slide.tween_property(victim.model(), "position:y", 0.35, 0.3).set_ease(Tween.EASE_OUT)
	slide.tween_property(victim.model(), "position:y", 0.0, 0.4).set_delay(0.45).set_ease(Tween.EASE_IN)


## Đất rung hất tung lên hai nhịp.
func _bounce() -> void:
	var model: DragonModel = _play.victim.model()
	model.play(&"dangle", 1.5)
	var hop: Tween = model.create_tween()
	for high: float in [0.8, 0.3]:
		hop.tween_property(model, "position:y", high, 0.24).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
		hop.tween_property(model, "position:y", 0.0, 0.24).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)


## Bị hù thì chạy ra xa rồi mới hoàn hồn.
func _run_off() -> void:
	var victim: DragonView = _play.victim
	var out: Vector3 = (victim.position - _play.joker.position).normalized()
	for turn: float in [0.0, 0.8, -0.8, 1.6, -1.6]:
		var spot: Vector3 = victim.position + out.rotated(Vector3.UP, turn) * 4.0
		var way: PackedVector3Array = _paths.route(victim.position, spot)
		if not way.is_empty():
			victim.dash(way, PANIC[victim.age()], _shake_off.bind(PrankFx.Kind.SHADE))
			return
	_shake_off(PrankFx.Kind.SHADE)


# ── Đi kiếm nước ────────────────────────────────────────────────────────────

## Rồng nước rảnh ở gần thì chạy tới nhờ phun, không thì lao ra biển.
func _seek_water() -> void:
	var victim: DragonView = _play.victim
	# Con bày trò cười xong thì được thả ra, chỉ còn con cháy là phải lo.
	if _play.joker != null:
		var joker: DragonView = _play.joker
		_play.joker = null
		joker.free_again()
	var helper: DragonView = _find_helper(victim)
	if helper != null:
		var gap: float = victim.closeness(helper) + GAP * 0.6
		var spot: Vector3 = helper.position + (victim.position - helper.position).normalized() * gap
		var way: PackedVector3Array = _paths.route(victim.position, spot)
		if not way.is_empty() and _paths.clear_segment(spot, helper.position):
			helper.take()
			_play.helper = helper
			helper.look_towards(victim.position)
			victim.dash(way, PANIC[victim.age()], _ask_for_water)
			return
	if not _run_to_sea(victim, PANIC[victim.age()], provoke.bind(victim)):
		# Bị quây kín giữa nhà cửa: lăn lộn tại chỗ cho tắt.
		_put_out_here()


## Chạy ra biển nhảy xuống. Trả về false khi không có đường ra.
func _run_to_sea(view: DragonView, pace: float, landed: Callable) -> bool:
	var dip: DragonDip = DragonDip.new(view, _terrain, _paths, _edge)
	dip.sounded.connect(_sounds.play_prank.bind(view))
	dip.landed.connect(landed)
	view.add_child(dip)
	var road: PackedVector3Array = dip.way_to_sea()
	if road.is_empty():
		dip.name = "Unused"
		dip.queue_free()
		return false
	view.dash(road, pace, _jump_in.bind(dip))
	return true


func _find_helper(victim: DragonView) -> DragonView:
	var best: DragonView = null
	var least: float = HELP_FROM
	for view: DragonView in _herd.values() as Array[DragonView]:
		var far: float = view.position.distance_to(victim.position)
		if view != victim and view.can_be_petted() and view.model().element() == "water" and far < least:
			least = far
			best = view
	return best


func _ask_for_water() -> void:
	var victim: DragonView = _play.victim
	var helper: DragonView = _play.helper
	victim.look_towards(helper.position)
	helper.look_towards(victim.position)
	victim.model().play(&"beg_food")
	_then(0.7, func() -> void:
		helper.model().play(&"breathe")
		_then(CONTACT - 0.1, func() -> void:
			_pour(helper, victim)
			_then(0.3, _put_out_here)))


func _put_out_here() -> void:
	var victim: DragonView = _play.victim
	var fire: Burning = Burning.of(victim)
	if fire != null:
		fire.put_out()
	victim.model().play(&"shake_dry")
	_sounds.play_prank("shake", victim)
	PrankFx.burst(self, PrankFx.Kind.WATER, _middle(victim), victim.model().height * 0.3, 20, 2.2)
	_then(victim.model().duration(&"shake_dry"), _thank)


func _thank() -> void:
	var victim: DragonView = _play.victim
	var helper: DragonView = _play.helper
	_stop()
	if helper != null and is_instance_valid(helper) and helper.is_idle() and is_instance_valid(victim) and victim.is_idle():
		victim.bond(helper)


## Từ đây [DragonDip] lo hết: rơi, bơi vào, rũ nước rồi trả rồng về.
func _jump_in(dip: DragonDip) -> void:
	_play.victim = null
	_stop()
	dip.leap()


## Xong hoặc bị cắt ngang: ai còn trong trò thì trả về việc của nó.
func _stop() -> void:
	if _play == null:
		return
	var over: Prank = _play
	if over.ice != null:
		_drop_ice()
	if is_instance_valid(over.ball):
		over.ball.vanish()
	_play = null
	over.set_process(false)
	over.queue_free()
	if over.steps != null:
		over.steps.kill()
	for view: Variant in [over.joker, over.victim, over.helper]:
		if view == null or not is_instance_valid(view):
			continue
		var dragon: DragonView = view
		dragon.model().position = Vector3.ZERO
		if not is_ours(dragon):
			continue
		var dip: DragonDip = DragonDip.of(dragon)
		if dip != null:
			dip.name = "Unused"
			dip.queue_free()
		dragon.position.y = 0.0
		if not dragon.clips().is_playing():
			dragon.model().play(&"idle")
		dragon.free_again()

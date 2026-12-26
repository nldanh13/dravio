class_name FxDirector
extends RefCounted
## Dàn cảnh: lấy công thức của một lượt ra đòn, đặt từng lớp hình đúng chỗ và đúng nhịp. Không biết luật trận.

## Từ chừng này lượt cùng nhịp trở lên thì bỏ lớp phụ để còn đọc được trận.
const CROWD: int = 4
const SLOW_FPS: float = 30.0
## Trên tấm luồng phun, thân mục tiêu nằm ở phần này của bề ngang.
const JET_CONTACT: float = 0.72
const STREAMS: int = 4
## Vòng nén ở miệng co lại rồi bật ra trong chừng này giây.
const MUZZLE: float = 0.3
## Số nấc của một đợt chạy trên đất, từ chân người đánh tới từng mục tiêu.
const STEPS: int = 3

## Máy thử chụp ảnh chậm vẫn cần đủ lớp.
var always_full: bool = false
var _pool: FxPool
var _actors: Array[BattleActor]
## Đơn vị đang mang hình nguyên tố. Mỗi con chỉ mang một hình một lúc, để nhiều chiêu cùng nhịp không chồng kín người.
var _dressed: Dictionary[int, bool] = {}


func _init(pool: FxPool, actors: Array[BattleActor]) -> void:
	_pool = pool
	_actors = actors


## Lớp lấy đà, chạy trong [param seconds] giây ngay trước lúc trúng.
func charge(move: BattleReplay.Move, seconds: float, crowd: int) -> void:
	if PveCatalog.p1().skill(move.skill_id) != null:
		var kind: FxLibrary.Style = _style(move)
		_actors[move.actor].kindle(kind, seconds)
		_pool.dusk.fall(seconds * 0.7, seconds * 0.6 + 0.25)
		_pool.dusk.spill(_actors[move.actor].muzzle(), 2.6, kind.color, 0.55 + 0.4 * kind.heat, seconds * 1.6)
	_run(move, _recipe(move).charge, seconds, crowd)


## Lớp trúng đòn. [param beat] là độ dài một nhịp hiệu ứng.
func hit(move: BattleReplay.Move, beat: float, crowd: int) -> void:
	if PveCatalog.p1().skill(move.skill_id) != null:
		var kind: FxLibrary.Style = _style(move)
		var middle: Vector3 = Vector3.ZERO
		for target: int in move.targets:
			middle += _actors[target].position / move.targets.size()
		_pool.dusk.spill(middle, 3.2 + 0.5 * move.targets.size(), kind.color, 0.6 + 0.4 * kind.heat, maxf(0.5, beat * 2.0))
	_run(move, _recipe(move).hit, beat, crowd)


## Trúng thường: lóe sao và văng hạt, dùng cho mọi đòn mất máu.
## [param from] là chỗ người đánh, để hạt văng xuôi theo đòn.
## Kỹ năng đã có cú nổ hoặc luồng phun riêng nên [param plain] = false thì thôi lóe sao.
func impact(unit: BattleActor, element: String, strength: float, seconds: float, from: Vector3, plain: bool = true) -> void:
	var kind: FxLibrary.Style = FxLibrary.main().style(element)
	if plain:
		_pool.place("star", unit.ground(), unit.center(), strength, kind, maxf(0.16, seconds * 0.5))
	if kind.heat >= FxLibrary.HOT:
		_pool.sparks(unit.center(), (unit.position - from).normalized(), kind, minf(strength, 1.2), maxf(0.35, seconds * 1.3))
	_pool.splash(unit.center(), (unit.position - from).normalized(), kind, strength, maxf(0.28, seconds * 1.2))


func block(unit: BattleActor, seconds: float) -> void:
	_pool.place("shield", unit.ground(), unit.center(), unit.height * 0.55, FxLibrary.main().style("shield"), maxf(0.3, seconds))


## Vừa dính trạng thái hoặc phản ứng: một vòng màu nguyên tố dưới chân.
func mark(unit: BattleActor, element: String, seconds: float) -> void:
	_pool.place("ring", unit.ground(), unit.center(), 1.3, FxLibrary.main().style(element), maxf(0.3, seconds))


func warn(unit: BattleActor, seconds: float) -> void:
	_pool.place("warning", unit.position, unit.center(), unit.height * 0.95, FxLibrary.main().style("danger"), seconds)


func collapse(unit: BattleActor) -> void:
	_pool.dust(unit.position, 0.7, FxLibrary.main().style("earth"), 0.6)


func _recipe(move: BattleReplay.Move) -> FxLibrary.Recipe:
	return FxLibrary.main().recipe(move, _actors[move.actor].ranged)


func _style(move: BattleReplay.Move) -> FxLibrary.Style:
	return FxLibrary.main().style_for(move, _actors[move.actor].element)


func _run(move: BattleReplay.Move, layers: Array[FxLibrary.Layer], unit_seconds: float, crowd: int) -> void:
	var full: bool = always_full or (Settings.battle_speed < 4 and Engine.get_frames_per_second() >= SLOW_FPS)
	var kind: FxLibrary.Style = _style(move)
	for layer: FxLibrary.Layer in layers:
		if not layer.extra or (full and crowd < CROWD):
			_layer(move, layer, kind, unit_seconds)


func _layer(move: BattleReplay.Move, layer: FxLibrary.Layer, kind: FxLibrary.Style, unit_seconds: float) -> void:
	var from: BattleActor = _actors[move.actor]
	var seconds: float = maxf(0.12, layer.seconds * unit_seconds)
	var delay: float = layer.delay * unit_seconds
	var size: float = layer.size * kind.knobs["scale"]
	if layer.reach:
		size += from.position.distance_to(_furthest(move))
	match layer.draw:
		"bolt":
			var flight: float = unit_seconds * 0.6
			_pool.bolt(from.muzzle, _actors[move.targets[0]].center(), size, kind, unit_seconds - flight, flight)
			return
		"breath", "roar":
			_breathe(move, layer.draw, kind, seconds, delay)
			return
		"march", "roll":
			_march(move, layer, kind, seconds, unit_seconds)
			return
	if layer.at == "mouth" and layer.draw == "glow":
		_pool.kindle(from.muzzle, size, kind, seconds, delay)
		return
	if layer.at == "mouth":
		_after(delay, func() -> void: _draw(layer, kind, from.ground(), from.muzzle(), size, seconds, 0.0))
		return
	if layer.at == "middle":
		var middle: Vector3 = Vector3.ZERO
		for target: int in move.targets:
			middle += _actors[target].position / move.targets.size()
		_draw(layer, kind, middle, middle + Vector3(0, 1, 0), size, seconds, delay)
		return
	var units: PackedInt32Array = move.targets if layer.at == "each" else PackedInt32Array([move.targets[0] if layer.at == "target" else move.actor])
	for i: int in units.size():
		var unit: BattleActor = _actors[units[i]]
		var late: float = delay + layer.stagger * unit_seconds * i
		if layer.draw == "signature":
			# Lửa đã nổ hoặc đang trùm quanh người thì không nổ thêm lần nữa.
			if kind.signature == "blast" and (_recipe(move).has("blast") or _recipe(move).has("breath")):
				continue
			if _dressed.has(units[i]):
				continue
			_dressed[units[i]] = true
			_after(late + seconds * 0.7, func() -> void: _dressed.erase(units[i]))
		if layer.draw == "blast" or (layer.draw == "signature" and kind.signature == "blast"):
			var way: Vector3 = unit.position - from.position
			_pool.blast(unit.center(), way, size * clampf(unit.height / 1.6, 0.85, 1.4), kind, seconds, late)
		elif layer.draw == "beam":
			_pool.beam(from.center(), unit.center(), kind, seconds, late)
		else:
			# Hình trên người to theo đơn vị, trừ những vòng đã đo tới mục tiêu xa nhất.
			var fit: float = 1.0 if layer.reach else clampf(unit.height / 1.6, 0.85, 1.5)
			_draw(layer, kind, unit.ground(), unit.center(), size * fit, seconds, late)


## Đợt chạy trên đất: từng nấc nổi lên nối nhau từ chân người đánh tới sát mục tiêu, càng xa càng lớn.
## "march" là hình riêng của nguyên tố (đá trồi, băng mọc), "roll" là khối bụi khói cuộn.
func _march(move: BattleReplay.Move, layer: FxLibrary.Layer, kind: FxLibrary.Style, seconds: float, unit_seconds: float) -> void:
	var from: Vector3 = _actors[move.actor].ground()
	for target: int in move.targets.slice(0, STREAMS):
		var way: Vector3 = _actors[target].ground() - from
		for i: int in STEPS:
			var foot: Vector3 = from + way * (0.24 + 0.22 * i)
			var size: float = layer.size * kind.knobs["scale"] * (0.6 + 0.2 * i)
			var late: float = (layer.delay + layer.stagger * i) * unit_seconds
			if layer.draw == "roll" or kind.signature == "blast":
				_pool.blast(foot + Vector3(0, size * 0.3, 0), way, size * 1.5, kind, seconds, late)
			else:
				_pool.place(kind.signature, foot, foot + Vector3(0, 0.6, 0), size, kind, seconds, late)


## Hơi thở là một luồng riêng cho từng mục tiêu, cùng gốc ở miệng, nên luồng dừng đúng ô từng con.
## Tiếng gầm là một luồng rộng hướng vào giữa cả nhóm.
func _breathe(move: BattleReplay.Move, figure: String, kind: FxLibrary.Style, seconds: float, delay: float) -> void:
	var from: BattleActor = _actors[move.actor]
	if figure == "breath":
		var ahead: Callable = func() -> Vector3: return _actors[move.targets[0]].center().lerp(_actors[move.targets[-1]].center(), 0.5)
		_pool.muzzle(from.muzzle, ahead, 0.55, kind, MUZZLE, maxf(0.0, delay - MUZZLE * 0.4))
		for target: int in move.targets.slice(0, STREAMS):
			var unit: BattleActor = _actors[target]
			var end: Callable = func() -> Vector3: return from.muzzle().lerp(unit.center(), 1.0 / JET_CONTACT)
			var long: float = from.muzzle().distance_to(unit.center()) / JET_CONTACT
			_pool.breathe(figure, from.muzzle, end, clampf(long * 0.25, 1.0, 1.9) * kind.knobs["scale"], kind, seconds, delay)
			_after(delay + seconds * 0.12, func() -> void: _pool.ride(from.muzzle(), unit.center(), kind, seconds * 0.4))
		return
	var mouth: Vector3 = from.muzzle()
	var middle: Vector3 = Vector3.ZERO
	for target: int in move.targets:
		middle += _actors[target].center() / move.targets.size()
	var way: Vector3 = (middle - mouth).normalized()
	var half: float = 0.0
	for target: int in move.targets:
		var aside: Vector3 = _actors[target].center() - mouth
		half = maxf(half, (aside - way * aside.dot(way)).length())
	_pool.breathe(figure, from.muzzle, func() -> Vector3: return middle + way * 1.3, clampf(half * 0.8 + 1.0, 1.0, 2.4), kind, seconds, delay)


func _draw(layer: FxLibrary.Layer, kind: FxLibrary.Style, foot: Vector3, middle: Vector3, size: float, seconds: float, delay: float) -> void:
	match layer.draw:
		"gather":
			_after(delay, func() -> void: _pool.gather(middle, size, kind, seconds))
		"dust":
			_after(delay, func() -> void: _pool.dust(foot, size, kind, seconds))
		"rise":
			_after(delay, func() -> void: _pool.rise(foot.lerp(middle, 0.7), kind, seconds))
		"signature" when kind.signature != "blast":
			_pool.place(kind.signature, foot, middle, size, kind, seconds, delay)
		"blast", "signature":
			_pool.blast(middle, Vector3.RIGHT, size, kind, seconds, delay)
		"mark":
			_pool.place(kind.mark, foot, middle, size, kind, seconds, delay)
		_:
			_pool.place(layer.draw, foot, middle, size, kind, seconds, delay)


func _after(delay: float, action: Callable) -> void:
	if delay <= 0.0:
		action.call()
	else:
		_pool.create_tween().tween_callback(action).set_delay(delay)


## Chỗ của mục tiêu xa nhất, để vòng lan và luồng phun phủ hết những con thật sự trúng.
func _furthest(move: BattleReplay.Move) -> Vector3:
	var from: Vector3 = _actors[move.actor].position
	var best: Vector3 = _actors[move.targets[0]].position
	for target: int in move.targets:
		if from.distance_to(_actors[target].position) > from.distance_to(best):
			best = _actors[target].position
	return best

class_name HerdShow
extends RefCounted
## Con nào hiện trên đảo: mỗi cá thể một con, người chơi tự chọn, số con cùng lúc có trần theo sức máy.
## Chỉ là chuyện nhìn: rồng bị ẩn vẫn lớn, vẫn đói và vẫn làm việc. Lựa chọn ghi trên máy này theo từng tài khoản.

const PATH: String = "user://herd_show.cfg"
## Trần theo mức chất lượng, dựa trên phép đo bằng cảnh scene_cost ngày 25/12/2026: ở mức thấp mười con thêm khoảng
## 40.000 tam giác vào đảo 66.000; ở mức trung hai mươi con làm số tam giác tăng gần gấp đôi. Mức cao hiện cả đàn.
const MOST: Dictionary[String, int] = {PaceKeeper.LOW: 10, PaceKeeper.MEDIUM: 20, PaceKeeper.HIGH: 40}

class Choice extends RefCounted:
	## Theo thứ tự được chọn.
	var out: PackedStringArray = []
	var hidden: PackedStringArray = []

	func is_empty() -> bool:
		return out.is_empty() and hidden.is_empty()

static var _path: String = PATH
static var _uid: String = ""
static var _choice: Choice
## Tăng mỗi lần đổi lựa chọn để đảo biết mà dựng lại đàn.
static var _version: int = 0


static func most() -> int:
	return MOST[PaceKeeper.level(Settings.quality, PaceKeeper.memory())]


## Đổi khi lựa chọn hoặc trần đổi.
static func stamp() -> String:
	return "%d|%d" % [_version, most()]


## Mã những con được hiện, kể cả con đang đi xa vì chỗ của nó vẫn giữ. Chưa chọn thì rồng đại diện, rồng yêu thích
## và rồng con đi trước. Rồng mới có sau lần chọn thì tự ra đảo nếu còn chỗ.
static func picked(state: IslandState, choice: Choice, limit: int) -> PackedStringArray:
	var ids: PackedStringArray = []
	for id: String in choice.out:
		if state.dragon(id) != null and ids.size() < limit:
			ids.append(id)
	var rest: Array[DragonState] = state.dragons.filter(func(dragon: DragonState) -> bool: return not choice.out.has(dragon.id) and not choice.hidden.has(dragon.id))
	var first: String = RosterRules.representative(state)
	for rank: int in 4:
		for dragon: DragonState in rest:
			var own: int = 0 if dragon.id == first else 1 if state.favorites.has(dragon.id) else 2 if dragon.age == DragonState.Age.BABY else 3
			if own == rank and ids.size() < limit:
				ids.append(dragon.id)
	return ids


static func shown(state: IslandState) -> PackedStringArray:
	return picked(state, choice_of(state), most())


## Lựa chọn sau khi hiện hoặc ẩn một con. Những con còn lại giữ nguyên như đang thấy, để ẩn một con thì không có con khác nhảy vào.
static func changed(state: IslandState, choice: Choice, limit: int, id: String, on: bool) -> Choice:
	var next: Choice = Choice.new()
	next.out = picked(state, choice, limit)
	if on and not next.out.has(id) and next.out.size() < limit:
		next.out.append(id)
	elif not on and next.out.has(id):
		next.out.remove_at(next.out.find(id))
	for dragon: DragonState in state.dragons:
		if not next.out.has(dragon.id):
			next.hidden.append(dragon.id)
	return next


## Khi những con khác đã rời đảo, vẫn cần đường hiện lại con cuối bị ẩn.
static func can_choose(state: IslandState) -> bool:
	return state.dragons.size() > 1 or (state.dragons.size() == 1 and shown(state).is_empty())


static func is_full(state: IslandState) -> bool:
	return shown(state).size() >= most()


static func toggle(state: IslandState, id: String) -> void:
	_save(state, changed(state, choice_of(state), most(), id, not shown(state).has(id)))


## Bỏ lựa chọn, để game tự xếp.
static func reset(state: IslandState) -> void:
	_save(state, Choice.new())


static func choice_of(state: IslandState) -> Choice:
	if _choice == null or _uid != state.account.uid:
		_uid = state.account.uid
		_choice = Choice.new()
		var file: ConfigFile = ConfigFile.new()
		if file.load(_path) == OK:
			_choice.out = str(file.get_value("out", _uid, "")).split(",", false)
			_choice.hidden = str(file.get_value("hidden", _uid, "")).split(",", false)
	return _choice


static func _save(state: IslandState, choice: Choice) -> void:
	_uid = state.account.uid
	_choice = choice
	_version += 1
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	file.set_value("out", _uid, ",".join(choice.out))
	file.set_value("hidden", _uid, ",".join(choice.hidden))
	file.save(_path)

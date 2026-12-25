class_name SeenItems
extends RefCounted
## Những thứ người chơi đã xem trong túi và cửa hàng (S50, `L:seen_items`), ghi trên máy này theo từng tài khoản.
## Lần đầu trên một máy thì coi như đã xem hết, để túi cũ không sáng đầy chấm.

const PATH: String = "user://seen_items.cfg"
const SECTION: String = "seen"
const BAG: String = "bag"

static var _path: String = PATH


static func fresh(state: IslandState) -> Dictionary[String, bool]:
	var seen: PackedStringArray = _load(state)
	var out: Dictionary[String, bool] = {}
	for id: String in _held(state):
		if not seen.has(id):
			out[id] = true
	return out


## Có món mới từ lần mở túi trước. Chỉ mở túi là đủ, không bắt chạm từng món.
static func has_new_items(state: IslandState) -> bool:
	return not unseen(BAG, state, _held(state)).is_empty()


static func open_bag(state: IslandState) -> void:
	first_look(BAG, state, _held(state))


## Những mã trong [param ids] mới thấy lần đầu, và coi như đã xem ngay sau đó. [param topic] tách từng danh sách, ví dụ cửa hàng công trình.
static func first_look(topic: String, state: IslandState, ids: PackedStringArray) -> Dictionary[String, bool]:
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	var out: Dictionary[String, bool] = {}
	var seen: PackedStringArray = str(file.get_value(topic, state.account.uid, "")).split(",", false)
	if file.has_section_key(topic, state.account.uid):
		for id: String in ids:
			if not seen.has(id):
				out[id] = true
	# Chỉ nhớ những gì còn trong danh sách, để thư đã xóa không nằm lại mãi.
	file.set_value(topic, state.account.uid, ",".join(ids))
	file.save(_path)
	return out


## Những mã trong [param ids] chưa xem, mà chưa coi là đã xem. Lần đầu trên một máy thì ghi hết là đã xem.
static func unseen(topic: String, state: IslandState, ids: PackedStringArray) -> PackedStringArray:
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	var out: PackedStringArray = []
	if not file.has_section_key(topic, state.account.uid):
		file.set_value(topic, state.account.uid, ",".join(ids))
		file.save(_path)
		return out
	var seen: PackedStringArray = str(file.get_value(topic, state.account.uid)).split(",", false)
	for id: String in ids:
		if not seen.has(id):
			out.append(id)
	return out


## Những điều đã ghi trong danh sách [param topic].
static func noted(topic: String, state: IslandState) -> PackedStringArray:
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	return str(file.get_value(topic, state.account.uid, "")).split(",", false)


static func note(topic: String, state: IslandState, id: String) -> void:
	var ids: PackedStringArray = noted(topic, state)
	if ids.has(id):
		return
	ids.append(id)
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	file.set_value(topic, state.account.uid, ",".join(ids))
	file.save(_path)


static func mark(state: IslandState, id: String) -> void:
	var seen: PackedStringArray = _load(state)
	if not seen.has(id):
		seen.append(id)
		_save(state, seen)


static func _load(state: IslandState) -> PackedStringArray:
	var file: ConfigFile = ConfigFile.new()
	if file.load(_path) == OK and file.has_section_key(SECTION, state.account.uid):
		return PackedStringArray(str(file.get_value(SECTION, state.account.uid)).split(",", false))
	var all: PackedStringArray = _held(state)
	_save(state, all)
	return all


static func _save(state: IslandState, seen: PackedStringArray) -> void:
	var file: ConfigFile = ConfigFile.new()
	file.load(_path)
	file.set_value(SECTION, state.account.uid, ",".join(seen))
	file.save(_path)


static func _held(state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for item: Catalog.Item in BagRules.owned("all", state):
		out.append(item.id)
	return out

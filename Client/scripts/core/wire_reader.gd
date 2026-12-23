class_name WireReader
extends RefCounted
## Đọc nhị phân little-endian có chặn biên. Sai một lần thì [member failed] giữ nguyên và mọi lượt đọc sau trả 0.

const MAX_STRING: int = 65536

var failed: bool = false
var _data: PackedByteArray
var _pos: int = 0
var _end: int = 0
## Tổng số phần tử còn được đọc, kể cả danh sách lồng nhau, để gói hỏng không làm treo máy.
var _entries_left: int = 1000000


func _init(data: PackedByteArray, start: int = 0, end: int = -1) -> void:
	_data = data
	_pos = start
	_end = data.size() if end < 0 else end


func finished() -> bool:
	return not failed and _pos == _end


func fail() -> void:
	failed = true


func check(valid: bool) -> void:
	if not valid:
		failed = true


func u8() -> int:
	return _data.decode_u8(_pos - 1) if _advance(1) else 0


func i32() -> int:
	return _data.decode_s32(_pos - 4) if _advance(4) else 0


func i64() -> int:
	return _data.decode_s64(_pos - 8) if _advance(8) else 0


func f64() -> float:
	var value: float = _data.decode_double(_pos - 8) if _advance(8) else 0.0
	check(is_finite(value))
	return value


func flag() -> bool:
	var value: int = u8()
	check(value <= 1)
	return value == 1


## Chuỗi có tiền tố độ dài. null phía C# (độ dài -1) thành chuỗi rỗng.
func text(limit: int = MAX_STRING) -> String:
	var size: int = i32()
	if size == -1 or failed:
		return ""
	if size < 0 or size > limit or not _advance(size):
		failed = true
		return ""
	return _data.slice(_pos - size, _pos).get_string_from_utf8()


func text2() -> Text2:
	var vi: String = text()
	return Text2.new(vi, text())


func optional_i64() -> int:
	return i64() if flag() else -1


func blob(limit: int) -> PackedByteArray:
	var size: int = i32()
	if size == -1 or failed:
		return PackedByteArray()
	if size < 0 or size > limit or not _advance(size):
		failed = true
		return PackedByteArray()
	return _data.slice(_pos - size, _pos)


func count(limit: int = 65536) -> int:
	var size: int = i32()
	if failed or size < 0 or size > limit or size > _entries_left:
		failed = true
		return 0
	_entries_left -= size
	return size


## Mảng chuỗi có cờ null đứng trước.
func strings(limit: int = 65536) -> PackedStringArray:
	return string_list(limit) if flag() else PackedStringArray()


func string_list(limit: int = 65536) -> PackedStringArray:
	var out: PackedStringArray = []
	for i: int in count(limit):
		if failed:
			break
		out.append(text())
	return out


func string_set(limit: int = 500000) -> Dictionary[String, bool]:
	var out: Dictionary[String, bool] = {}
	for i: int in count(limit):
		if failed:
			break
		out[text()] = true
	return out


func map_i64() -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for i: int in count():
		if failed:
			break
		var key: String = text()
		out[key] = i64()
	return out


func map_i32() -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for i: int in count():
		if failed:
			break
		var key: String = text()
		out[key] = i32()
	return out


func map_text() -> Dictionary[String, String]:
	var out: Dictionary[String, String] = {}
	for i: int in count():
		if failed:
			break
		var key: String = text()
		out[key] = text()
	return out


func _advance(size: int) -> bool:
	if failed or size > _end - _pos:
		failed = true
		return false
	_pos += size
	return true

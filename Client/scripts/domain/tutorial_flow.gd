class_name TutorialFlow
extends RefCounted
## 11 bước hướng dẫn (D02, S04). TUT_001 (hồ sơ khu vực) do máy chủ đánh dấu xong khi tạo đảo, nên client bắt đầu từ TUT_002.
## Bước hiện tại là bước đầu tiên có cờ trước mà chưa có cờ của nó; mở lại app thì tiếp tục đúng chỗ.

enum Anchor { NONE, SCREEN, CELL, BUILDING, DRAGON }

const FARM_ID: String = "B_TFARM"
const FARM_OFFSET_X: int = 6
const FIRST_SPECIES: String = "DRG_001"

const NAME_LIMIT: int = 16
# Một nguyên âm tiếng Việt có thể gồm chữ và hai dấu. Dành thêm một ký tự
# để tên dán quá dài vẫn báo lỗi thay vì bị cắt thành một tên hợp lệ.
const NAME_INPUT_LIMIT: int = NAME_LIMIT * 3 + 1
# Mỗi dấu ánh xạ từ hàng chữ gốc sang hàng chữ đã ghép cùng vị trí.
const NAME_VOWELS: String = "AaĂăÂâEeÊêIiOoÔôƠơUuƯưYy"
const NAME_PAIRS: Dictionary = {
	"\u0300": [NAME_VOWELS, "ÀàẰằẦầÈèỀềÌìÒòỒồỜờÙùỪừỲỳ"],
	"\u0301": [NAME_VOWELS, "ÁáẮắẤấÉéẾếÍíÓóỐốỚớÚúỨứÝý"],
	"\u0303": [NAME_VOWELS, "ÃãẴẵẪẫẼẽỄễĨĩÕõỖỗỠỡŨũỮữỸỹ"],
	"\u0309": [NAME_VOWELS, "ẢảẲẳẨẩẺẻỂểỈỉỎỏỔổỞởỦủỬửỶỷ"],
	"\u0323": [NAME_VOWELS, "ẠạẶặẬậẸẹỆệỊịỌọỘộỢợỤụỰựỴỵ"],
	"\u0302": ["AaEeOoẠạẸẹỌọ", "ÂâÊêÔôẬậỆệỘộ"],
	"\u0306": ["AaẠạ", "ĂăẶặ"],
	"\u031b": ["OoUuÒòÙùÓóÚúÕõŨũỎỏỦủỌọỤụ", "ƠơƯưỜờỪừỚớỨứỠỡỮữỞởỬửỢợỰự"],
}

class Step extends RefCounted:
	var id: String
	var number: int
	var endpoint: String
	var previous: String
	var event: String
	var anchor: Anchor
	var text_key: String

	func _init(p_id: String, p_number: int, p_endpoint: String, p_previous: String, p_event: String, p_anchor: Anchor, p_text_key: String) -> void:
		id = p_id
		number = p_number
		endpoint = p_endpoint
		previous = p_previous
		event = p_event
		anchor = p_anchor
		text_key = p_text_key

static var _steps: Array[Step] = [
	Step.new("TUT_002", 1, "intro.complete_or_skip", "region_ok", "intro_seen", Anchor.SCREEN, "ui.godot.intro"),
	Step.new("TUT_003", 2, "leader.create", "intro_seen", "leader_created", Anchor.SCREEN, "ui.lc.title"),
	Step.new("TUT_004", 3, "tutorial.find_egg", "leader_created", "egg_found", Anchor.CELL, "ui.godot.find_egg"),
	Step.new("TUT_005", 4, "tutorial.place_egg", "egg_found", "egg_placed", Anchor.BUILDING, "ui.godot.place_egg"),
	Step.new("TUT_006", 5, "tutorial.hatch_complete", "egg_placed", "egg_hatched", Anchor.BUILDING, "ui.tut.hatching"),
	Step.new("TUT_007", 6, "tutorial.dragon_seen", "egg_hatched", "dragon_1_id", Anchor.DRAGON, "ui.tut.hello"),
	Step.new("TUT_008", 7, "tutorial.build_farm", "dragon_1_id", "farm_1_built", Anchor.CELL, "ui.tut.build_farm"),
	Step.new("TUT_009", 8, "UI_building_collect", "farm_1_built", "first_harvest", Anchor.BUILDING, "ui.tut.harvest"),
	Step.new("TUT_010", 9, "tutorial.feed", "first_harvest", "first_feed", Anchor.DRAGON, "ui.tut.feed"),
	Step.new("TUT_011", 10, "tutorial.complete", "first_feed", "tutorial_done", Anchor.SCREEN, "ui.tut.free"),
]


static func steps() -> Array[Step]:
	return _steps


static func current(state: IslandState) -> Step:
	if state == null or state.account.tutorial_done:
		return null
	var flags: Dictionary[String, bool] = state.account.tutorial_flags
	for step: Step in _steps:
		if flags.has(step.previous) and not flags.has(step.event):
			return step
	return null


static func first_dragon(state: IslandState) -> DragonState:
	for dragon: DragonState in state.dragons:
		if dragon.species_id == FIRST_SPECIES:
			return dragon
	return state.dragons[0] if not state.dragons.is_empty() else null


static func farm_cell(state: IslandState) -> Vector2i:
	var hq: BuildingState = state.building_of_type(IslandState.HQ)
	return Vector2i(hq.x + FARM_OFFSET_X, hq.y) if hq != null else Vector2i.ZERO


## Ô cần chạm của bước CELL.
static func target_cell(step: Step, state: IslandState) -> Vector2i:
	return state.tutorial_bush if step.id == "TUT_004" else farm_cell(state)


## Công trình hoặc rồng cần chạm; rỗng với bước khác.
static func target_id(step: Step, state: IslandState) -> String:
	match step.anchor:
		Anchor.BUILDING:
			if step.id == "TUT_009":
				return FARM_ID
			var nest: BuildingState = state.building_of_type(IslandState.NEST)
			return nest.id if nest != null else ""
		Anchor.DRAGON:
			var dragon: DragonState = first_dragon(state)
			return dragon.id if dragon != null else ""
		_:
			return ""


static func command_target(step: Step) -> String:
	return FARM_ID if step.id == "TUT_009" else ""


static func payload(step: Step, state: IslandState) -> String:
	match step.id:
		"TUT_002":
			return "mode=complete"
		"TUT_005":
			return "egg_id=%s&nest_id=%s" % [state.eggs[0].id if not state.eggs.is_empty() else "", target_id(step, state)]
		"TUT_006":
			var job: JobState = state.hatch_job()
			return "job_id=" + (job.id if job != null else "")
		"TUT_007", "TUT_010":
			return "dragon_id=" + target_id(step, state)
		_:
			return ""


## Ghép nguyên âm tiếng Việt trước khi đếm và gửi, như NFC của LeaderCreatePresenter.
## Giữ nguyên dấu không ghép được để bước kiểm tra từ chối, không tự xóa ký tự.
static func compose_name(value: String) -> String:
	var result: String = ""
	for letter: String in value:
		if not result.is_empty() and NAME_PAIRS.has(letter):
			var pair: Array = NAME_PAIRS[letter]
			var index: int = pair[0].find(result.right(1))
			if index >= 0:
				result = result.left(-1) + pair[1][index]
				continue
		result += letter
	return result


## Mã lỗi tên thủ lĩnh, rỗng nếu hợp lệ: 3–16 ký tự, chữ có dấu, số, khoảng trắng đơn.
static func leader_name_error(value: String) -> String:
	value = compose_name(value)
	if value.length() < 3 or value.length() > NAME_LIMIT:
		return "ui.lc.err.length"
	# Máy chủ kiểm từng char UTF-16 bằng char.IsLetterOrDigit.
	for i: int in value.length():
		if value.unicode_at(i) > 0xffff:
			return "error.NAME_REJECTED"
	if value != value.strip_edges() or value.contains("  ") or RegEx.create_from_string("^[\\p{L}\\p{Nd} ]+$").search(value) == null:
		return "error.NAME_REJECTED"
	return ""

class_name MoodRules
extends RefCounted
## Rồng trên đảo đang làm gì để chọn dáng (AN03 §1.2). Chỉ để nhìn, tính từ trạng thái máy chủ gửi.

enum Mood { FREE, ASLEEP, WORKING, POSTED }

const TIRED: int = 20
const STARVING: int = 10
## Đói thấy rõ: chạm vào thì đòi ăn (AN12 §5).
const HUNGRY: int = 25
const SLEEPY: int = 60
## Một ngày trên đảo dài 120 phút theo giờ máy chủ: ngày 75, hoàng hôn 10, đêm 25, bình minh 10 (D06-Detail §6).
const DAY: int = 7200
const NIGHT_FROM: int = 85 * 60
const NIGHT_TO: int = 110 * 60


static func is_night(now: int) -> bool:
	var phase: int = posmod(now, DAY)
	return phase >= NIGHT_FROM and phase < NIGHT_TO


static func of(dragon: DragonState, now: int) -> Mood:
	if dragon.evolving or dragon.energy < TIRED or dragon.satiety < STARVING:
		return Mood.ASLEEP
	if is_posted(dragon):
		return Mood.POSTED if WorkRules.is_waiting(dragon.task) else Mood.WORKING
	if dragon.task == null and dragon.energy < SLEEPY and is_night(now):
		return Mood.ASLEEP
	return Mood.FREE


## Đói hoặc mệt thấy rõ: giọng trầm và chậm hơn.
static func is_weary(dragon: DragonState) -> bool:
	return dragon.energy < TIRED or dragon.satiety < HUNGRY


## Có chỗ làm ở một công trình: sản xuất, xây hoặc chăm Tâm đảo.
static func is_posted(dragon: DragonState) -> bool:
	return dragon.task != null and dragon.task.kind in ["production", "build", "core"]


## Dấu trên đầu rồng, chỉ khi có hậu quả (D21.14) và mỗi con một dấu theo thứ tự này; rỗng khi con rồng ổn.
static func sign_of(dragon: DragonState, evolved: bool) -> String:
	if dragon.satiety < HUNGRY:
		return "hungry"
	if dragon.energy < TIRED:
		return "tired"
	if dragon.health < PveRules.MIN_HEALTH:
		return "sick"
	return "evolved" if evolved else ""

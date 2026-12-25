class_name SkyRules
extends RefCounted
## Màu trời của một ngày đảo 120 phút: ngày 75, hoàng hôn 10, đêm 25, bình minh 10 (D06.48–49). Mọi máy cùng pha theo giờ máy chủ.
## Mỗi màu là hệ số nhân lên ánh sáng ban ngày đã đặt trong cảnh, nên ngày trên đảo vẫn đúng như bản vẽ.

enum Phase { DAY, DUSK, NIGHT, DAWN }

const DUSK_FROM: int = 75 * 60

## Phút của từng mốc; giữa hai mốc thì chuyển dần. Mốc cuối trùng mốc đầu của ngày sau.
const MINUTES: Array[float] = [0, 74, 80, 87, 108, 115, 120]
const SUN: Array[Color] = [Color.WHITE, Color.WHITE, Color(1.12, 0.84, 0.66), Color(0.48, 0.58, 0.86), Color(0.48, 0.58, 0.86), Color(1.06, 0.9, 0.78), Color.WHITE]
const AMBIENT: Array[Color] = [Color.WHITE, Color.WHITE, Color(0.94, 0.82, 0.88), Color(0.5, 0.58, 0.82), Color(0.5, 0.58, 0.82), Color(0.84, 0.82, 0.92), Color.WHITE]
const SEA: Array[Color] = [Color.WHITE, Color.WHITE, Color(1.0, 0.82, 0.8), Color(0.36, 0.46, 0.64), Color(0.36, 0.46, 0.64), Color(0.95, 0.84, 0.82), Color.WHITE]
const LAMPS: Array[float] = [0, 0, 0.5, 1, 1, 0.35, 0]


class Look extends RefCounted:
	var sun: Color
	var ambient: Color
	var sea: Color
	## Đèn sáng tới đâu, 0 đến 1.
	var lamps: float


static func phase(now: int) -> Phase:
	var second: int = posmod(now, MoodRules.DAY)
	if second < DUSK_FROM:
		return Phase.DAY
	return Phase.DUSK if second < MoodRules.NIGHT_FROM else Phase.NIGHT if second < MoodRules.NIGHT_TO else Phase.DAWN


static func look(now: int) -> Look:
	var minute: float = posmod(now, MoodRules.DAY) / 60.0
	var at: int = 0
	while minute >= MINUTES[at + 1]:
		at += 1
	var way: float = smoothstep(MINUTES[at], MINUTES[at + 1], minute)
	var out: Look = Look.new()
	out.sun = SUN[at].lerp(SUN[at + 1], way)
	out.ambient = AMBIENT[at].lerp(AMBIENT[at + 1], way)
	out.sea = SEA[at].lerp(SEA[at + 1], way)
	out.lamps = lerpf(LAMPS[at], LAMPS[at + 1], way)
	return out

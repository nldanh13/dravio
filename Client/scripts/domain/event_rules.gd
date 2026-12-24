class_name EventRules
extends RefCounted
## Cuối tuần nghiên cứu (D20.35): thứ Bảy đầu mỗi tháng, giờ UTC. Việc bắt đầu trong lúc đó xong nhanh hơn,
## việc đang chạy giữ nguyên giờ. Lịch khớp ResearchWeekend.cs; máy chủ chốt giờ thật.

const DAY: int = 86400


## Lúc bắt đầu cuối tuần đang diễn ra, hoặc cuối tuần kế tiếp.
static func weekend_start(now: int) -> int:
	var today: Dictionary = Time.get_datetime_dict_from_unix_time(now)
	var year: int = today["year"]
	var month: int = today["month"]
	var start: int = _first_saturday(year, month)
	if now < start + ResearchCatalog.p2().weekend_seconds:
		return start
	return _first_saturday(year, month + 1) if month < 12 else _first_saturday(year + 1, 1)


static func weekend_end(now: int) -> int:
	return weekend_start(now) + ResearchCatalog.p2().weekend_seconds


## Đang diễn ra và đảo đã tới lúc dùng được Học viện.
static func is_running(state: IslandState, now: int) -> bool:
	return cut(state, now) > 0 and state.research.enabled and state.account.tutorial_done \
		and state.account.hq_level >= Catalog.p1().building(ResearchCatalog.ACADEMY).unlock_hq


## Phần trăm thời gian được bớt cho một cấp bắt đầu lúc [param at].
static func cut(state: IslandState, at: int) -> int:
	return ResearchCatalog.p2().weekend_cut if state.events_enabled and at >= weekend_start(at) else 0


static func _first_saturday(year: int, month: int) -> int:
	var first: int = Time.get_unix_time_from_datetime_dict({"year": year, "month": month, "day": 1, "hour": 0, "minute": 0, "second": 0})
	var weekday: int = Time.get_datetime_dict_from_unix_time(first)["weekday"]
	return first + (Time.WEEKDAY_SATURDAY - weekday) * DAY

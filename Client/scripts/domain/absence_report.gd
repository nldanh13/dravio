class_name AbsenceReport
extends RefCounted
## Những gì đáng nói khi người chơi trở lại sau hơn bốn giờ (S13). Chỉ nói việc đã có, không nói thứ đã lỡ.

const AWAY_SECONDS: int = 4 * 3600

## Số công trình đầy hàng và lượng đang chờ thu theo tài nguyên.
var full: int = 0
var waiting: Dictionary[String, int] = {}
## Tên các việc đã xong trong lúc vắng.
var finished: PackedStringArray = []
## Tên các rồng đang đói.
var hungry: PackedStringArray = []


## Trả null khi vắng chưa đủ lâu, còn trong hướng dẫn hoặc không có dòng nào đáng nói.
static func make(entry: AbsenceLog.Entry, state: IslandState, now: int) -> AbsenceReport:
	if entry == null or now - entry.seen_at <= AWAY_SECONDS or not state.account.tutorial_done:
		return null
	var report: AbsenceReport = AbsenceReport.new()
	for building: BuildingState in state.buildings:
		if TodoRules.is_full(building, now):
			report.full += 1
			var id: String = Catalog.p1().building(building.type_id).produces
			report.waiting[id] = report.waiting.get(id, 0) + building.buffer_at(now)
	for job: JobState in entry.jobs:
		if job.end_at > entry.seen_at and job.end_at <= now:
			report.finished.append(job_name(job))
	for dragon: DragonState in state.dragons:
		if dragon.satiety < TodoRules.HUNGRY:
			report.hungry.append(dragon.display_name(I18n.locale))
	return null if report.full == 0 and report.finished.is_empty() and report.hungry.is_empty() else report


static func job_name(job: JobState) -> String:
	match job.kind:
		JobState.Kind.INCUBATE: return I18n.t("ui.wb.job.incubate")
		JobState.Kind.BREED: return I18n.t("ui.wb.job.breed")
		JobState.Kind.EVOLVE: return I18n.t("ui.wb.job.evolve")
	return I18n.t("ui.wb.job.upgrade", {"building": I18n.name_of(job.building_name), "n": str(job.target_level)})

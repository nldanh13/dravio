class_name WelcomeRules
extends RefCounted
## Hộp "Khi bạn vắng mặt" (S13): nhiều nhất ba dòng về thứ đã có thật, không dự báo và không kể thứ đã lỡ.

const AWAY_SECONDS: int = 4 * 3600

enum Kind { FULL, DONE, HUNGRY }

class Line extends RefCounted:
	var kind: Kind
	var text: String = ""

	func _init(p_kind: Kind, p_text: String) -> void:
		kind = p_kind
		text = p_text


## Rỗng khi vắng chưa quá bốn giờ, máy này chưa từng mở đảo, hoặc không có gì đáng nói.
static func lines(state: IslandState, visit: VisitLog, now: int) -> Array[Line]:
	var out: Array[Line] = []
	if visit == null or now - visit.at <= AWAY_SECONDS or not state.account.tutorial_done:
		return out
	var todo: Array[TodoRules.Item] = TodoRules.items(state, now)
	for item: TodoRules.Item in todo:
		if item.kind == TodoRules.Kind.HARVEST:
			out.append(Line.new(Kind.FULL, I18n.t("ui.wb.full", {"n": str(item.count)})))
	var done: Array[VisitLog.Work] = []
	for work: VisitLog.Work in visit.work:
		if work.end_at > visit.at and work.end_at <= now:
			done.append(work)
	if done.size() == 1:
		out.append(Line.new(Kind.DONE, I18n.t("ui.wb.job_done", {"job": _name(done[0])})))
	elif done.size() > 1:
		out.append(Line.new(Kind.DONE, I18n.t("ui.wb.jobs_done", {"n": str(done.size())})))
	for item: TodoRules.Item in todo:
		if item.kind == TodoRules.Kind.FEED:
			out.append(Line.new(Kind.HUNGRY, I18n.t("ui.wb.hungry", {"n": str(item.count)})))
	return out


## Hàng đang chờ thu ở mọi công trình, theo tài nguyên.
static func waiting(state: IslandState, now: int) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for building: BuildingState in state.buildings:
		var amount: int = building.buffer_at(now)
		if amount > 0:
			var id: String = Catalog.p1().building(building.type_id).produces
			out[id] = out.get(id, 0) + amount
	return out


static func _name(work: VisitLog.Work) -> String:
	match work.kind:
		JobState.Kind.INCUBATE: return I18n.t("ui.wb.job.incubate")
		JobState.Kind.BREED: return I18n.t("ui.wb.job.breed")
		JobState.Kind.EVOLVE: return I18n.t("ui.wb.job.evolve")
	var def: Catalog.Building = Catalog.p1().building(work.type_id)
	return I18n.t("ui.wb.job.upgrade", {"building": I18n.name_of(def.name) if def != null else "", "n": str(maxi(1, work.level))})

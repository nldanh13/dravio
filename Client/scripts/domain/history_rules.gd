class_name HistoryRules
extends RefCounted
## Lịch sử các khoản lớn trong 30 ngày (S26, D11.48). Máy chủ ghi và tự bỏ dòng cũ, ở đây chỉ gọi tên và lọc.

## Loại việc → nhóm để lọc.
const GROUPS: Dictionary[String, String] = {
	"build": "building", "upgrade": "building", "specialize": "building", "research": "research", "evolve": "evolution",
}


## Mới nhất trước. [param group] rỗng là mọi nhóm.
static func shown(state: IslandState, group: String = "") -> Array[RefundRecord]:
	var out: Array[RefundRecord] = []
	for item: RefundRecord in state.history:
		if group.is_empty() or GROUPS[item.kind] == group:
			out.push_front(item)
	return out


## Các nhóm đang có dòng, theo thứ tự cố định.
static func groups(state: IslandState) -> Array[String]:
	var out: Array[String] = []
	for group: String in ["building", "research", "evolution"]:
		if not shown(state, group).is_empty():
			out.append(group)
	return out


static func title(item: RefundRecord) -> String:
	var subject: String = item.subject
	match item.kind:
		"build", "upgrade":
			subject = I18n.name_of(Catalog.p1().building(item.subject).name)
		"specialize":
			subject = SpecRules.name_of(item.subject)
		"research":
			subject = ResearchRules.name_of(item.subject)
		"evolve":
			subject = EvolutionRules.name_of(item.subject)
	return I18n.t("ui.history." + item.kind, {"name": subject, "n": str(item.level)})

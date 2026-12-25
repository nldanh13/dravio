class_name MemoryRules
extends RefCounted
## Kỷ niệm của từng rồng: máy chủ ghi các mốc lớn, ở đây chỉ gọi tên. Không cộng chỉ số nào.

## Loại mốc → hình trong Glyph.
const KINDS: Dictionary[String, String] = {"born": "heart", "grown": "food", "evolved": "star", "level": "xp", "wins": "sword", "child": "heart"}
## Từ số trận thắng này thì được gọi là Cựu binh (D05-Detail §10).
const VETERAN: int = 100


static func is_open(state: IslandState) -> bool:
	return state.memories_enabled and state.account.tutorial_done


## Mới nhất trước; cuối cùng là ngày nở.
static func of(dragon: DragonState, state: IslandState) -> Array[DragonMoment]:
	var out: Array[DragonMoment] = []
	for moment: DragonMoment in state.memories:
		if moment.dragon_id == dragon.id:
			out.push_front(moment)
	if dragon.born_at > 0:
		var born: DragonMoment = DragonMoment.new()
		born.at = dragon.born_at
		born.kind = "born"
		out.append(born)
	return out


static func text(moment: DragonMoment) -> String:
	var subject: String = ""
	match moment.kind:
		"evolved":
			subject = EvolutionRules.name_of(moment.subject)
		"child":
			subject = I18n.name_of(Catalog.p1().species(moment.subject).name)
	var key: String = "first_win" if moment.kind == "wins" and moment.count == 1 else moment.kind
	return I18n.t("ui.memory." + key, {"name": subject, "n": I18n.number(moment.count)})


## Dòng tổng số trận thắng, rỗng khi chưa thắng trận nào.
static func record(dragon: DragonState, state: IslandState) -> String:
	var won: int = state.battles_won.get(dragon.id, 0)
	if won == 0:
		return ""
	return I18n.t("ui.memory.veteran" if won >= VETERAN else "ui.memory.record", {"n": I18n.number(won)})

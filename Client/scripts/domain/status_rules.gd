class_name StatusRules
extends RefCounted
## Trạng thái và phản ứng nguyên tố trong trận (D09-Detail §6). Máy chủ tính; ở đây chỉ đọc lại để người chơi hiểu.
## Danh mục chỉ có những thứ máy chủ thật sự áp dụng.

const BLIND: String = "STS_008"


static func is_open(state: IslandState) -> bool:
	return state.statuses_enabled


## Dòng nhật ký nói về trạng thái hoặc phản ứng, không phải một cú ra đòn.
static func is_mark(event: BattleState.Event) -> bool:
	return event.skill_id.begins_with("STS_") or event.skill_id.begins_with("REA_")


static func title(id: String) -> String:
	if id.begins_with("REA_"):
		return I18n.t("ui.battle.reaction." + id).get_slice(" (", 0)
	return I18n.t("status." + id)


## Chữ nổi: tên khi vừa dính, số máu mất khi bỏng, "Trượt" khi bị chói.
static func caption(event: BattleState.Event) -> String:
	if event.cast:
		return title(event.skill_id)
	if event.skill_id == BLIND:
		return I18n.t("ui.status.missed")
	return "%s -%s" % [title(event.skill_id), I18n.number(event.amount)]


## Các trạng thái đội này gây được, theo thứ tự nguyên tố của trò chơi.
static func statuses(team: Array[DragonState]) -> Array[Dictionary]:
	var out: Array[Dictionary] = []
	for row: Dictionary in Catalog.p1().battle_statuses:
		if _has(team, str(row["element"])):
			out.append(row)
	return out


## Các phản ứng đội này tự tạo được: một con gây trạng thái, con khác nguyên tố đánh trúng.
static func reactions(team: Array[DragonState]) -> Array[Dictionary]:
	var out: Array[Dictionary] = []
	for row: Dictionary in Catalog.p1().battle_reactions:
		if _has(team, str(row["element"])) and _has(team, source(str(row["status"]))):
			out.append(row)
	return out


## Ô nào nối với ô nào để ra phản ứng: x là con gây trạng thái, y là con đánh trúng sau đó.
## Có nhiều cặp thì lấy cặp đứng gần nhau nhất. [param team] theo thứ tự ô, null là ô trống.
static func link(row: Dictionary, team: Array[DragonState]) -> Vector2i:
	var best: Vector2i = Vector2i(-1, -1)
	var first: String = source(str(row["status"]))
	for from: int in team.size():
		if team[from] == null or team[from].element != first:
			continue
		for to: int in team.size():
			if team[to] == null or team[to].element != str(row["element"]):
				continue
			if best.x < 0 or absi(to - from) < absi(best.y - best.x):
				best = Vector2i(from, to)
	return best


## Nguyên tố gây ra trạng thái này.
static func source(status: String) -> String:
	for row: Dictionary in Catalog.p1().battle_statuses:
		if row["id"] == status:
			return str(row["element"])
	return ""


static func status_text(row: Dictionary) -> String:
	return I18n.t("ui.status.effect." + str(row["id"]), {"n": str(int(row["value"])), "s": str(int(row["seconds"]))})


static func reaction_text(row: Dictionary) -> String:
	var status: String = title(str(row["status"]))
	var text: String
	match str(row["effect"]):
		"freeze":
			text = I18n.t("ui.prep.reaction.effect.freeze", {"s": str(int(row["value"]))})
		"spread_burn":
			text = I18n.t("ui.prep.reaction.effect.spread", {"status": status, "n": str(int(row["value"]))})
		_:
			text = I18n.t("ui.prep.reaction.effect.multiplier", {"v": I18n.decimal(row["value"])})
	return text + (I18n.t("ui.prep.reaction.consume", {"status": status}) if row["consume"] == true else "")


static func condition_text(row: Dictionary) -> String:
	return I18n.t("ui.prep.reaction.condition", {
		"a": I18n.t("element." + source(str(row["status"]))),
		"status": title(str(row["status"])),
		"b": I18n.t("element." + str(row["element"])),
	})


## Đội mình đã tạo mỗi phản ứng bao nhiêu lần trong trận.
static func played(battle: BattleState) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	for event: BattleState.Event in battle.events:
		if event.skill_id.begins_with("REA_") and battle.team.has(event.actor):
			out[event.skill_id] = out.get(event.skill_id, 0) + 1
	return out


## Những con đã tạo phản ứng này, theo thứ tự ra đòn.
static func triggers(battle: BattleState, id: String) -> PackedStringArray:
	var out: PackedStringArray = []
	for event: BattleState.Event in battle.events:
		if event.skill_id == id and battle.team.has(event.actor) and not out.has(event.actor):
			out.append(event.actor)
	return out


static func reaction(id: String) -> Dictionary:
	for row: Dictionary in Catalog.p1().battle_reactions:
		if row["id"] == id:
			return row
	return {}


static func _has(team: Array[DragonState], element: String) -> bool:
	return team.any(func(dragon: DragonState) -> bool: return dragon.element == element)

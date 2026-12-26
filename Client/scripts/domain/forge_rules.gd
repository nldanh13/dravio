class_name ForgeRules
extends RefCounted
## Trang bị bậc cao: chỉ số phụ, ngọc, nâng độ hiếm và quà chế tạo. Chỉ số phụ do máy chủ tung một lần lúc làm ra món.

const SOCKET: String = "UI_gear_view_socket"
const UNSOCKET: String = "UI_gear_view_unsocket"
const UPGRADE: String = "UI_gear_view_rarity_upgrade"
const UNLOCK: String = "blueprint.unlock"
const CLAIM: String = "forge.claim"

## Phần riêng của một món bậc cao.
class Make extends RefCounted:
	var lines: Dictionary[String, int] = {}
	## Mã ngọc từng ô, rỗng là ô trống.
	var gems: PackedStringArray = []

## Một món quà ở màn Chế tạo: nói gì, bấm được gì.
class Gift extends RefCounted:
	var title: String = ""
	var note: String = ""
	var item: String = ""
	## Lệnh và mục tiêu khi bấm; rỗng nếu chưa bấm được.
	var endpoint: String = ""
	var target: String = ""
	## Kỳ này đã nhận rồi.
	var done: bool = false


static func _rules() -> Dictionary:
	return Catalog.p1().forge


static func make_of(state: IslandState, gear_id: String) -> Make:
	return state.gear_makes.get(gear_id)


## Số ô ngọc có tác dụng trên mỗi món, theo độ hiếm của rồng (D05-Detail §2).
static func open_sockets(dragon: DragonState) -> int:
	var open: Array = Catalog.p1().rules["gear"]["dragon_sockets"]
	return int(open[Rarity.index(dragon.rarity)])


## Tổng một chỉ số từ dòng phụ và ngọc của mọi món rồng đang mặc.
static func total(state: IslandState, dragon: DragonState, stat: String) -> int:
	var sum: int = 0
	for item: GearState in state.gear:
		var make: Make = make_of(state, item.id)
		if item.dragon_id != dragon.id or make == null or dragon.level < Catalog.p1().gear(item.def_id).min_level:
			continue
		sum += make.lines.get(stat, 0)
		for i: int in mini(open_sockets(dragon), make.gems.size()):
			var gem: Catalog.Item = Catalog.p1().item(make.gems[i])
			if gem != null and gem.stat == stat:
				sum += gem.percent
	return sum


static func line_name(stat: String) -> String:
	return I18n.t("ui.forge.line." + stat)


static func line_text(stat: String, percent: int) -> String:
	return "%s +%d%%" % [line_name(stat), percent]


## Những gì có thể tung ra, kèm tỷ lệ từng mức.
static func pool_text(def: Catalog.Gear) -> String:
	var names: PackedStringArray = []
	for stat: String in def.options:
		names.append(line_name(stat))
	return I18n.t("ui.forge.pool", {"list": ", ".join(names)})


static func odds_text() -> String:
	var parts: PackedStringArray = []
	var rules: Dictionary = Catalog.p1().rules["gear"]
	var values: Array = rules["line_values"]
	var weights: Array = rules["line_weights"]
	for i: int in values.size():
		parts.append("+%d%% (%d%%)" % [int(values[i]), int(weights[i])])
	return I18n.t("ui.forge.pool_odds", {"list": ", ".join(parts)})


## Ngọc đang có trong túi.
static func gems(state: IslandState) -> Array[Catalog.Item]:
	var out: Array[Catalog.Item] = []
	for item: Catalog.Item in Catalog.p1().items:
		if item.action == "gear.socket" and state.item_count(item.id) > 0:
			out.append(item)
	return out


## Món có thể dùng thêm khi nâng [param kept]: cùng ô, cùng độ hiếm, không ai mặc; món yếu đứng trước.
static func spare(state: IslandState, kept: GearState) -> Array[GearState]:
	var def: Catalog.Gear = Catalog.p1().gear(kept.def_id)
	var out: Array[GearState] = []
	for item: GearState in state.gear:
		var other: Catalog.Gear = Catalog.p1().gear(item.def_id)
		if item != kept and other != null and other.slot == def.slot and other.rarity == def.rarity and item.dragon_id.is_empty():
			out.append(item)
	out.sort_custom(func(a: GearState, b: GearState) -> bool:
		return a.enhance < b.enhance if a.enhance != b.enhance else a.id < b.id)
	return out


static func socket_payload(gear_id: String, at: int, gem: String = "") -> String:
	return "gear_id=%s&socket=%d" % [gear_id, at] + ("" if gem.is_empty() else "&gem=" + gem)


static func upgrade_payload(kept: String, others: Array[String], output: String) -> String:
	return "gear_id=%s&with=%s&output=%s" % [kept, ",".join(others), output]


static func has_blueprint(state: IslandState) -> bool:
	return state.quests.claimed.has(str(_rules()["blueprint"]["unlock"]))


## Quà tuần và bản vẽ. Bản vẽ đã dùng thì thôi hiện.
static func gifts(state: IslandState) -> Array[Gift]:
	var out: Array[Gift] = []
	if not state.forge_enabled:
		return out
	var weekly: Dictionary = _rules()["weekly"]
	var gift: Gift = Gift.new()
	gift.title = I18n.t("ui.forge.gift.weekly")
	gift.item = "ITM_019"
	var days: int = state.quests.weekly.get("daily_complete", 0)
	var need: int = int(weekly["days"])
	if state.quests.claimed.has("%s@%d" % [weekly["id"], state.quests.week_id]):
		gift.note = I18n.t("ui.forge.gift.weekly_done")
		gift.done = true
	else:
		gift.note = I18n.t("ui.forge.gift.weekly_progress", {"n": str(mini(days, need)), "m": str(need)})
		if days >= need:
			gift.endpoint = CLAIM
			gift.target = str(weekly["id"])
	out.append(gift)
	if not has_blueprint(state):
		out.append(_blueprint(state, _rules()["blueprint"]))
	return out


## Một thẻ là đủ: quà bấm được trước, rồi tới món còn phải chờ, cuối cùng là quà tuần đã nhận.
static func shown_gift(state: IslandState) -> Gift:
	var all: Array[Gift] = gifts(state)
	for gift: Gift in all:
		if not gift.endpoint.is_empty():
			return gift
	for gift: Gift in all:
		if not gift.done:
			return gift
	return all[0] if not all.is_empty() else null


static func _blueprint(state: IslandState, rules: Dictionary) -> Gift:
	var gift: Gift = Gift.new()
	gift.item = str(rules["item"])
	gift.title = I18n.name_of(Catalog.p1().item_name(gift.item))
	if state.item_count(gift.item) > 0:
		var ready: bool = state.account.hq_level >= int(rules["unlock_hq"])
		gift.note = I18n.t("ui.forge.gift.blueprint_use" if ready else "ui.forge.gift.blueprint_wait", {"hq": str(int(rules["unlock_hq"]))})
		gift.endpoint = UNLOCK if ready else ""
		return gift
	var wins: int = state.pve.first_wins.size()
	var need: int = int(rules["wins"])
	gift.note = I18n.t("ui.forge.gift.blueprint_progress", {"hq": str(int(rules["hq"])), "n": str(mini(wins, need)), "m": str(need)})
	if state.account.hq_level >= int(rules["hq"]) and wins >= need:
		gift.endpoint = CLAIM
		gift.target = str(rules["id"])
	return gift

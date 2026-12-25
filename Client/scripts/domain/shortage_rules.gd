class_name ShortageRules
extends RefCounted
## Còn thiếu gì và kiếm ở đâu (C-16). Chỉ kể những nguồn người chơi dùng được ngay trên đảo lúc này.

## Một tài nguyên còn thiếu.
class Gap extends RefCounted:
	var id: String = ""
	var amount: int = 0
	## Hàng đang nằm trong công trình, thu về là có.
	var ready: int = 0
	## Tổng sản lượng mỗi giờ, phần nghìn.
	var rate_milli: int = 0

	## Số giây để sản xuất đủ phần còn thiếu nếu thu hoạch đều; -1 khi đảo không làm ra thứ này.
	func seconds() -> int:
		var rest: int = maxi(0, amount - ready)
		if rest == 0:
			return 0
		return (rest * 3600000 + rate_milli - 1) / rate_milli if rate_milli > 0 else -1


static func gaps(cost: Dictionary[String, int], state: IslandState, now: int) -> Array[Gap]:
	var out: Array[Gap] = []
	for id: String in cost:
		if state.balance(id) >= cost[id]:
			continue
		var gap: Gap = Gap.new()
		gap.id = id
		gap.amount = cost[id] - state.balance(id)
		for building: BuildingState in state.buildings:
			var def: Catalog.Building = Catalog.p1().building(building.type_id)
			if def != null and def.produces == id:
				gap.ready += building.buffer_at(now)
				gap.rate_milli += building.rate_per_hour_milli if building.is_producer() else 0
		out.append(gap)
	return out


## Công trình làm ra [param id] mà đảo chưa có và đã mở, null nếu không cần xây thêm.
static func to_build(id: String, state: IslandState) -> Catalog.Building:
	for def: Catalog.Building in Catalog.p1().buildings:
		if def.produces == id:
			return def if state.building_of_type(def.id) == null and def.unlock_hq <= state.account.hq_level and BuildRules.is_open(def, state) else null
	return null


## Tab nhiệm vụ có thưởng nhận được ngay gồm [param id], rỗng nếu không có.
static func quest_tab(id: String, state: IslandState) -> String:
	for tab: String in ["main", "daily", "weekly"]:
		for quest: Catalog.Quest in QuestRules.claimable(tab, state):
			if _pays(quest.rewards, id):
				return tab
	return ""


## Màn PvE đã mở, chưa thắng lần nào mà trả [param id], nếu không thì màn cao nhất thắng lại vẫn trả. Null nếu chưa có.
static func stage(id: String, state: IslandState, now: int) -> PveCatalog.Stage:
	if state.account.hq_level < TodoRules.PVE_HQ:
		return null
	var best: PveCatalog.Stage = null
	for item: PveCatalog.Stage in PveCatalog.p1().stages:
		if not PveRules.is_unlocked(item, state):
			continue
		if not state.pve.first_wins.has(item.id):
			if _pays(item.first_win, id):
				return item
		elif state.pve.repeat_left(now) > 0 and _pays(item.repeat_win, id):
			best = item
	return best


static func _pays(rewards: Array[Reward], id: String) -> bool:
	return rewards.any(func(reward: Reward) -> bool: return reward.kind == Reward.Kind.RESOURCE and reward.id == id)

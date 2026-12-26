class_name PveRules
extends RefCounted
## Điều kiện ra trận để hiển thị và gói lệnh. Theo PvePresenter và PveSquadDraft của Backend/Shared; máy chủ kiểm lại.

const RESOLVE: String = "UI_pve_resolve"
const TRIAL: String = "pve.trial"
const CONFIG_VERSION: String = "GCD-1.0"
const TACTICS: Array[String] = ["nearest", "lowest_hp", "strongest", "protect_ally"]
const MIN_HEALTH: int = 40
const ADVANTAGE: String = "advantage"


static func needs_hq(stage: PveCatalog.Stage, state: IslandState) -> bool:
	return state.account.hq_level < stage.unlock_hq


static func is_unlocked(stage: PveCatalog.Stage, state: IslandState) -> bool:
	return not needs_hq(stage, state) and (stage.previous.is_empty() or state.pve.first_wins.has(stage.previous))


## Nhà chính trước, rồi ải trước. Rỗng nếu đã mở.
static func lock_text(stage: PveCatalog.Stage, state: IslandState) -> String:
	if needs_hq(stage, state):
		return I18n.t("ui.pve.locked_hq", {"n": str(stage.unlock_hq)})
	if not is_unlocked(stage, state):
		return I18n.t("ui.pve.locked_prev", {"m": str(PveCatalog.p1().stage(stage.previous).number)})
	return ""


## Ải mở đầu tiên chưa thắng; thắng hết thì ải mở cuối.
static func next_stage(state: IslandState) -> PveCatalog.Stage:
	var last: PveCatalog.Stage = PveCatalog.p1().stages[0]
	for stage: PveCatalog.Stage in PveCatalog.p1().stages:
		if not is_unlocked(stage, state):
			continue
		last = stage
		if not state.pve.first_wins.has(stage.id):
			return stage
	return last


## Khóa chữ của một lý do duy nhất, hoặc rỗng nếu rồng ra trận được.
static func blocked_key(dragon: DragonState, now: int) -> String:
	if dragon.evolving:
		return "ui.prep.reason.evolving"
	if dragon.task != null and dragon.task.end_at > now:
		return "ui.prep.reason.away" if ExpeditionRules.is_away(dragon) else "ui.prep.reason.busy"
	if dragon.age == DragonState.Age.BABY:
		return "ui.prep.reason.age"
	if dragon.health < MIN_HEALTH:
		return "ui.prep.reason.health"
	return ""


## Cả đàn còn là rồng non thì báo trước khi vào chuẩn bị, kèm giờ con lớn sớm nhất. Rỗng nếu đã có rồng đủ tuổi.
static func age_text(state: IslandState) -> String:
	var soonest: DragonState = null
	for dragon: DragonState in state.dragons:
		if dragon.age != DragonState.Age.BABY:
			return ""
		if dragon.grows_at > 0 and (soonest == null or dragon.grows_at < soonest.grows_at):
			soonest = dragon
	if state.dragons.is_empty():
		return ""
	if soonest == null:
		return I18n.t("ui.godot.pve_age")
	return I18n.t("ui.godot.pve_age_at", {"name": soonest.display_name(I18n.locale), "t": I18n.clock(soonest.grows_at)})


## 1 mạnh hơn, -1 yếu hơn, 0 ngang.
static func matchup(dragon: DragonState, enemy: PveCatalog.Enemy) -> int:
	return signi(roundi((PveCatalog.p1().factor(dragon.element, enemy.element) - 1.0) * 100.0))


## Máy chủ đánh thử đội này nhiều trận rồi báo số trận thắng, không thưởng và không mất gì.
static func can_try(state: IslandState) -> bool:
	return ResearchRules.total("formation_practice", state) > 0


static func payload(stage: PveCatalog.Stage, lineup: PackedStringArray, tactics: String) -> String:
	return "stage_id=%s&lineup=%s&tactics=%s&config_version=%s" % [stage.id, ",".join(full_lineup(lineup)), tactics, CONFIG_VERSION]


static func full_lineup(lineup: PackedStringArray) -> PackedStringArray:
	var out: PackedStringArray = lineup.duplicate()
	out.resize(PveProgress.TEAM_MAX)
	return out


## Đánh nhanh chỉ dành cho ải đã thắng hoặc vừa đánh, khi có đội cũ.
static func can_quick(stage: PveCatalog.Stage, state: IslandState) -> bool:
	return is_unlocked(stage, state) and (state.pve.first_wins.has(stage.id) or state.pve.last_stage == stage.id) \
		and not "".join(state.pve.last_lineup).is_empty()


## Số rồng của đội cũ không ra trận được.
static func quick_missing(state: IslandState, now: int) -> int:
	var missing: int = 0
	for id: String in state.pve.last_lineup:
		if not id.is_empty() and not _available(state, id, now):
			missing += 1
	return missing


static func last_lineup(state: IslandState, now: int) -> PackedStringArray:
	var out: PackedStringArray = full_lineup(state.pve.last_lineup)
	for i: int in out.size():
		if not _available(state, out[i], now):
			out[i] = ""
	return out


## Đội hình sau khi lấp ô trống tới số rồng gợi ý. Đủ cấp trước, rồi khắc chế, cấp, sức khỏe.
static func suggested(stage: PveCatalog.Stage, lineup: PackedStringArray, state: IslandState, now: int) -> PackedStringArray:
	var out: PackedStringArray = full_lineup(lineup)
	var selected: int = 0
	for id: String in out:
		if id.is_empty():
			continue
		if not _available(state, id, now):
			return out
		selected += 1
	var candidates: Array[DragonState] = []
	for dragon: DragonState in state.dragons:
		if blocked_key(dragon, now).is_empty() and not out.has(dragon.id):
			candidates.append(dragon)
	candidates.sort_custom(_better.bind(stage))
	for i: int in out.size():
		if candidates.is_empty() or selected >= stage.team:
			break
		if out[i].is_empty():
			out[i] = candidates.pop_front().id
			selected += 1
	return out


## Hàng rồng để chọn đội (S41 §4): con ra trận được đứng trước, rồi cấp cao, rồi độ hiếm.
## [param pick] là mã nguyên tố, [constant ADVANTAGE] để chỉ xem con khắc kẻ địch chính, hoặc rỗng để xem cả đàn.
static func roster(stage: PveCatalog.Stage, state: IslandState, now: int, pick: String = "") -> Array[DragonState]:
	var filter: HerdRules.Filter = HerdRules.Filter.new()
	if not pick.is_empty() and pick != ADVANTAGE:
		filter.elements = [pick]
	var ready: Array[DragonState] = []
	var resting: Array[DragonState] = []
	for dragon: DragonState in HerdRules.view(state.dragons, filter):
		if pick == ADVANTAGE and matchup(dragon, stage.main_enemy()) <= 0:
			continue
		if blocked_key(dragon, now).is_empty():
			ready.append(dragon)
		else:
			resting.append(dragon)
	return ready + resting


## Các bộ lọc đáng bày: đàn chỉ có một nguyên tố thì không cần lọc.
static func roster_picks(stage: PveCatalog.Stage, state: IslandState) -> Array[String]:
	var out: Array[String] = []
	var strong: int = 0
	for dragon: DragonState in state.dragons:
		if not out.has(dragon.element):
			out.append(dragon.element)
		if matchup(dragon, stage.main_enemy()) > 0:
			strong += 1
	if out.size() < 2:
		return []
	out.sort()
	if strong > 0 and strong < state.dragons.size():
		out.push_front(ADVANTAGE)
	return out


## Đổi chỗ hai ô; ô trống cũng đổi được.
static func swapped(lineup: PackedStringArray, a: int, b: int) -> PackedStringArray:
	var out: PackedStringArray = lineup.duplicate()
	out[a] = lineup[b]
	out[b] = lineup[a]
	return out


static func _better(a: DragonState, b: DragonState, stage: PveCatalog.Stage) -> bool:
	var ready: bool = a.level >= stage.level
	if ready != (b.level >= stage.level):
		return ready
	if not ready and a.level != b.level:
		return a.level > b.level
	var enemy: PveCatalog.Enemy = stage.main_enemy()
	if matchup(a, enemy) != matchup(b, enemy):
		return matchup(a, enemy) > matchup(b, enemy)
	if a.level != b.level:
		return a.level > b.level
	return a.health > b.health if a.health != b.health else a.id < b.id


static func _available(state: IslandState, id: String, now: int) -> bool:
	var dragon: DragonState = state.dragon(id)
	return dragon != null and blocked_key(dragon, now).is_empty()


## Trận thua còn thiếu bao nhiêu: số kẻ địch còn đứng và phần máu còn lại của cả nhóm.
static func loss_left(battle: BattleState) -> String:
	var replay: BattleReplay = BattleReplay.new(battle)
	replay.advance(replay.end_tick())
	var left: int = 0
	var full: int = 0
	for unit: int in range(replay.team_size, replay.hp.size()):
		left += replay.hp[unit]
		full += replay.hp_max[unit]
	return I18n.t("ui.godot.loss.left", {"n": str(replay.foes_standing()), "m": str(replay.foe_count()), "p": str(ceili(100.0 * left / maxi(1, full)))})


## Gợi ý khách quan sau trận thua: việc miễn phí trước (đổi mục tiêu), rồi nguyên tố hoặc cấp.
static func loss_tips(battle: BattleState, state: IslandState, now: int) -> PackedStringArray:
	var out: PackedStringArray = []
	var stage: PveCatalog.Stage = PveCatalog.p1().stage(battle.stage_id)
	if stage == null:
		return out
	# Playtester 24/12/2026: gặp nhiều kẻ địch, "nearest" không bao giờ thắng nhiều hơn "lowest_hp" ở cùng cấp.
	if stage.foes.size() > 1 and state.pve.tactics == "nearest":
		out.append(I18n.t("ui.godot.loss.tactic", {"t": I18n.t("ui.prep.tactic.lowest_hp")}))
	var enemy: PveCatalog.Enemy = stage.main_enemy()
	var levels: int = 0
	var count: int = 0
	var countered: int = 0
	var weak: String = ""
	for id: String in battle.team:
		var dragon: DragonState = state.dragon(id)
		if dragon == null:
			continue
		levels += dragon.level
		count += 1
		if PveCatalog.p1().factor(enemy.element, dragon.element) > 1.0:
			weak = dragon.element
			countered += 1
	var average: int = levels / maxi(1, count)
	# Một con bị khắc trong đội năm con không phải lý do thua.
	if countered * 2 >= maxi(1, count):
		out.append(I18n.t("ui.result.tip_element", {"a": I18n.t("element." + enemy.element), "b": I18n.t("element." + weak)}))
	elif average < stage.level:
		out.append(I18n.t("ui.result.tip_level", {"n": str(stage.level), "m": str(average)}))
		var rewards: int = state.pve.repeat_left(now)
		if rewards > 0 and not state.pve.first_wins.is_empty():
			out.append(I18n.t("ui.godot.loss.train", {"n": str(rewards)}))
	return out

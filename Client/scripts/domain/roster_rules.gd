class_name RosterRules
extends RefCounted
## Chuyển rồng giữa đảo và Khu bảo tồn (ROSTER_V1).

const MOVE: String = "UI_dragon_profile_roster_move"
const COOLDOWN: int = 300
const RELEASE: String = "dragon.release"
const REPRESENT: String = "dragon.represent"
const FAVORITE: String = "dragon.favorite"
const REPRESENT_WAIT: int = 86400
const REWARDED_PER_DAY: int = 20
const STARTER: String = "DRG_001"
const ERA_FACTOR: Array[float] = [1.0, 2.0, 4.5, 17.0, 53.0]


static func representative(state: IslandState) -> String:
	if not state.account.representative_dragon_id.is_empty():
		return state.account.representative_dragon_id
	return state.dragons[0].id if not state.dragons.is_empty() else ""


static func wait_seconds(dragon: DragonState, now: int) -> int:
	return maxi(0, dragon.last_roster_move_at + COOLDOWN - now)


## Khóa chữ giải thích vì sao rồng chưa rời đảo được, rỗng nếu được. Đổi chỗ thì không xét luật rồng cuối cùng.
static func leave_block(state: IslandState, dragon: DragonState, now: int, swapping: bool = false) -> String:
	if dragon.task != null or dragon.evolving:
		return "ui.reason.roster_busy"
	if representative(state) == dragon.id:
		return "ui.reason.roster_rep"
	if not swapping and state.dragons.size() <= 1:
		return "ui.reason.roster_last"
	return "ui.reason.roster_cooldown" if wait_seconds(dragon, now) > 0 else ""


static func active_full(state: IslandState) -> bool:
	return state.active_cap > 0 and state.dragons.size() >= state.active_cap


static func payload(state: IslandState, dragon: DragonState, destination: String, swap_id: String = "") -> String:
	var out: String = "dragon_id=%s&destination=%s&expected_revision=%d" % [dragon.id, destination, state.revision]
	return out if swap_id.is_empty() else out + "&swap_dragon_id=" + swap_id


static func favorites(state: IslandState) -> Array[DragonState]:
	return (state.dragons + state.preserved).filter(func(dragon: DragonState) -> bool: return state.favorites.has(dragon.id))


static func favorite_payload(on: bool) -> String:
	return "on=1" if on else "on=0"


## Còn bao lâu mới đổi được rồng đại diện.
static func represent_wait(state: IslandState, now: int) -> int:
	return maxi(0, state.quests.lifetime.get("representative_changed_at", -REPRESENT_WAIT) + REPRESENT_WAIT - now)


## Khóa chữ nói vì sao chưa thả được, rỗng nếu được.
static func release_block(state: IslandState, dragon: DragonState) -> String:
	if dragon.task != null or dragon.evolving:
		return "ui.reason.roster_busy"
	if state.favorites.has(dragon.id):
		return "ui.release.favorite"
	if representative(state) == dragon.id:
		return "ui.release.rep"
	if dragon.species_id == STARTER and "".join(dragon.parent_ids).is_empty():
		return "ui.release.starter"
	return "ui.reason.roster_last" if state.dragon(dragon.id) != null and state.dragons.size() <= 1 else ""


## Phần nhận lại (D05-Detail §7); hết 20 lần có thưởng trong ngày thì rỗng.
static func release_reward(state: IslandState, dragon: DragonState) -> Dictionary[String, int]:
	var out: Dictionary[String, int] = {}
	if state.quests.daily.get("dragon_release", 0) >= REWARDED_PER_DAY:
		return out
	var share: int = [5, 8, 10][dragon.age]
	var all: float = share * dragon.level * ERA_FACTOR[ResearchRules.era(state) - 1]
	out["food"] = int(all * 20 / 10)
	out["gold"] = int(all * 10 / 10)
	return out

class_name RosterRules
extends RefCounted
## Chuyển rồng giữa đảo và Khu bảo tồn (ROSTER_V1).

const MOVE: String = "UI_dragon_profile_roster_move"
const COOLDOWN: int = 300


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

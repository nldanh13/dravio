class_name BattleWatch
extends RefCounted
## Trận PvE mới nhất người chơi đã xem tới lúc rời sân, ghi trên máy này. Tắt ứng dụng giữa trận thì kết quả
## vẫn ở máy chủ, nên lần mở sau Việc cần làm mời xem lại (S42 §5).

const TOPIC: String = "battle"
## Trận cũ hơn thì người chơi đã quên, chỉ còn trong lịch sử.
const KEEP: int = 86400

static var _uid: String = ""
static var _seen: int = 0


## Gọi khi đảo hiện ra. Lần đầu trên một máy thì coi như đã xem hết.
static func open(state: IslandState) -> void:
	if _uid == state.account.uid:
		return
	_uid = state.account.uid
	var noted: PackedStringArray = SeenItems.noted(TOPIC, state)
	if noted.is_empty():
		close(state)
	else:
		_seen = noted[0].to_int()


## Người chơi vừa rời sân đấu.
static func close(state: IslandState) -> void:
	_seen = 0
	for record: BattleRecord in state.pve.history:
		_seen = maxi(_seen, record.sequence)
	SeenItems.first_look(TOPIC, state, [str(_seen)])


## Trận chưa xem xong, null nếu không có.
static func pending(state: IslandState, now: int) -> BattleRecord:
	if _uid != state.account.uid:
		return null
	var newest: BattleRecord = null
	for record: BattleRecord in state.pve.history:
		if record.sequence > _seen and (newest == null or record.sequence > newest.sequence):
			newest = record
	if newest == null or newest.outcome == null or newest.outcome.events.is_empty() or now - newest.played_at > KEEP:
		return null
	return newest

class_name AchievementRules
extends RefCounted
## Thành tựu và danh hiệu (D20-Detail §5). Mỗi bậc nhận một lần, tính cả việc làm từ trước. Danh hiệu chỉ để khoe.

const CLAIM: String = "achievement.claim"
const DISPLAY: String = "title.display"
## Danh sách đã xem trên máy này, trong [SeenItems].
const TITLES: String = "titles"
## Chuỗi này chỉ đếm được khi máy chủ mở tiến hóa.
const EVOLVE: String = "evolve_success"


static func shown(state: IslandState) -> Array[Catalog.Achievement]:
	return Catalog.p1().achievements.filter(func(series: Catalog.Achievement) -> bool: return series.event != EVOLVE or state.evolution_enabled)


static func progress(event: String, state: IslandState) -> int:
	var counted: int = state.quests.lifetime.get(event, 0)
	match event:
		"owned_species_discovered": return state.codex_species.size()
		"pve_first_wins": return maxi(state.pve.first_wins.size(), counted)
	return counted


## Số bậc đã đạt.
static func reached(series: Catalog.Achievement, state: IslandState) -> int:
	var value: int = progress(series.event, state)
	return series.steps.filter(func(step: Catalog.Milestone) -> bool: return value >= step.goal).size()


## Các bậc đã đạt mà chưa nhận thưởng.
static func waiting(series: Catalog.Achievement, state: IslandState) -> Array[Catalog.Milestone]:
	var out: Array[Catalog.Milestone] = []
	if state.achievements_enabled:
		for step: Catalog.Milestone in series.steps.slice(0, reached(series, state)):
			if not state.account.titles_owned.has(step.id):
				out.append(step)
	return out


static func waiting_count(state: IslandState) -> int:
	var count: int = 0
	for series: Catalog.Achievement in shown(state):
		count += waiting(series, state).size()
	return count


## Thưởng của nhiều bậc gộp lại, cùng loại cộng dồn.
static func total(steps: Array[Catalog.Milestone]) -> Array[Reward]:
	var out: Array[Reward] = []
	for step: Catalog.Milestone in steps:
		for reward: Reward in step.rewards:
			var same: int = out.find_custom(func(other: Reward) -> bool: return other.id == reward.id and other.kind == reward.kind)
			if same < 0:
				var sum: Reward = Reward.new()
				sum.kind = reward.kind
				sum.id = reward.id
				sum.qty = reward.qty
				out.append(sum)
			else:
				out[same].qty += reward.qty
	return out


## Bậc kế tiếp chưa có danh hiệu của một chuỗi, null khi đã có đủ. Đạt rồi mà chưa nhận thưởng thì vẫn là bậc đó.
static func next_title(series: Catalog.Achievement, state: IslandState) -> Catalog.Milestone:
	for step: Catalog.Milestone in series.steps:
		if not state.account.titles_owned.has(step.id):
			return step
	return null


## Tên danh hiệu của một bậc, rỗng nếu không có bậc này.
static func title_of(id: String) -> String:
	for series: Catalog.Achievement in Catalog.p1().achievements:
		for i: int in series.steps.size():
			if series.steps[i].id == id:
				return "%s %d" % [I18n.t("ui.godot.ach." + series.event), i + 1]
	return ""


## Danh hiệu vừa có mà người chơi chưa mở trang Danh hiệu để xem (H03).
static func new_titles(state: IslandState) -> PackedStringArray:
	return SeenItems.unseen(TITLES, state, titles(state)) if state.achievements_enabled else PackedStringArray()


## Danh hiệu đã có, bậc cao đứng trước trong mỗi chuỗi.
static func titles(state: IslandState) -> PackedStringArray:
	var out: PackedStringArray = []
	for series: Catalog.Achievement in Catalog.p1().achievements:
		for i: int in range(series.steps.size() - 1, -1, -1):
			if state.account.titles_owned.has(series.steps[i].id):
				out.append(series.steps[i].id)
	return out

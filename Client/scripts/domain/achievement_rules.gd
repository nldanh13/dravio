class_name AchievementRules
extends RefCounted
## Tiến độ thành tựu (D01-Account-Detail §9). Chưa có lệnh nhận thưởng hay đeo danh hiệu, nên chỉ để xem.


static func progress(event: String, state: IslandState) -> int:
	var counted: int = state.quests.lifetime.get(event, 0)
	match event:
		"owned_species_discovered": return state.codex_species.size()
		"pve_first_wins": return maxi(state.pve.first_wins.size(), counted)
	return counted


## Số bậc đã đạt.
static func reached(series: Catalog.Achievement, state: IslandState) -> int:
	var value: int = progress(series.event, state)
	var count: int = 0
	for step: int in series.steps:
		if value >= step:
			count += 1
	return count

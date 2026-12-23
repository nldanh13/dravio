class_name CodexRules
extends RefCounted
## Bốn trạng thái của một loài trong Sách rồng. Loài chưa gặp không được lộ tên, hình hay nguyên tố.

enum Status { UNKNOWN, SEEN, OWNED_BEFORE, OWNED }


static func count_of(species_id: String, state: IslandState) -> int:
	var count: int = 0
	for list: Array[DragonState] in [state.dragons, state.preserved]:
		for dragon: DragonState in list:
			if dragon.species_id == species_id:
				count += 1
	return count


static func status(species_id: String, state: IslandState) -> Status:
	if count_of(species_id, state) > 0:
		return Status.OWNED
	if state.codex_species.has(species_id):
		return Status.OWNED_BEFORE
	return Status.SEEN if state.codex_seen.has(species_id) else Status.UNKNOWN


static func opened_count(state: IslandState) -> int:
	var count: int = 0
	for species: Catalog.Species in Catalog.p1().species_list:
		if status(species.id, state) >= Status.OWNED_BEFORE:
			count += 1
	return count


## Chỉ gợi ý nơi gặp khi màn PvE đó đã mở.
static func source_open(species: Catalog.Species, state: IslandState) -> bool:
	return state.account.hq_level >= species.source_hq and (species.source_previous.is_empty() or state.pve.first_wins.has(species.source_previous))

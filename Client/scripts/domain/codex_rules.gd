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


## Trang hình thái chỉ hiện khi đảo có tiến hóa, hoặc đã từng có hình nào.
static func has_forms(state: IslandState) -> bool:
	return state.evolution_enabled or forms_count(state) > 0


static func bearers(form: String, state: IslandState) -> Array[DragonState]:
	var out: Array[DragonState] = []
	for list: Array[DragonState] in [state.dragons, state.preserved]:
		out.append_array(list.filter(func(dragon: DragonState) -> bool: return dragon.form == form))
	return out


static func is_reached(form: String, state: IslandState) -> bool:
	return state.codex_forms.has(form) or not bearers(form, state).is_empty()


static func forms_count(state: IslandState) -> int:
	return Catalog.p1().evolutions.filter(func(node: Catalog.Evolution) -> bool: return is_reached(node.id, state)).size()


## Bậc hai và bậc ba chỉ vào sách khi máy chủ đã mở, hoặc khi đã từng đạt.
static func shown_forms(state: IslandState) -> Array[Catalog.Evolution]:
	return Catalog.p1().evolutions.filter(func(node: Catalog.Evolution) -> bool:
		return node.tier == 1 or EvolutionRules.is_open(node, state) or is_reached(node.id, state))

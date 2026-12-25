class_name Cocoons
extends RefCounted
## Giữ kén ánh sáng đúng trên những con rồng đang tiến hóa ngoài đảo.

var _dragons: Dictionary[String, DragonView]
var _cocoons: Dictionary[String, Cocoon] = {}
## Mở đảo ra thì kén đã ở sẵn, không hiện dần.
var _started: bool = false


func _init(dragons: Dictionary[String, DragonView]) -> void:
	_dragons = dragons


func refresh(state: IslandState) -> void:
	for id: String in _cocoons.keys():
		# Rồng rời đảo thì kén đã bị xóa cùng nó.
		if not is_instance_valid(_cocoons[id]) or _cocoons[id].is_queued_for_deletion():
			_cocoons.erase(id)
		elif state.dragon(id) == null or not state.dragon(id).evolving or not _dragons.has(id) or _cocoons[id].get_parent() != _dragons[id]:
			_cocoons[id].queue_free()
			_cocoons.erase(id)
	var now: int = Session.server_now()
	for dragon: DragonState in state.dragons:
		if not dragon.evolving or not _dragons.has(dragon.id):
			continue
		var view: DragonView = _dragons[dragon.id]
		if not _cocoons.has(dragon.id):
			_cocoons[dragon.id] = Cocoon.new(view.model(), dragon.element)
			view.add_child(_cocoons[dragon.id])
			if _started:
				_cocoons[dragon.id].appear()
		var running: EvolutionRules.Running = EvolutionRules.running_of(dragon, state)
		_cocoons[dragon.id].ready_to_open = running != null and running.end_at <= now
	_started = true


func over(id: String) -> Cocoon:
	return _cocoons.get(id)

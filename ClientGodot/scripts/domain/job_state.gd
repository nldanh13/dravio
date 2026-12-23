class_name JobState
extends RefCounted

enum Kind { BUILD, UPGRADE, INCUBATE, EVOLVE, BREED }

var id: String = ""
var kind: Kind = Kind.BUILD
var target_id: String = ""
var building_name: Text2 = Text2.new()
var target_level: int = 0
var egg_id: String = ""
var species_id: String = ""
var rarity: String = ""
var parent_ids: PackedStringArray = []
var start_at: int = 0
var end_at: int = 0
var cost: Dictionary[String, int] = {}


func is_construction() -> bool:
	return kind == Kind.BUILD or kind == Kind.UPGRADE


func seconds_left(now: int) -> int:
	return maxi(0, end_at - now)

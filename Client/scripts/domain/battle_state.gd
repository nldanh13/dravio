class_name BattleState
extends RefCounted
## Kết quả một trận PvE đã chốt ở máy chủ. Client chỉ phát lại, không tính lại.

class Portrait extends RefCounted:
	var species_id: String = ""
	var element: String = ""
	var name: Text2 = Text2.new()
	var age: DragonState.Age = DragonState.Age.BABY
	var slot: int = 0
	var traits: Dictionary[String, String] = {}

class DragonProgress extends RefCounted:
	var level_before: int = 0
	var level_after: int = 0
	var xp: int = 0

class Event extends RefCounted:
	var tick: int = 0
	var enemy_index: int = 0
	var enemy_actor_index: int = -1
	var skill_id: String = ""
	var actor: String = ""
	var target: String = ""
	var amount: int = 0
	var crit: bool = false
	var counter: bool = false
	var heal: bool = false
	var defeat: bool = false
	var cast: bool = false

var stage_id: String = ""
var win: bool = false
var first_win: bool = false
var seconds: int = 0
var rewards: Array[Reward] = []
var xp: int = 0
var team: PackedStringArray = []
var portraits: Dictionary[String, Portrait] = {}
var enemy_maxima: PackedInt32Array = []
var progress: Dictionary[String, DragonProgress] = {}
var events: Array[Event] = []
var enemy_id: String = ""
var enemy_hp_max: int = 0
var hp_max: Dictionary[String, int] = {}
var timeout: bool = false

class_name BattleRecord
extends RefCounted

const LIMIT: int = 10

var sequence: int = 0
var played_at: int = 0
var tactics: String = ""
var outcome: BattleState = null

class_name Reward
extends RefCounted

enum Kind { RESOURCE, ITEM, EGG }

var kind: Kind = Kind.RESOURCE
var id: String = ""
var qty: int = 0

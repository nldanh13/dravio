class_name TestCase
extends RefCounted

var checks: int = 0
var failures: PackedStringArray = []


func check(condition: bool, message: String) -> void:
	checks += 1
	if not condition:
		failures.append(message)


func equal(actual: Variant, expected: Variant, message: String = "") -> void:
	check(actual == expected, "%s expected <%s> got <%s>" % [message, expected, actual])

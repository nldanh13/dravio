class_name Rarity
extends RefCounted
## Bậc độ hiếm theo thứ tự của GameData.


static func index(id: String) -> int:
	return maxi(0, order().find(id))


static func at(tier: int) -> String:
	return str(order()[tier])


static func order() -> Array:
	return Catalog.p1().rules["rarities"]

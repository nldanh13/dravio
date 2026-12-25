extends TestCase
## Tâm trạng suy từ độ no và lần ăn gần nhất (IMP §9).


func test_hunger_comes_before_the_joy_of_a_meal() -> void:
	var dragon: DragonState = DragonState.new()
	dragon.satiety = MoodRules.HUNGRY - 1
	equal(HerdNeeds.wish(dragon, 1000), HerdNeeds.Wish.FOOD, "one bite is not enough")
	dragon.satiety = MoodRules.HUNGRY
	equal(HerdNeeds.wish(dragon, 1000), HerdNeeds.Wish.PLAY, "just fed")
	equal(HerdNeeds.wish(dragon, HerdNeeds.HAPPY_FOR), HerdNeeds.Wish.NONE, "the joy fades")
	equal(HerdNeeds.wish(dragon, -1), HerdNeeds.Wish.NONE, "nobody saw it eat")

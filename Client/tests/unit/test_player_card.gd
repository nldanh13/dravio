extends TestCase
## Thẻ công khai không được lộ tài nguyên, rồng hay mã người chơi (S26 §4).


func test_the_public_card_hides_private_facts() -> void:
	var state: IslandState = IslandState.new()
	state.account = AccountState.new()
	state.account.uid = "SECRET-UID-1234"
	state.account.leader_name = "Mây"
	state.account.leader_level = 7
	state.account.hq_level = 5
	state.balances["gold"] = 987654
	var card: Control = PlayerCard.draw(state)
	var text: String = ""
	for node: Node in card.find_children("*", "Label", true, false):
		text += (node as Label).text + "\n"
	check(text.contains("Mây"), "the name is shown")
	check(text.contains("7"), "the level is shown")
	check(not text.contains("SECRET"), "no player ID")
	check(not text.contains(I18n.number(987654)), "no resources")
	card.free()


func test_the_title_follows_the_level() -> void:
	var state: IslandState = IslandState.new()
	state.account = AccountState.new()
	state.account.leader_level = 3
	equal(PlayerCard.level_title(state), I18n.t("ui.hud.level", {"n": "3"}))

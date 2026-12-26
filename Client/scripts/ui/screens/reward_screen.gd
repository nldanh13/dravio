class_name RewardScreen
extends SmallWindow
## Bảng mừng khi nhận trứng Sử thi trở lên (S62). Tham số `rewards` là mọi thứ vừa nhận, `egg` là quả trứng hiếm nhất.
## Đồ đã ở trong kho từ lúc biên nhận về, nút chỉ đóng bảng.

const EGG: float = 190.0


func _init() -> void:
	super("ui.reward.title")


func _draw_body(body: VBoxContainer, _state: IslandState) -> void:
	var egg: EggState = args["egg"]
	var spot: CenterContainer = CenterContainer.new()
	spot.custom_minimum_size.y = EGG
	var glow: TextureRect = HatchReveal._make_glow(EGG * 1.7, RarityGlow.LIGHT.get(egg.rarity, Palette.HONEY))
	var shell: Control = UiKit.egg(egg.species_id, EGG)
	spot.add_child(shell)
	shell.add_child(glow)
	glow.show_behind_parent = true
	glow.position = Vector2.ONE * EGG * -0.35
	body.add_child(spot)
	Juice.wobble(shell)
	body.add_child(UiKit.label(HatchScreen.egg_name(egg.species_id), "HeadingLabel", HORIZONTAL_ALIGNMENT_CENTER))
	var tier: HBoxContainer = UiKit.row()
	tier.alignment = BoxContainer.ALIGNMENT_CENTER
	tier.add_child(UiKit.rarity(egg.rarity))
	body.add_child(tier)
	var others: Array[Reward] = []
	for reward: Reward in args["rewards"] as Array[Reward]:
		if reward.kind != Reward.Kind.EGG or reward.id != egg.species_id:
			others.append(reward)
	if not others.is_empty():
		body.add_child(UiKit.reward_flow(others))
	body.add_child(UiKit.button(I18n.t("ui.btn.claim"), Router.back, "PrimaryButton"))

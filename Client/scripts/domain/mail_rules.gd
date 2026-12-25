class_name MailRules
extends RefCounted

const CLAIM: String = "UI_mail_claim"
const CLAIM_ALL: String = "UI_mail_claim_all"
## Xóa các thư đã nhận quà; thư còn quà không bao giờ bị xóa.
const TIDY: String = "mail.delete_read"
## Còn từng này ngày trở xuống thì nhắc (S51 §3).
const SOON_DAYS: int = 3
const TABS: Array[String] = ["reward", "notice"]


static func expired(mail: MailState, now: int) -> bool:
	return mail.expires_at >= 0 and mail.expires_at <= now


## Thư nhận được ngay bằng Nhận tất cả.
static func safe(mail: MailState, now: int) -> bool:
	return mail.claimable(now) and not mail.needs_choice


## Thư của một tab: chưa nhận trước, mới trước.
static func visible(tab: String, state: IslandState, now: int) -> Array[MailState]:
	var out: Array[MailState] = []
	for mail: MailState in state.mail:
		if mail.kind == tab and not expired(mail, now):
			out.append(mail)
	out.sort_custom(func(a: MailState, b: MailState) -> bool:
		if (a.claimed_at >= 0) != (b.claimed_at >= 0):
			return a.claimed_at < 0
		return a.created_at > b.created_at if a.created_at != b.created_at else a.id < b.id)
	return out


## Số thư còn quà, cho huy hiệu ở HUD.
static func unclaimed_count(state: IslandState, now: int) -> int:
	var count: int = 0
	for mail: MailState in state.mail:
		if not mail.rewards.is_empty() and mail.claimed_at < 0 and not expired(mail, now):
			count += 1
	return count


## Con số trên tab: thư còn quà ở tab Phần thưởng, thư mới tới ở tab khác.
static func tab_count(tab: String, state: IslandState, now: int, fresh: Dictionary[String, bool]) -> int:
	if tab == "reward":
		return unclaimed_count(state, now)
	return visible(tab, state, now).filter(func(mail: MailState) -> bool: return fresh.has(mail.id)).size()


## Quả trứng mới nhất của loài này đang chờ trong thư vì kho đã đầy.
static func egg_waits(state: IslandState, species: String) -> bool:
	var mailed: int = -1
	for mail: MailState in state.mail:
		if mail.claimed_at < 0 and not mail.waiting_reason.is_empty() and mail.rewards.any(func(reward: Reward) -> bool: return reward.kind == Reward.Kind.EGG and reward.id == species):
			mailed = maxi(mailed, mail.created_at)
	for egg: EggState in state.eggs:
		if egg.species_id == species and egg.received_at >= mailed:
			return false
	return mailed >= 0


static func days_left(mail: MailState, now: int) -> int:
	return maxi(1, ceili((mail.expires_at - now) / 86400.0))


static func claimed_count(state: IslandState) -> int:
	return state.mail.filter(func(mail: MailState) -> bool: return mail.claimed_at >= 0).size()


static func claim_all_payload(mails: Array[MailState]) -> String:
	var ids: PackedStringArray = []
	for mail: MailState in mails:
		ids.append(mail.id)
	return "entitlement_ids=" + ",".join(ids)

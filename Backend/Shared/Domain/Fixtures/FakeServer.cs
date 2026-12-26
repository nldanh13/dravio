using System;
using System.Collections.Generic;
using System.Linq;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Fixtures
{
    /// <summary>Biên nhận giả của một lệnh ghi. Chỉ biên nhận mới được đổi số dư (H01 quy tắc vàng 2).</summary>
    public sealed class FakeReceipt
    {
        public string RequestId;
        internal (string endpoint, string target, string payload)? DemoCommand;
        public bool Accepted;
        public string ErrorCode;
        public readonly Dictionary<string, long> BalanceDelta = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly Dictionary<string, int> SatietyAfter = new Dictionary<string, int>(StringComparer.Ordinal);
        public int BuildingsCollected;
        /// <summary>Thời điểm máy chủ chốt đệm (server_timestamp) cho các công trình đã thu.</summary>
        public long SettledAt;
        /// <summary>building_id → số milli đã trừ khỏi đệm khi thu.</summary>
        public readonly Dictionary<string, long> CollectedMilli = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Tài nguyên của lần thu (khi thu một công trình), cho toast "+{n} {res}".</summary>
        public string CollectedResource;
        public long CollectedAmount;
        /// <summary>Việc nâng cấp/xây máy chủ vừa tạo.</summary>
        public JobState StartedJob;
        /// <summary>Công trình mới (cấp 0, đang xây) khi lệnh là building.create.</summary>
        public BuildingState NewBuilding;
        /// <summary>Công trình gỡ khỏi đảo (hủy xây mới).</summary>
        public string RemovedBuilding;
        /// <summary>Khóa quyền lợi nhiệm vụ vừa nhận và phần thưởng (quest.claim).</summary>
        public string QuestClaimKey;
        public QuestReward[] QuestRewards;
        public readonly Dictionary<string, long> ItemDelta = new Dictionary<string, long>(StringComparer.Ordinal);
        public long LeaderXp;
        /// <summary>Trứng vừa vào kho (thưởng nhiệm vụ/thư/PvE).</summary>
        public readonly List<EggState> NewEggs = new List<EggState>();
        /// <summary>egg.hatch_start: trứng rời kho vào ô ấp.</summary>
        public string EggConsumed;
        /// <summary>egg.hatch_claim: việc ấp đã nhận, rồng mới, đích (khu bảo tồn khi đàn hoạt động đầy), lần đầu trong Codex.</summary>
        public string ClaimedJobId;
        public DragonState NewDragon;
        public bool HatchPreserved;
        /// <summary>
        /// battle.resolve chưa xong (BATTLE_TX_V1): không phải kết quả cuối, chỉ battle_id + retry_after_ms; client gửi lại
        /// đúng request_id sau retry_after_ms. Không có số dư, thưởng hay nhật ký.
        /// </summary>
        public bool Pending;
        public long RetryAfterMs;
        public string BattleId;
        /// <summary>session.takeover: epoch mới.</summary>
        public long SessionEpoch;
        /// <summary>dragon.roster_move: rồng chuyển, đích (active | preserved) và rồng đổi chỗ (nếu có).</summary>
        public string RosterDragon, RosterDestination, RosterSwapDragon;
        public bool CodexFirst;
        /// <summary>breed.start: bố mẹ bận tới khi xong và nghỉ tới BreedReadyAt.</summary>
        public string[] BreedParents;
        public readonly Dictionary<string, long> BreedReadyAt = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>skill.learn / skill.equip / skill.upgrade: rồng, kỹ năng vừa học, danh sách ô mới, kỹ năng vừa nâng và cấp mới.</summary>
        public string SkillDragonId, SkillLearned, SkillUpgraded;
        public string[] SkillSlots;
        public int SkillLevel;
        /// <summary>Sự kiện tiến độ nhiệm vụ của lệnh (progress_event_id → lượng), cộng vào mọi bộ đếm.</summary>
        /// <summary>Thư vừa nhận (mail.claim / mail.claim_all) và số thư bỏ qua vì cần mở riêng.</summary>
        /// <summary>job_id → giờ xong mới sau khi dùng tăng tốc (item.use).</summary>
        public readonly Dictionary<string, long> JobEndAt = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Mã phiếu báo lỗi (support.report).</summary>
        public string TicketId;
        public readonly List<string> MailClaimed = new List<string>();
        public int MailSkipped;
        public readonly Dictionary<string, long> ProgressDelta = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>Kết quả trận (battle.resolve) và đội/chiến thuật được lưu làm "đội lần trước".</summary>
        public BattleOutcome Battle;
        public string Tactics;
        public readonly Dictionary<string, long> DragonXp = new Dictionary<string, long>(StringComparer.Ordinal);
        /// <summary>gear.equip/unequip/preset_apply: gear_id → rồng mặc mới ("" = về túi); bộ vừa áp dụng.</summary>
        public readonly Dictionary<string, string> GearOwner = new Dictionary<string, string>(StringComparer.Ordinal);
        public string GearPresetDragon;
        public int GearPresetIndex;
        public string[] GearPresetIds;
        /// <summary>gear.enhance: món, thành công hay trượt, cấp và số lần trượt sau lệnh.</summary>
        public string GearEnhanced;
        public bool GearEnhanceOk;
        public int GearLevel, GearFails;
        /// <summary>craft.commit: công thức, số lần, trang bị mới tạo (mỗi lần một món).</summary>
        public string CraftRecipe;
        public int CraftQty;
        public readonly List<GearState> NewGear = new List<GearState>();
        /// <summary>account.link: nhà cung cấp và email vừa gắn vào UID hiện tại.</summary>
        public string LinkedProvider, LinkedEmail;
        public string LeaderCreatedName, LeaderCreatedModel;
        /// <summary>Cờ hướng dẫn máy chủ ghi kèm biên nhận của chính hành động (H06 §4).</summary>
        public string TutorialEvent;
        public bool TutorialCompleted, TutorialBushCleared;
        public string LevelUpDragon;
        /// <summary>Cờ Hành trình đầu tiên đạt trong lệnh này (thưởng đã cộng vào BalanceDelta).</summary>
        public readonly List<string> JourneyEvents = new List<string>();
        public int BuildersOwnedSet;
        public int LevelUpTo;
        /// <summary>Set by a formation trial only.</summary>
        public int TrialRuns, TrialWins;
    }

    /// <summary>Việc xây/nâng máy chủ vừa chốt xong (delta), để UI báo toast.</summary>
    public sealed class FakeCompletion
    {
        /// <summary>true: việc lai vừa xong (trứng vào kho); false: xây/nâng.</summary>
        public bool Breed;
        public bool Biology, JourneyChanged;
        public string BuildingId;
        public Text2 BuildingName;
        public int Level;
    }

    /// <summary>
    /// Máy chủ giả cho khung UI: tính biên nhận từ trạng thái hiện tại. Không phải luật thật;
    /// khi có Network thì CommandBus gửi lệnh tới API và nhận biên nhận thật.
    /// </summary>
    public sealed class FakeServer : IDemoCommandTransport
    {
        public void Dispose() { }
        void IDemoCommandTransport.ApplyReceipt(IslandState state, FakeReceipt receipt) => Apply(state, receipt);
        readonly IslandState _s;
        readonly P1Rules _rules;
        readonly Func<long> _now;
        readonly Func<int, int> _breedDraw;
        internal uint? ReplaySeed { get; set; }
        internal uint LastBattleSeed { get; private set; }
        readonly Dictionary<string, FakeReceipt> _byRequest = new Dictionary<string, FakeReceipt>(StringComparer.Ordinal);
        /// <summary>Số lần trả pending trước khi có kết quả trận (giả lease worker); 0 = trả ngay.</summary>
        public int BattlePendingPolls;
        public long BattleRetryAfterMs = 1000;
        readonly Dictionary<string, int> _battlePolls = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>Trận đang pending (một trận active mỗi UID); xóa khi trả kết quả cuối.</summary>
        string _activeBattle;
        (string endpoint, string target, string payload) _pendingBattle;

        /// <param name="now">Giờ máy chủ (giây unix); mặc định giờ máy.</param>
        /// <param name="breedDraw">Server-side uniform draw below an exclusive bound. Null only for deterministic fixtures.</param>
        public FakeServer(IslandState state, P1Rules rules, Func<long> now = null, Func<int, int> breedDraw = null, uint? replaySeed = null)
        {
            _s = state;
            _rules = rules;
            _now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            _breedDraw = breedDraw;
            ReplaySeed = replaySeed;
        }

        /// <summary>Gửi lại cùng request_id trả cùng biên nhận, không cộng lần hai.</summary>
        /// <param name="payload">Tham số thêm dạng <c>k=v&amp;k2=v2</c> (ví dụ def_id, x, y, rotation của lệnh xây).</param>
        public FakeReceipt Resolve(string requestId, string endpoint, string targetId, string payload = null)
        {
            var identity = (endpoint, targetId, payload);
            if (_activeBattle == requestId && _activeBattle != null && _pendingBattle != identity)
                return new FakeReceipt { RequestId = requestId, ErrorCode = "REQUEST_CONFLICT" };
            if (_byRequest.TryGetValue(requestId, out var done))
            {
                if (done.DemoCommand != identity)
                    return new FakeReceipt { RequestId = requestId, ErrorCode = "REQUEST_CONFLICT" };
                return done;
            }
            long timestamp = _now();
            QuestLeftovers.Roll(_s, _rules.Quests, timestamp);
            DemoGrowth.Advance(_s, timestamp);
            if (endpoint == PvePresenter.ResolveEndpoint)
            {
                // Một trận active mỗi UID: trận khác chưa có kết quả thì từ chối tạm thời, không ghi biên nhận cuối.
                if (_activeBattle != null && _activeBattle != requestId)
                    return new FakeReceipt { RequestId = requestId, Accepted = false, ErrorCode = "BATTLE_BUSY" };
                _battlePolls.TryGetValue(requestId, out int polls);
                _activeBattle = null;
                if (polls < BattlePendingPolls)
                {
                    _activeBattle = requestId;
                    _pendingBattle = identity;
                    _battlePolls[requestId] = polls + 1;
                    return new FakeReceipt
                    {
                        RequestId = requestId, Accepted = true, Pending = true, RetryAfterMs = BattleRetryAfterMs,
                        BattleId = "BTL_" + requestId.Substring(0, Math.Min(8, requestId.Length)),
                    };
                }
            }
            var r = new FakeReceipt { RequestId = requestId, Accepted = true };
            switch (endpoint)
            {
                case DragonPresenter.VisitEndpoint:
                    r.SettledAt = _now();
                    if (!_s.Account.TutorialDone || string.IsNullOrEmpty(targetId) || _s.AnyDragon(targetId) == null)
                    { r.Accepted = false; r.ErrorCode = "NOT_OWNED"; }
                    else if (!_s.Quests.Daily.ContainsKey(DragonPresenter.VisitEndpoint))
                        Progress(r, DragonPresenter.VisitEndpoint, 1);
                    break;
                case JourneyPresenter.Road:
                case JourneyPresenter.Tree:
                {
                    string error = StarterPath(r, endpoint, targetId, payload);
                    if (error != null) { r.Accepted = false; r.ErrorCode = error; }
                    break;
                }
                case "UI_dragon_profile_feed":
                {
                    var d = _s.Dragon(targetId);
                    string err = d == null ? "NOT_OWNED" :
                        payload != null && payload.StartsWith(DragonPresenter.NourishKey, StringComparison.Ordinal)
                            ? Nourish(r, d, payload.Substring(DragonPresenter.NourishKey.Length)) :
                        DemoGrowth.IsTracked(d) && payload != null && payload != DragonPresenter.GrowthFeedQuote(d, _rules)
                            ? "PREVIEW_EXPIRED" : FeedOne(r, d);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case DragonPresenter.RosterMoveEndpoint:
                {
                    string err = RosterMove(r, targetId, Arg(payload, "destination"), Arg(payload, "swap_dragon_id"), Arg(payload, "expected_revision"));
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case "session.takeover":
                {
                    // Xác nhận tường minh + epoch cũ đúng thì tăng epoch; lệnh của phiên cũ sau đó bị từ chối.
                    if (Arg(payload, "confirm") != "true") { r.Accepted = false; r.ErrorCode = "REQUEST_CONFLICT"; break; }
                    if (Arg(payload, "expected_previous_epoch") != _s.SessionEpoch.ToString()) { r.Accepted = false; r.ErrorCode = "SESSION_REPLACED"; break; }
                    r.SessionEpoch = _s.SessionEpoch + 1;
                    r.SettledAt = _now();
                    break;
                }
                case "UI_island_feed_all":
                    // Kết quả theo từng mục: rồng không đủ thức ăn thì bỏ qua, không hủy cả lệnh.
                    foreach (var d in _s.Dragons)
                        if (d.Satiety < _rules.HungerNormalMin) FeedOne(r, d);
                    break;
                case "UI_island_harvest_all":
                    // Kết quả theo từng công trình; công trình đệm rỗng thì bỏ qua.
                    r.SettledAt = _now();
                    foreach (var b in _s.Buildings)
                        if (Collect(r, b) && b.TypeId == TutorialPresenter.FarmType) Journey("farm_second_collect", r);
                    if (r.BuildingsCollected > 0) Progress(r, "collect_any", 1);
                    break;
                case SettingsPresenter.ReportEndpoint:
                {
                    // support.report: mô tả ≥ 10 ký tự; nhật ký đính kèm tùy chọn. Không đổi tài sản.
                    string text = Uri.UnescapeDataString(Arg(payload, "description") ?? "");
                    if (text.Trim().Length < SettingsPresenter.ReportMinChars) { r.Accepted = false; r.ErrorCode = "INVALID_QUANTITY"; }
                    else r.TicketId = "T-" + (requestId.Length >= 6 ? requestId.Substring(0, 6).ToUpperInvariant() : requestId);
                    break;
                }
                case BagPresenter.UseEndpoint:
                {
                    string err = UseItem(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case MailPresenter.ClaimEndpoint:
                {
                    r.SettledAt = _now();
                    var m = _s.MailById(targetId);
                    string err = m == null || !m.HasRewards ? "NOT_OWNED"
                        : m.ClaimedAt != null ? "ALREADY_CLAIMED"
                        : m.WaitingReason != null || MailPresenter.Expired(m, r.SettledAt) ? "FEATURE_LOCKED" : null;
                    if (err == null) ClaimMail(r, m);
                    else { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case MailPresenter.ClaimAllEndpoint:
                    // Theo từng thư: chỉ thư an toàn; thư chờ chỗ/cần chọn/đã nhận bỏ qua, không hủy cả lệnh.
                    r.SettledAt = _now();
                    foreach (var id in (Arg(payload, "entitlement_ids") ?? "").Split(','))
                    {
                        var m = _s.MailById(id);
                        if (m == null || r.MailClaimed.Contains(id)) continue;
                        if (MailPresenter.SafeToClaim(m, r.SettledAt)) ClaimMail(r, m);
                        else if (m.ClaimedAt == null) r.MailSkipped++;
                    }
                    break;
                case QuestCatalog.ClaimEndpoint:
                {
                    string err = ClaimQuest(r, targetId, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case LeaderCreatePresenter.Endpoint:
                {
                    // leader.create (vertical-slice-wire-v1): kiểm lại tên; máy chủ thật còn lọc từ cấm và khóa một lần (uid:TUT_003).
                    string name = LeaderCreatePresenter.Normalize(Arg(payload, "name"));
                    string template = Arg(payload, "template");
                    string err = !string.IsNullOrEmpty(_s.Account.LeaderName) ? "ALREADY_CLAIMED"
                        : System.Array.IndexOf(LeaderCreatePresenter.Templates, template) < 0 ? "REQ_MISSING"
                        : LeaderCreatePresenter.Validate(name) != null ? "NAME_REJECTED" : null;
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; break; }
                    r.LeaderCreatedName = name;
                    r.LeaderCreatedModel = template;
                    TutorialFlag(r, LeaderCreatePresenter.Endpoint);
                    break;
                }
                case AccountPresenter.LinkEndpoint:
                {
                    // account.link: bản giả coi tài khoản đích chưa có dữ liệu (không có xung đột).
                    string provider = Arg(payload, "provider");
                    string err = _s.Account.LinkedProvider != null ? "NOT_READY"
                        : System.Array.IndexOf(AccountPresenter.Providers, provider) < 0 || Arg(payload, "proof") != AccountPresenter.FakeProof ? "FEATURE_LOCKED" : null;
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; break; }
                    r.LinkedProvider = provider;
                    r.LinkedEmail = provider == "google" ? "nguoichoi@gmail.com" : "nguoichoi@example.com";
                    break;
                }
                case StoryCatalog.ClaimEndpoint:
                {
                    // story.claim: một lần theo id; tính cả việc đã làm trước. Không cần hộp xác nhận (S27 §5).
                    var q = _rules.Story.Get(Arg(payload, "story_quest_id") ?? targetId);
                    string err = q == null ? "NOT_OWNED"
                        : _s.Quests.Claimed.ContainsKey(q.Id) ? "ALREADY_CLAIMED"
                        : StoryPresenter.State(_s, q) != QuestRowState.Claimable ? "NOT_READY" : null;
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; break; }
                    r.SettledAt = _now();
                    r.QuestClaimKey = q.Id;
                    r.QuestRewards = q.Rewards;
                    Grant(r, q.Rewards, "story");
                    break;
                }
                case PvePresenter.ResolveEndpoint:
                {
                    string err = ResolveBattle(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case PvePresenter.TrialEndpoint:
                {
                    string err = TryFormation(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case SkillsPresenter.LearnEndpoint:
                case SkillsPresenter.TeachEndpoint:
                case SkillsPresenter.EquipEndpoint:
                case SkillsPresenter.UpgradeEndpoint:
                {
                    string err = SkillAction(r, endpoint, targetId, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case GearPresenter.EquipEndpoint:
                case GearPresenter.UnequipEndpoint:
                case GearPresenter.PresetEndpoint:
                case GearPresenter.EnhanceEndpoint:
                {
                    string err = GearAction(r, endpoint, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case CraftPresenter.ConfirmEndpoint:
                {
                    string err = Craft(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case BreedPresenter.ConfirmEndpoint:
                {
                    string err = StartBreed(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case HatchPresenter.StartEndpoint:
                {
                    string err = StartHatch(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case HatchPresenter.ClaimEndpoint:
                {
                    string err = ClaimHatch(r, Arg(payload, "job_id") ?? targetId);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case BuildingPresenter.CollectEndpoint:
                {
                    r.SettledAt = _now();
                    var b = _s.Building(targetId);
                    string err = b == null ? "NOT_OWNED" : !BuildingPresenter.IsProducer(b) ? "NOT_PRODUCER" : null;
                    if (err == null && Collect(r, b))
                    {
                        if (b.Id == TutorialPresenter.FarmId) TutorialFlag(r, BuildingPresenter.CollectEndpoint);
                        if (b.TypeId == TutorialPresenter.FarmType) Journey("farm_second_collect", r);
                        Progress(r, "collect_any", 1);
                        r.CollectedResource = _rules.Buildings.Get(b.TypeId)?.Produces;
                        r.CollectedAmount = r.CollectedMilli[b.Id] / 1000;
                    }
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case CatalogPresenter.BuildEndpoint:
                {
                    string err = Build(r, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case BuildingPresenter.CancelEndpoint:
                {
                    // building.cancel_job (job_id, preview_id): hoàn 50% làm tròn xuống (D04-Detail §3.4); xây mới thì gỡ chỗ.
                    var j = _s.Jobs.Find(x => x.Id == Arg(payload, "job_id") && (x.Kind == JobKind.Build || x.Kind == JobKind.Upgrade));
                    long now = _now();
                    string err = j == null ? "NOT_OWNED" : j.EndAt <= now ? "JOB_FINISHED" : Arg(payload, "preview_id") == null ? "PREVIEW_EXPIRED" : null;
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; break; }
                    r.SettledAt = now;
                    foreach (var (res, amount) in BuildingPresenter.Refund(_s, j, _rules.Buildings))
                        r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) + amount;
                    _s.History.Refund(now, j.Kind == JobKind.Build ? EconomyHistory.Build : EconomyHistory.Upgrade, _s.Building(j.TargetId).TypeId, j.TargetLevel, r.BalanceDelta.Select(d => (d.Key, d.Value)));
                    r.ClaimedJobId = j.Id;
                    if (j.Kind == JobKind.Build) r.RemovedBuilding = j.TargetId;
                    break;
                }
                case BuildingPresenter.UpgradeEndpoint:
                {
                    string err = Upgrade(r, _s.Building(targetId));
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                case "intro.complete_or_skip":
                case "tutorial.find_egg":
                case "tutorial.place_egg":
                case "tutorial.hatch_complete":
                case "tutorial.dragon_seen":
                case "tutorial.build_farm":
                case "tutorial.feed":
                case "tutorial.complete":
                {
                    string err = Tutorial(r, endpoint, payload);
                    if (err != null) { r.Accepted = false; r.ErrorCode = err; }
                    break;
                }
                default:
                    r.Accepted = false;
                    r.ErrorCode = "FEATURE_LOCKED";
                    break;
            }
            r.DemoCommand = identity;
            _byRequest[requestId] = r;
            return r;
        }

        bool Collect(FakeReceipt r, BuildingState b)
        {
            long amount = BuildingPresenter.BufferNow(b, r.SettledAt);
            if (amount < 1) return false;
            string res = _rules.Buildings.Get(b.TypeId)?.Produces;
            if (res == null) return false;
            r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) + amount;
            r.CollectedMilli[b.Id] = amount * 1000;
            r.BuildingsCollected++;
            Progress(r, "collect_" + res, amount);
            return true;
        }

        /// <summary>Kiểm theo server_preconditions của UI_building_upgrade; trả mã lỗi hoặc null.</summary>
        string Upgrade(FakeReceipt r, BuildingState b)
        {
            if (b == null) return "NOT_OWNED";
            if (b.TypeId == BuildingCatalog.Hq && _s.Core.TendEndsAt != 0) return "BUSY";
            var next = BuildingPresenter.NextLevel(b, _rules.Buildings);
            if (next == null || _s.BuildJobOn(b.Id) != null) return "LEVEL_INVALID";
            if (_s.Builds.Has(b.Id)) return "BUSY"; // its next step is already paid for and waiting
            if (_s.Account.HqLevel < next.MinHq) return "HQ_LOCKED";
            if (BuildingPresenter.FreeBuilders(_s) < 1) return "NO_BUILDER";
            foreach (var (res, amount) in next.CostEachStep)
                if (_s.Balance(res) < amount) return "INSUFFICIENT";
            foreach (var (res, amount) in next.CostEachStep)
                r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) - amount;
            long now = _now();
            r.StartedJob = new JobState
            {
                Id = "JOB_F" + r.RequestId,
                Kind = JobKind.Upgrade,
                TargetId = b.Id,
                BuildingName = _rules.Buildings.Get(b.TypeId).Name,
                TargetLevel = b.Level + 1,
                StartAt = now,
                EndAt = now + _s.Research.BuildSeconds(next.SecondsEachStep),
                Cost = System.Linq.Enumerable.ToArray(next.CostEachStep),
            };
            return null;
        }

        /// <summary>Loại, cấp Nhà chính, số lượng và chỗ đất của một công trình mới; dùng chung cho xây ngay và xếp hàng.</summary>
        internal static string CheckSite(IslandState s, BuildingCatalog cat, string payload, out BuildingDef d, out int x, out int y, out int rot)
        {
            d = null;
            x = y = rot = 0;
            var args = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in (payload ?? "").Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0) args[pair.Substring(0, eq)] = pair.Substring(eq + 1);
            }
            if (!args.TryGetValue("type", out var type)) return "LEVEL_INVALID";
            d = cat.Get(type);
            if (d == null || d.Prebuilt || type == ResearchCatalog.AcademyType && !s.Research.Enabled) return "FEATURE_LOCKED";
            if (!args.TryGetValue("x", out var xs) || !int.TryParse(xs, out x) ||
                !args.TryGetValue("y", out var ys) || !int.TryParse(ys, out y) ||
                x > s.Land.Max - d.Footprint || y > s.Land.Max - d.Footprint)
                return "CELL_OCCUPIED";
            if (!int.TryParse(args.TryGetValue("rot", out var rs) ? rs : "0", out rot) ||
                rot < 0 || rot > 270 || rot % 90 != 0) return "TARGET_INVALID";
            int hq = s.Account.HqLevel;
            if (hq < d.UnlockHq) return "HQ_LOCKED";
            if (CatalogPresenter.Count(s, type) >= BuildingCatalog.MaxAt(d, hq))
                return d.SecondInstanceHq > hq ? "HQ_LOCKED" : "FEATURE_LOCKED";
            return CatalogPresenter.PlaceBlock(s, cat, d.Footprint, x, y, WingsToLight.Core.Text.Lang.Vi) != null ? "CELL_OCCUPIED" : null;
        }

        /// <summary>Kiểm theo server_preconditions của UI_building_build; trả mã lỗi hoặc null.</summary>
        string Build(FakeReceipt r, string payload)
        {
            string error = CheckSite(_s, _rules.Buildings, payload, out var d, out int x, out int y, out int rot);
            if (error != null) return error;
            if (BuildingPresenter.FreeBuilders(_s) < 1) return "NO_BUILDER";
            var cost = CatalogPresenter.NextCost(_s, d);
            foreach (var (res, amount) in cost)
                if (_s.Balance(res) < amount) return "INSUFFICIENT";
            foreach (var (res, amount) in cost)
                r.BalanceDelta[res] = (r.BalanceDelta.TryGetValue(res, out var v) ? v : 0) - amount;
            long now = _now();
            // Request IDs survive a server restart. A per-process counter could
            // otherwise point a new job at an existing mine or hatch slot.
            string id = "B_NEW" + r.RequestId;
            r.NewBuilding = new BuildingState
            {
                Id = id, TypeId = d.TypeId, Level = 0, X = x, Y = y, Rotation = rot, LastSettledAt = now,
            };
            r.StartedJob = new JobState
            {
                Id = "JOB_F" + r.RequestId,
                Kind = JobKind.Build,
                TargetId = id,
                BuildingName = d.Name,
                TargetLevel = 1,
                StartAt = now,
                EndAt = now + _s.Research.BuildSeconds(d.Level(1)?.SecondsEachStep ?? 0),
                Cost = System.Linq.Enumerable.ToArray(cost),
            };
            return null;
        }

        /// <summary>Kết quả dùng chung khi không có việc nào xong (gọi mỗi giây): người nhận chỉ đọc.</summary>
        static readonly List<FakeCompletion> NothingDone = new List<FakeCompletion>(0);

        /// <summary>
        /// Giả lập delta máy chủ: việc xây/nâng đến end_at thì chốt bậc, lên cấp khi đủ bậc, đổi sản lượng và
        /// sức chứa theo cấp mới. Đệm được chốt theo sản lượng cũ tới lúc xong. Trả về các việc vừa xong.
        /// </summary>
        public List<FakeCompletion> AdvanceTo(long now)
        {
            List<FakeCompletion> done = null;
            QuestLeftovers.Roll(_s, _rules.Quests, now);
            Festivals.Roll(_s, now);
            if (_s.Account.TutorialDone)
            {
                var flags = _s.Account.TutorialFlags;
                // TUT_008 was built jointly with DRG_001. Backfill old saves using its committed flag.
                if (flags.Contains("farm_1_built") && flags.Contains("dragon_1_id") &&
                    !flags.Contains("dragon_support_assigned") && _s.Building(TutorialPresenter.FarmId)?.TypeId == TutorialPresenter.FarmType)
                {
                    var award = new FakeReceipt { Accepted = true, RequestId = "TUT_021", SettledAt = now };
                    Journey("dragon_support_assigned", award);
                    Apply(_s, award);
                    (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { JourneyChanged = true });
                }
                if (flags.Contains(JourneyPresenter.Paved) && !flags.Contains("road_and_obstacle") &&
                    _s.Quests.Lifetime.TryGetValue(JourneyPresenter.Clearing, out long due) && now >= due)
                {
                    _s.Quests.Lifetime.Remove(JourneyPresenter.Clearing);
                    flags.Add("fallen_tree_cleared");
                    _s.Balances["wood"] = _s.Balance("wood") + 100; // OBS_002, in addition to TUT_018
                    Journey("road_and_obstacle", null);
                    (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { JourneyChanged = true });
                }
            }
            if (DemoGrowth.Advance(_s, now)) (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { Biology = true });
            for (int i = _s.Jobs.Count - 1; i >= 0; i--)
            {
                var j = _s.Jobs[i];
                if (j.Kind == JobKind.Breed && j.EndAt <= now)
                {
                    // Lai xong: trứng (chưa lộ loài) vào ô đã giữ, bố mẹ hết bận, tiến độ breed_eggs.
                    _s.Jobs.RemoveAt(i);
                    _s.Eggs.Add(new EggState
                    {
                        Id = j.EggId ?? "EGG_" + j.Id, Rarity = j.Rarity, Source = "breed", ReceivedAt = j.EndAt,
                        ParentIds = (string[])j.ParentIds?.Clone(), Inheritance = j.Inheritance,
                    });
                    foreach (var pid in j.ParentIds ?? new string[0])
                    {
                        var pd = _s.AnyDragon(pid);
                        if (pd?.Task?.Kind == "breed" && pd.Task.EndAt == j.EndAt) pd.Task = null;
                    }
                    RecordCompletion("breed_eggs", j.EndAt);
                    (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { Breed = true, BuildingName = j.BuildingName });
                    continue;
                }
                if ((j.Kind != JobKind.Upgrade && j.Kind != JobKind.Build) || j.EndAt > now) continue;
                var b = j.TargetId != null ? _s.Building(j.TargetId) : null;
                _s.Jobs.RemoveAt(i);
                if (b == null) continue;
                var next = BuildingPresenter.NextLevel(b, _rules.Buildings);
                if (next == null) continue;
                Settle(b, j.EndAt);
                b.Step++;
                // Mỗi bậc xây xong là một sự kiện build_steps (D20 §3) — delta máy chủ.
                RecordCompletion("build_steps", j.EndAt);
                RecordCompletion("build_steps_or_pve_win", j.EndAt);
                if (b.Step >= next.Steps)
                {
                    b.Step = 0;
                    b.Level = next.Level;
                    b.RatePerHourMilli = (long)Math.Round(next.RatePerHour * 1000);
                    b.BufferCap = next.Capacity;
                    if (b.TypeId == TutorialPresenter.NestType) RefreshEggMail(_s, j.EndAt);
                    if (b.TypeId == BuildingCatalog.Hq)
                    {
                        _s.Account.HqLevel = b.Level;
                        _s.ActiveCap = _rules.ActiveCapAt(b.Level);
                    }
                    JourneyOnBuilt(b);
                }
                (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { BuildingId = b.Id, BuildingName = j.BuildingName, Level = b.Level });
            }
            if (_s.Mail.Count != 0)
            {
                RefreshEggMail(_s, now);
                if (SettleMail(now)) (done ??= new List<FakeCompletion>()).Add(new FakeCompletion { JourneyChanged = true });
            }
            return done ?? NothingDone;
        }

        // An offline completion counts toward the period in which it finished.
        // Catching up after midnight must never transfer yesterday's progress.
        void RecordCompletion(string ev, long finishedAt)
        {
            Festivals.Mark(_s, ev, finishedAt);
            var q = _s.Quests;
            q.Lifetime[ev] = (q.Lifetime.TryGetValue(ev, out var a) ? a : 0) + 1;
            if (QuestProgress.Day(finishedAt) == q.DayId)
                q.Daily[ev] = (q.Daily.TryGetValue(ev, out var d) ? d : 0) + 1;
            if (QuestProgress.Week(finishedAt) == q.WeekId)
                q.Weekly[ev] = (q.Weekly.TryGetValue(ev, out var w) ? w : 0) + 1;
        }

        /// <summary>Dồn phần đã sản xuất vào carry tới thời điểm at (giữ phần lẻ milli).</summary>
        static void Settle(BuildingState b, long at)
        {
            if (b.RatePerHourMilli <= 0) { b.LastSettledAt = at; return; }
            long accrued = b.CarryMilli + b.RatePerHourMilli * Math.Max(0, at - b.LastSettledAt) / 3600;
            b.CarryMilli = Math.Min(accrued, b.BufferCap * 1000);
            b.LastSettledAt = at;
        }

        /// <summary>Trả về mã lỗi trong error_catalog, hoặc null khi cho ăn được.</summary>
        string FeedOne(FakeReceipt r, DragonState d)
        {
            if (DragonPresenter.Reserved(d)) return "BUSY";
            long food = DragonPresenter.FoodToFull(d, _rules);
            if (food == 0) return "INVALID_QUANTITY";
            long spent = r.BalanceDelta.TryGetValue("food", out var f) ? f : 0;
            if (food > _s.Balance("food") + spent) return "INSUFFICIENT_FOOD";
            r.BalanceDelta["food"] = spent - food;
            r.SatietyAfter[d.Id] = 100;
            Learn(r, d, food);
            Progress(r, "feed_food", food);
            return null;
        }

        /// <summary>
        /// D05-Detail §3.3: extra food for experience, also when the dragon is full. Always by hand. The amount must be
        /// usable below the level cap, because experience is never banked there.
        /// </summary>
        string Nourish(FakeReceipt r, DragonState d, string amount)
        {
            if (DragonPresenter.Reserved(d) || d.Evolving) return "BUSY";
            if (!int.TryParse(amount, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int food) ||
                food < 1 || DemoBattleXp.Plan(d, food).credit != food) return "INVALID_QUANTITY";
            if (food > _s.Balance("food")) return "INSUFFICIENT_FOOD";
            r.BalanceDelta["food"] = -food;
            r.SatietyAfter[d.Id] = (int)Math.Min(100, d.Satiety + (long)food / _rules.FoodPerPoint(d.Age));
            Learn(r, d, food);
            Progress(r, "feed_food", food);
            return null;
        }

        /// <summary>One experience for each food eaten by hand (D05-Detail §3.3).</summary>
        static void Learn(FakeReceipt r, DragonState d, long food)
        {
            int credit = DemoBattleXp.Plan(d, (int)food).credit;
            if (credit > 0) r.DragonXp[d.Id] = credit;
        }

        /// <summary>
        /// Hành trình đầu tiên (tutorial_steps first_journey): sau tutorial_done, ghi cờ completion_event và cộng thưởng
        /// đúng một lần (server_once_key). <paramref name="r"/> null = delta máy chủ (việc xây xong khi tới giờ).
        /// </summary>
        void Journey(string ev, FakeReceipt r)
        {
            if ((!_s.Account.TutorialDone && r?.TutorialCompleted != true) || _s.Account.TutorialFlags.Contains(ev)) return;
            var d = Array.Find(JourneyCatalog.Steps, x => JourneyPresenter.EventOf(x) == ev);
            if (d == null) return;
            if (r == null)
            {
                _s.Account.TutorialFlags.Add(ev);
                foreach (var (id, qty) in d.Rewards) _s.Balances[id] = _s.Balance(id) + qty;
                if (d.BuilderUnlock > 0) _s.Account.BuildersOwned = Math.Max(_s.Account.BuildersOwned, d.BuilderUnlock);
                return;
            }
            if (r.JourneyEvents.Contains(ev)) return;
            r.JourneyEvents.Add(ev);
            if (d.RewardEgg)
            {
                int roll = (_breedDraw ?? DemoBattle.Draw)(3);
                string species = roll == 0 ? "DRG_002" : roll == 1 ? "DRG_003" : "DRG_004";
                r.NewEggs.Add(new EggState { Id = "EGG_TUT_021", SpeciesId = species, Source = "journey",
                    Rarity = _rules.Species.Get(species)?.BaseRarity ?? "Common", ReceivedAt = r.SettledAt });
            }
            foreach (var (id, qty) in d.Rewards) r.BalanceDelta[id] = (r.BalanceDelta.TryGetValue(id, out var v) ? v : 0) + qty;
            if (d.BuilderUnlock > 0) r.BuildersOwnedSet = d.BuilderUnlock;
        }

        // Guided P1 placement only. The server selects a contiguous strip near HQ,
        // records each tile and the one reserved fallen tree in the existing save.
        string StarterPath(FakeReceipt r, string endpoint, string target, string payload)
        {
            if (endpoint != JourneyPresenter.StarterAction(_s) || target != null || payload != null) return "NOT_READY";
            if (_s.Balance("gold") < 50) return "INSUFFICIENT";
            r.SettledAt = _now();
            if (endpoint == JourneyPresenter.Road)
            {
                var hq = TutorialPresenter.Hq(_s);
                if (hq == null) return "NOT_OWNED";
                int best = int.MaxValue, x0 = 0, y0 = 0;
                for (int y = _s.Land.Min; y < _s.Land.Max; y++)
                for (int x = _s.Land.Min; x + 6 <= _s.Land.Max; x++)
                {
                    int distance = Math.Abs(x - hq.X) + Math.Abs(y - hq.Y);
                    if (distance >= best) continue;
                    int i = 0;
                    while (i < 6 && CatalogPresenter.PlaceBlock(_s, _rules.Buildings, 1, x+i, y, WingsToLight.Core.Text.Lang.Vi) == null) i++;
                    if (i != 6) continue;
                    best = distance; x0 = x; y0 = y;
                }
                if (best == int.MaxValue) return "CELL_OCCUPIED";
                for (int i = 0; i < 5; i++) r.JourneyEvents.Add(JourneyPresenter.Tile(x0+i, y0));
                r.JourneyEvents.Add(JourneyPresenter.TreeCell(x0+5, y0));
                r.JourneyEvents.Add(JourneyPresenter.Paved);
                Progress(r, "road_placed", 5);
            }
            else
            {
                // Absolute deadline survives logout. Never store it in daily / weekly progress.
                r.JourneyEvents.Add(JourneyPresenter.Clearing);
            }
            r.BalanceDelta["gold"] = -50;
            return null;
        }

        void JourneyOnBuilt(BuildingState b)
        {
            switch (b.TypeId)
            {
                case "BLD_005": Journey("woodshop_built", null); break;
                case "BLD_006": Journey("stone_mine_built", null); break;
                case BuildingCatalog.Warehouse: Journey("warehouse_built", null); break;
                case BuildingCatalog.Hq:
                    if (b.Level >= 2) Journey("hq2", null);
                    if (b.Level >= 3) Journey("hq3", null);
                    if (b.Level >= JourneyPresenter.FallbackHq) Journey(JourneyPresenter.FallbackEvent, null);
                    break;
            }
        }

        /// <summary>Ghi cờ của bước nếu đúng bước hiện tại (cờ trước có, cờ mình chưa có).</summary>
        bool TutorialFlag(FakeReceipt r, string endpoint)
        {
            var def = TutorialPresenter.Def(endpoint);
            var f = _s.Account.TutorialFlags;
            if (def == null || _s.Account.TutorialDone || !f.Contains(def.PreviousEvent) || f.Contains(def.Event)) return false;
            r.TutorialEvent = def.Event;
            return true;
        }

        /// <summary>
        /// Các lệnh hướng dẫn trong vertical-slice-wire-v1 (khóa một lần theo uid:TUT_xxx). Lệnh sai bước: NOT_READY
        /// nếu chưa tới, ALREADY_CLAIMED nếu đã qua.
        /// </summary>
        string Tutorial(FakeReceipt r, string endpoint, string payload)
        {
            var def = TutorialPresenter.Def(endpoint);
            var f = _s.Account.TutorialFlags;
            if (_s.Account.TutorialDone || f.Contains(def.Event)) return "ALREADY_CLAIMED";
            if (!f.Contains(def.PreviousEvent)) return "NOT_READY";
            long now = _now();
            r.SettledAt = now;
            switch (endpoint)
            {
                case "intro.complete_or_skip":
                {
                    string mode = Arg(payload, "mode");
                    if (mode != "complete" && mode != "skip") return "REQ_MISSING";
                    break;
                }
                case "tutorial.find_egg":
                    r.TutorialBushCleared = true;
                    r.NewEggs.Add(new EggState
                    {
                        Id = "EGG_T1", SpeciesId = TutorialPresenter.FirstSpecies, Rarity = "Common", Source = "tutorial", ReceivedAt = now,
                    });
                    break;
                case "tutorial.place_egg":
                {
                    var e = _s.Egg(Arg(payload, "egg_id"));
                    var nest = _s.Building(Arg(payload, "nest_id"));
                    if (e == null || nest == null || nest.TypeId != TutorialPresenter.NestType) return "NOT_OWNED";
                    if (_s.FreeNests == 0) return "HATCH_SLOT_FULL";
                    r.EggConsumed = e.Id;
                    r.StartedJob = new JobState
                    {
                        Id = "JOB_T1", Kind = JobKind.Incubate, BuildingName = new Text2("Ổ ấp", "Nest"),
                        StartAt = now, EndAt = now + TutorialPresenter.HatchSeconds, EggId = e.Id, SpeciesId = e.SpeciesId, Rarity = e.Rarity,
                    };
                    break;
                }
                case "tutorial.hatch_complete":
                {
                    string err = ClaimHatch(r, Arg(payload, "job_id"));
                    if (err != null) return err;
                    break;
                }
                case "tutorial.dragon_seen":
                    if (_s.Dragon(Arg(payload, "dragon_id")) == null) return "NOT_OWNED";
                    break;
                case "tutorial.build_farm":
                {
                    var def4 = _rules.Buildings.Get(TutorialPresenter.FarmType);
                    var (x, y) = TutorialPresenter.FarmCell(_s);
                    if (CatalogPresenter.PlaceBlock(_s, _rules.Buildings, def4.Footprint, x, y, WingsToLight.Core.Text.Lang.Vi) != null) return "CELL_OCCUPIED";
                    var lv = def4.Level(1);
                    long rate = (long)Math.Round(lv.RatePerHour * 1000);
                    // Xong ngay, có sẵn 200 thức ăn trong đệm (tutorial_steps TUT_008 initial_buffer_food).
                    long produced = rate > 0 ? 200L * 3600 * 1000 / rate : 0;
                    r.NewBuilding = new BuildingState
                    {
                        Id = TutorialPresenter.FarmId, TypeId = TutorialPresenter.FarmType, Level = 1, X = x, Y = y,
                        RatePerHourMilli = rate, BufferCap = lv.Capacity, LastSettledAt = now - produced,
                    };
                    break;
                }
                case "tutorial.feed":
                {
                    var d = _s.Dragon(Arg(payload, "dragon_id"));
                    if (d == null) return "NOT_OWNED";
                    if (_s.Balance("food") < TutorialPresenter.FeedFood) return "INSUFFICIENT_FOOD";
                    r.BalanceDelta["food"] = -TutorialPresenter.FeedFood;
                    r.SatietyAfter[d.Id] = 100;
                    r.LevelUpDragon = d.Id;
                    r.LevelUpTo = Math.Max(d.Level, 2);
                    break;
                }
                case "tutorial.complete":
                    r.TutorialCompleted = true;
                    // Include the retroactive first-farm reward in this same committed receipt.
                    if (f.Contains("farm_1_built") && f.Contains("dragon_1_id") &&
                        _s.Building(TutorialPresenter.FarmId)?.TypeId == TutorialPresenter.FarmType)
                        Journey("dragon_support_assigned", r);
                    break;
            }
            r.TutorialEvent = def.Event;
            return null;
        }

        static void Progress(FakeReceipt r, string ev, long amount) =>
            r.ProgressDelta[ev] = (r.ProgressDelta.TryGetValue(ev, out var v) ? v : 0) + amount;

        /// <summary>
        /// quest.claim (quest_id, period_id): kiểm đủ ngưỡng, chưa nhận trong kỳ, đúng kỳ hiện tại; cộng thưởng.
        /// Không đủ chỗ trứng thì vẫn nhận (overflow_to_inbox: máy chủ thật chuyển phần thừa vào hộp thư).
        /// </summary>
        string ClaimQuest(FakeReceipt r, string questId, string payload)
        {
            var cat = _rules.Quests;
            var q = cat.Get(questId);
            if (q == null) return "NOT_OWNED";
            if (q.Extra && !_s.MoreWeekly) return "FEATURE_LOCKED";
            var p = _s.Quests;
            QuestLeftovers.Roll(_s, cat, _now());
            string period = QuestPresenter.PeriodId(q, p);
            string sent = Arg(payload, "period_id") ?? "";
            if (sent != period) return "NOT_READY"; // kỳ đã qua: việc ngày chưa nhận hết hạn
            string key = QuestPresenter.ClaimKey(q, p);
            if (p.Claimed.ContainsKey(key)) return "ALREADY_CLAIMED";
            if (QuestPresenter.State(_s, q, cat) != QuestRowState.Claimable) return "NOT_READY";
            r.QuestClaimKey = key;
            r.SettledAt = _now();
            r.QuestRewards = q.Rewards;
            Grant(r, q.Rewards, "quest");
            // Đủ 3 việc ngày là một ngày hoàn thành (daily_complete) cho mốc tuần.
            if (q.Tab == QuestTab.Daily && q.Id != cat.DailyChestDef?.Id
                && QuestPresenter.DailyClaimedCount(_s, cat) + 1 == cat.DailyChestDef?.Threshold)
                Progress(r, "daily_complete", 1);
            return null;
        }

        /// <summary>item.use (item_id, quantity, target_id, preview_id): tăng tốc việc xây đang chạy.</summary>
        string UseItem(FakeReceipt r, string payload)
        {
            string id = Arg(payload, "item_id");
            var d = _rules.Items.Get(id);
            if (d == null) return "ITEM_MISSING";
            if (!int.TryParse(Arg(payload, "quantity"), out int qty) || qty < 1) return "INVALID_QUANTITY";
            if ((_s.Inventory.TryGetValue(id, out var have) ? have : 0) < qty) return "ITEM_MISSING";
            long now = _now();
            if (d.UseAction == "dragon.growth_speedup")
            {
                if (qty != 1) return "INVALID_QUANTITY";
                var young = _s.Dragon(Arg(payload, "target_id"));
                int cut = young == null ? 0 : DemoGrowth.CatalystCut(young);
                if (cut == 0) return "TARGET_INVALID"; // nothing left to shorten, so nothing is used up
                r.SettledAt = now;
                r.ItemDelta[id] = -1;
                r.JobEndAt[young.Id] = DemoGrowth.NextAt(young) - cut;
                return null;
            }
            if (d.UseAction != "job.speedup") return "TARGET_INVALID";
            string target = Arg(payload, "target_id");
            // D12.40: the same items shorten the research level that is running.
            var study = _s.Research.Enabled ? _s.Research.Running(target) : null;
            var job = _s.Jobs.Find(j => j.Id == target && (j.Kind == JobKind.Build || j.Kind == JobKind.Upgrade));
            if (job == null && study == null) return "TARGET_INVALID";
            long endAt = job?.EndAt ?? study.EndAt;
            if (endAt == Workforce.Waiting) return "NO_BUILDER"; // paused: there is no time to shorten
            if (Arg(payload, "preview_id") == null) return "PREVIEW_EXPIRED";
            r.SettledAt = now;
            // Remaining time is measured when the command is processed, not when
            // the preview was shown: an ally's help or network delay may already
            // have shortened the job. Done already: succeed and charge nothing.
            // Otherwise charge only the items still needed; the last one may
            // overshoot (the preview warned about that), never an extra item.
            long remain = endAt - now;
            if (remain <= 0) return null;
            int needed = (int)Math.Min(qty, (remain + d.Seconds - 1) / d.Seconds);
            r.ItemDelta[id] = -needed;
            r.JobEndAt[target] = Math.Max(now, endAt - needed * d.Seconds);
            return null;
        }

        /// <summary>Demo only. Resolve combat and record hits together before awarding any loot.</summary>
        string TryFormation(FakeReceipt r, string payload)
        {
            if (_s.Research.Total(PvePresenter.TrialStat) == 0) return "FEATURE_LOCKED";
            for (int i = 0; i < PvePresenter.TrialRuns; i++)
            {
                string error = Prepare(payload, out var st, out var slots, out string tactics, out var fight);
                if (error != null) return error;
                if (!new DemoBattle(fight, _rules, DemoBattle.NewSeed()).Run(_s, st, slots, tactics)) return "DRAGON_INELIGIBLE";
                if (fight.Win) r.TrialWins++;
            }
            r.TrialRuns = PvePresenter.TrialRuns;
            r.SettledAt = _now();
            return null;
        }

        /// <summary>Checks a battle request and builds the empty outcome with its team.</summary>
        string Prepare(string payload, out PveStageDef st, out string[] slots, out string tactics, out BattleOutcome o)
        {
            slots = null;
            o = null;
            tactics = Arg(payload, "tactics");
            st = _rules.Pve.Get(Arg(payload, "stage_id"));
            if (Arg(payload, "config_version") != _rules.DataVersion) return "VERSION_MISMATCH";
            if (st == null || PvePresenter.LockReason(_s, st, Core.Text.Lang.Vi) != null) return "STAGE_LOCKED";
            if (Array.IndexOf(PvePresenter.Tactics, tactics) < 0) return "TACTICS_INVALID";
            slots = (Arg(payload, "lineup") ?? "").Split(',');
            if (slots.Length != PveCatalog.TeamMax) return "LINEUP_INVALID";
            long now = _now();
            o = new BattleOutcome { StageId = st.Id };
            foreach (var id in slots)
            {
                if (id.Length == 0) continue;
                var d = _s.Dragon(id);
                if (d == null || o.Team.Contains(id)) return "LINEUP_INVALID";
                if (PvePresenter.Ineligible(d, now) != null) return "DRAGON_INELIGIBLE";
                o.Team.Add(id);
            }
            return o.Team.Count == 0 ? "LINEUP_INVALID" : null;
        }

        string ResolveBattle(FakeReceipt r, string payload)
        {
            string error = Prepare(payload, out var st, out var slots, out string tactics, out var o);
            if (error != null) return error;
            long now = _now();
            LastBattleSeed = ReplaySeed ?? DemoBattle.NewSeed();
            if (!new DemoBattle(o, _rules, LastBattleSeed).Run(_s, st, slots, tactics))
                return "DRAGON_INELIGIBLE";
            r.SettledAt = now;
            if (o.Win)
            {
                bool first = !_s.Pve.FirstWins.Contains(st.Id);
                o.FirstWin = first;
                if (first) { o.Rewards = st.FirstWin; o.Xp = st.FirstXp; Progress(r, "pve_first_wins", 1); }
                else if (_s.Pve.RepeatLeft(now) > 0) { o.Rewards = DailyScale.With(_s, st); o.Xp = st.RepeatXp; }
                if (o.Rewards != null)
                {
                    Grant(r, o.Rewards, "pve");
                    Progress(r, "rewarded_pve_wins", 1);
                }
                Progress(r, "build_steps_or_pve_win", 1);
            }
            foreach (var id in o.Team)
            {
                var d = _s.Dragon(id);
                var plan = DemoBattleXp.Plan(d, o.Xp);
                o.Progress[id] = (d.Level, plan.level, plan.credit);
                if (o.Xp > 0) r.DragonXp[id] = plan.credit;
            }
            r.Battle = o;
            r.Tactics = tactics;
            return null;
        }

        /// <summary>
        /// egg.hatch_start (egg_id, slot_id, preview_id): trứng của mình, còn ô ấp, owned + đang ấp &lt; owned_cap
        /// (giữ một suất sở hữu cùng việc ấp). Active đầy không chặn. Không tốn tài nguyên.
        /// </summary>
        string StartHatch(FakeReceipt r, string payload)
        {
            var e = _s.Egg(Arg(payload, "egg_id"));
            if (e == null) return "NOT_OWNED";
            if (_s.FreeNests == 0) return "HATCH_SLOT_FULL";
            if (HatchPresenter.OwnedFull(_s, _rules)) return "DRAGON_CAP_FULL";
            if (Arg(payload, "preview_id") != "pv_" + e.Id || Arg(payload, "slot_id") != "1") return "PREVIEW_EXPIRED";
            long now = _now();
            r.SettledAt = now;
            r.EggConsumed = e.Id;
            Journey("second_egg_started", r);
            r.StartedJob = new JobState
            {
                Id = "JOB_H" + r.RequestId, Kind = JobKind.Incubate, BuildingName = new Text2("Ổ ấp", "Nest"),
                StartAt = now, EndAt = now + _s.Research.HatchSeconds(HatchPresenter.HatchSeconds(e, _rules),
                    _s.Specs.ValueOf(_s, TutorialPresenter.NestType, "hatch_speed_pct")),
                EggId = e.Id, SpeciesId = e.SpeciesId, Rarity = e.Rarity,
                ParentIds = (string[])e.ParentIds?.Clone(), Inheritance = e.Inheritance,
            };
            return null;
        }

        /// <summary>
        /// egg.hatch_claim (job_id): việc xong, chưa nhận. Rồng vào đàn hoạt động nếu còn suất, không thì khu bảo tồn
        /// (suất sở hữu đã giữ khi bắt đầu nên không chặn). Trứng lai nở theo kết quả đã khóa từ lúc lai.
        /// </summary>
        string ClaimHatch(FakeReceipt r, string jobId)
        {
            var j = _s.Jobs.Find(x => x.Id == jobId && x.Kind == JobKind.Incubate);
            if (j == null) return "NOT_OWNED";
            long now = _now();
            if (j.EndAt > now) return "NOT_READY";
            // Chỉ trứng mẫu cũ thiếu cả loài và kết quả lai mới dùng loài mặc định.
            string speciesId = j.Inheritance?.SpeciesId ?? j.SpeciesId;
            var sp = speciesId == null ? _rules.Species.All[0] : _rules.Species.Get(speciesId);
            if (sp == null) return "TARGET_INVALID";
            r.SettledAt = now;
            r.ClaimedJobId = j.Id;
            r.HatchPreserved = _s.ActiveCap > 0 && _s.Dragons.Count >= _s.ActiveCap;
            r.CodexFirst = !_s.CodexSpecies.Contains(sp.Id);
            r.NewDragon = new DragonState
            {
                Id = "DRG_N" + r.RequestId, SpeciesId = sp.Id, SpeciesName = sp.Name, Rarity = j.Rarity ?? sp.BaseRarity,
                Level = 1, Exp = 0, NextXp = 100, Age = AgeStage.Baby, ElementPrimary = sp.Element,
                Satiety = 100, Energy = 100, Health = 100, BornAt = now, ParentIds = (string[])j.ParentIds?.Clone(),
            };
            if (j.Inheritance != null) j.Inheritance.Reveal(r.NewDragon);
            else
            {
                if (_breedDraw != null) r.NewDragon.Inheritance = DemoInheritance.NewFounder(r.NewDragon, _breedDraw);
                if (DemoInheritanceCatalog.Innate.TryGetValue(sp.Id, out string innate))
                    r.NewDragon.Skills.Add(new DragonSkill { Id = innate, Innate = true, Slot = 1 });
            }
            DemoGrowth.Begin(r.NewDragon, now, r.HatchPreserved);
            Progress(r, "hatch_eggs", 1);
            return null;
        }

        /// <summary>
        /// breed.start (parent_a_id, parent_b_id, preview_id): kiểm lại mọi điều kiện, trừ giá, giữ 1 ô kho trứng, khóa loài con
        /// và độ hiếm lúc bắt đầu. Chỉ fixture dùng hạt giống từ request_id.
        /// </summary>
        string StartBreed(FakeReceipt r, string payload)
        {
            long now = _now();
            var a = _s.Dragon(Arg(payload, "parent_a_id"));
            var b = _s.Dragon(Arg(payload, "parent_b_id"));
            string err = BreedPresenter.PairError(_s, a, b, now, _rules);
            if (err != null) return err;
            if (Arg(payload, "preview_id") != BreedPresenter.PreviewId(_s, a, b)) return "PREVIEW_EXPIRED";
            var (food, gold) = BreedPresenter.Cost(a, b, _s.Account.HqLevel);
            if (_s.Balance("food") < food || _s.Balance("gold") < gold) return "INSUFFICIENT";
            var inheritance = _breedDraw == null
                ? new DemoInheritance(r.RequestId, a, b, _rules.Breed, _s.Genome.Enabled, _s.AnyDragon)
                : new DemoInheritance(_breedDraw, a, b, _rules.Breed, _s.Genome.Enabled, _s.AnyDragon);
            string jobId = "JOB_B" + r.RequestId;
            int sec = BreedPresenter.Seconds(a, b, _rules);
            r.SettledAt = now;
            r.BalanceDelta["food"] = -food;
            r.BalanceDelta["gold"] = -gold;
            r.StartedJob = new JobState
            {
                Id = jobId, EggId = "EGG_" + jobId, Kind = JobKind.Breed, BuildingName = new Text2("Tổ rồng", "Dragon Nest"),
                StartAt = now, EndAt = now + sec, Rarity = inheritance.Rarity, ParentIds = new[] { a.Id, b.Id },
                Inheritance = inheritance,
            };
            r.BreedParents = new[] { a.Id, b.Id };
            r.BreedReadyAt[a.Id] = now + sec + BreedPresenter.Rest(a, _rules);
            r.BreedReadyAt[b.Id] = now + sec + BreedPresenter.Rest(b, _rules);
            return null;
        }

        /// <summary>skill.learn · skill.equip · skill.upgrade (S34 §5): rồng ở đảo; học 100% không tự trang bị; ô gửi cả danh sách.</summary>
        string SkillAction(FakeReceipt r, string endpoint, string targetId, string payload)
        {
            if (!_s.Online) return "OFFLINE";
            if (_activeBattle != null) return "BATTLE_BUSY";
            if (string.IsNullOrEmpty(targetId) || targetId != Arg(payload, "dragon_id")) return "TARGET_INVALID";
            var d = _s.Dragon(targetId);
            if (d == null) return "NOT_OWNED";
            long now = _now();
            if (_s.Syncing || SkillsPresenter.Busy(d, now, endpoint is SkillsPresenter.LearnEndpoint or SkillsPresenter.TeachEndpoint)) return "BUSY";
            r.SettledAt = now;
            r.SkillDragonId = d.Id;
            var cat = _rules.Skills;
            if (endpoint == SkillsPresenter.LearnEndpoint)
            {
                string scroll = Arg(payload, "scroll_id");
                var def = cat.ByScroll(scroll);
                if (def == null || def.Id != Arg(payload, "skill_id")) return "ITEM_MISSING";
                if (payload != $"dragon_id={d.Id}&skill_id={def.Id}&scroll_id={scroll}") return "TARGET_INVALID";
                if ((_s.Inventory.TryGetValue(scroll, out var n) ? n : 0) < 1) return "ITEM_MISSING";
                if (d.Skills.Exists(k => k.Id == def.Id)) return "ALREADY_LEARNED";
                if (d.Skills.Count >= SkillCatalog.LearnedMax) return "SKILL_CAP";
                r.ItemDelta[scroll] = -1;
                r.SkillLearned = def.Id;
                return null;
            }
            if (endpoint == SkillsPresenter.TeachEndpoint)
            {
                // D10-Detail §2: a dragon of the same family that has the skill at level 3 or more, and keeps it.
                var teacher = _s.Dragon(Arg(payload, "teacher_id"));
                if (teacher == null) return "NOT_OWNED";
                string id = Arg(payload, "skill_id");
                if (teacher == d || cat.Get(id) == null || !teacher.Skills.Exists(k => k.Id == id && k.Level >= SkillTeaching.TeacherLevel) ||
                    _rules.Species.Get(teacher.SpeciesId)?.FamilyId != _rules.Species.Get(d.SpeciesId)?.FamilyId ||
                    payload != $"dragon_id={d.Id}&skill_id={id}&teacher_id={teacher.Id}") return "TARGET_INVALID";
                if (SkillsPresenter.Busy(teacher, now, true)) return "DRAGON_BUSY";
                if (d.Skills.Exists(k => k.Id == id)) return "ALREADY_LEARNED";
                if (d.Skills.Count >= SkillCatalog.LearnedMax) return "SKILL_CAP";
                long price = SkillTeaching.Price(_s.Account.HqLevel);
                if (_s.Balance("gold") < price) return "INSUFFICIENT";
                r.BalanceDelta["gold"] = -price;
                r.SkillLearned = id;
                return null;
            }
            if (endpoint == SkillsPresenter.EquipEndpoint)
            {
                var ids = (Arg(payload, "skill_ids") ?? "").Split(',');
                if (ids.Length != SkillCatalog.SlotsAt(d.Level)) return "SLOT_CAP";
                if (payload != SkillsPresenter.EquipPayload(d, ids)) return "TARGET_INVALID";
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in ids)
                {
                    if (id.Length == 0) continue;
                    if (cat.Get(id) == null || !d.Skills.Exists(k => k.Id == id)) return "SKILL_NOT_LEARNED";
                    if (!seen.Add(id)) return "DUPLICATE_SKILL";
                }
                r.SkillSlots = Array.ConvertAll(ids, x => x.Length == 0 ? null : x);
                return null;
            }
            var sk = d.Skills.Find(k => k.Id == Arg(payload, "skill_id"));
            if (sk == null || cat.Get(sk.Id) == null) return "SKILL_NOT_LEARNED";
            int.TryParse(Arg(payload, "target_level"), out int target);
            if (target < 2 || target != sk.Level + 1 || target > cat.Get(sk.Id).MaxLevel) return "LEVEL_INVALID";
            if (payload != $"dragon_id={d.Id}&skill_id={sk.Id}&target_level={target}") return "TARGET_INVALID";
            int need = SkillCatalog.BooksForLevel[target];
            if ((_s.Inventory.TryGetValue(SkillCatalog.BookItem, out var books) ? books : 0) < need) return "ITEM_MISSING";
            r.ItemDelta[SkillCatalog.BookItem] = -need;
            r.SkillUpgraded = sk.Id;
            r.SkillLevel = target;
            return null;
        }

        /// <summary>gear.equip · unequip · preset_apply · enhance (S35 §4): một món một rồng; trượt không mất cấp, bảo hộ tuyến tính.</summary>
        string GearAction(FakeReceipt r, string endpoint, string payload)
        {
            var cat = _rules.Gear;
            r.SettledAt = _now();
            if (endpoint == GearPresenter.EnhanceEndpoint)
            {
                var g = _s.GearById(Arg(payload, "gear_id"));
                var def = cat.Get(g?.DefId);
                if (def == null) return "NOT_OWNED";
                if (DragonPresenter.Reserved(_s.Dragon(g.DragonId))) return "BUSY";
                int.TryParse(Arg(payload, "target_level"), out int target);
                if (target != g.Enhance + 1 || target > GearCatalog.MaxEnhance) return "LEVEL_INVALID";
                if (Arg(payload, "preview_id") != GearPresenter.LocalPreviewId) return "PREVIEW_EXPIRED";
                long gold = GearPresenter.GoldCost(target);
                int stones = GearCatalog.Stones[target - 1];
                if (_s.Balance("gold") < gold) return "INSUFFICIENT";
                if ((_s.Inventory.TryGetValue(GearCatalog.StoneItem, out var n) ? n : 0) < stones) return "ITEM_MISSING";
                r.BalanceDelta["gold"] = -gold;
                r.ItemDelta[GearCatalog.StoneItem] = -stones;
                int chance = GearCatalog.Chance(target, g.Fails);
                r.GearEnhanced = g.Id;
                // The persisted receipt owns the roll, never the caller-supplied ID.
                r.GearEnhanceOk = (_breedDraw ?? DemoBattle.Draw)(100) < chance;
                r.GearLevel = r.GearEnhanceOk ? target : g.Enhance;
                r.GearFails = r.GearEnhanceOk ? 0 : g.Fails + 1;
                return null;
            }
            var d = _s.Dragon(Arg(payload, "dragon_id"));
            if (d == null) return "NOT_OWNED";
            if (d.Evolving || DragonPresenter.Reserved(d)) return "BUSY";
            if (endpoint == GearPresenter.UnequipEndpoint)
            {
                var g = GearPresenter.Worn(_s, d.Id, Arg(payload, "slot"), cat);
                if (g == null) return "GEAR_NOT_EQUIPPED";
                r.GearOwner[g.Id] = "";
                return null;
            }
            if (endpoint == GearPresenter.EquipEndpoint)
            {
                var g = _s.GearById(Arg(payload, "gear_id"));
                var def = cat.Get(g?.DefId);
                if (def == null) return "NOT_OWNED";
                if (def.Slot != Arg(payload, "slot")) return "GEAR_INCOMPATIBLE";
                string err = EquipCheck(d, def);
                if (err != null) return err;
                if (g.DragonId == d.Id) return "GEAR_ALREADY_EQUIPPED";
                if (DragonPresenter.Reserved(_s.Dragon(g.DragonId))) return "BUSY";
                var old = GearPresenter.Worn(_s, d.Id, def.Slot, cat);
                if (old != null) r.GearOwner[old.Id] = "";
                r.GearOwner[g.Id] = d.Id;
                return null;
            }
            int.TryParse(Arg(payload, "preset_index"), out int index);
            if (index < 0 || index >= GearCatalog.PresetsPerDragon) return "LEVEL_INVALID";
            var ids = (Arg(payload, "gear_ids") ?? "").Split(',');
            var next = new string[GearCatalog.Slots.Length];
            for (int i = 0; i < next.Length && i < ids.Length; i++)
            {
                if (ids[i].Length == 0) continue;
                var g = _s.GearById(ids[i]);
                var def = cat.Get(g?.DefId);
                if (def == null) continue; // món đã mất: ô trống, không lỗi.
                if (def.Slot != GearCatalog.Slots[i]) return "GEAR_INCOMPATIBLE";
                if (g.DragonId != null && g.DragonId != d.Id) return "GEAR_ALREADY_EQUIPPED";
                string err = EquipCheck(d, def);
                if (err != null) return err;
                next[i] = g.Id;
            }
            foreach (var g in _s.Gear) if (g.DragonId == d.Id && Array.IndexOf(next, g.Id) < 0) r.GearOwner[g.Id] = "";
            foreach (var id in next) if (id != null) r.GearOwner[id] = d.Id;
            r.GearPresetDragon = d.Id;
            r.GearPresetIndex = index;
            r.GearPresetIds = next;
            return null;
        }

        /// <summary>craft.commit (S28 §4): tức thời, trừ đúng nguyên liệu và vàng × số lần, không quá batch_max.</summary>
        string Craft(FakeReceipt r, string payload)
        {
            var rec = _rules.Craft.Get(Arg(payload, "recipe_id"));
            if (rec == null || _s.Account.HqLevel < rec.RequiredHq) return "FEATURE_LOCKED";
            if (!_s.Buildings.Exists(b => b.TypeId == rec.Station && b.Level > 0)) return "FEATURE_LOCKED";
            if (Arg(payload, "preview_id") != CraftPresenter.LocalPreviewId) return "PREVIEW_EXPIRED";
            int.TryParse(Arg(payload, "quantity"), out int qty);
            if (qty < 1 || qty > rec.BatchMax) return "INVALID_QUANTITY";
            if (CraftPresenter.Craftable(_s, rec) < qty) return "INSUFFICIENT";
            r.SettledAt = _now();
            foreach (var (id, need) in rec.Inputs) r.ItemDelta[id] = -(long)need * qty;
            if (rec.Gold > 0) r.BalanceDelta["gold"] = -rec.Gold * qty;
            if (rec.OutItem != null) r.ItemDelta[rec.OutItem] = (r.ItemDelta.TryGetValue(rec.OutItem, out var o) ? o : 0) + rec.OutQty * qty;
            else
                for (int i = 0; i < rec.OutQty * qty; i++)
                    r.NewGear.Add(new GearState { Id = "G_" + r.RequestId + "_" + i, DefId = rec.OutGear });
            r.CraftRecipe = rec.Id;
            r.CraftQty = qty;
            return null;
        }

        static string EquipCheck(DragonState d, GearDef def)
        {
            if (d.Level < GearCatalog.SlotUnlockLevel[GearCatalog.SlotIndex(def.Slot)] || d.Level < def.MinLevel) return "LEVEL_INVALID";
            if (Array.IndexOf(def.Families, SpeciesCatalog.P1.Get(d.SpeciesId)?.FamilyId) < 0) return "GEAR_INCOMPATIBLE";
            return null;
        }

        void ClaimMail(FakeReceipt r, MailState m)
        {
            r.MailClaimed.Add(m.Id);
            Grant(r, m.Rewards, "mail");
        }

        const int MailCap = 100;

        /// <summary>
        /// D11-Detail §6.1: a letter that runs out pays by itself, so nothing is lost; plain text is dropped.
        /// Over the cap the oldest claimed letter goes first, then the oldest one with resources, after paying it.
        /// </summary>
        bool SettleMail(long now)
        {
            // Runs every second, so an idle pass must not allocate.
            bool changed = false;
            for (int i = _s.Mail.Count - 1; i >= 0; i--)
            {
                var m = _s.Mail[i];
                if (!MailPresenter.Expired(m, now)) continue;
                if (!m.HasRewards) _s.Mail.RemoveAt(i);
                else if (MailPresenter.Payable(m)) PayMail(m, now);
                else continue;
                changed = true;
            }
            while (_s.Mail.Count > MailCap)
            {
                var old = Oldest(m => m.ClaimedAt != null);
                if (old == null)
                {
                    old = Oldest(m => MailPresenter.Payable(m) && Array.Exists(m.Rewards, r => r.Type == QuestReward.Kind.Resource));
                    if (old == null) break;
                    PayMail(old, now);
                }
                _s.Mail.Remove(old);
                changed = true;
            }
            return changed;
        }

        MailState Oldest(Predicate<MailState> match)
        {
            MailState found = null;
            foreach (var m in _s.Mail) if (match(m) && (found == null || m.CreatedAt < found.CreatedAt)) found = m;
            return found;
        }

        void PayMail(MailState m, long now)
        {
            if (Array.Exists(m.Rewards, r => r.Type == QuestReward.Kind.Egg) && BreedPresenter.EggUsed(_s) >= BreedPresenter.EggCap(_s))
            {
                // No room for the egg: the letter waits again, as it did before a slot opened.
                m.WaitingReason = "egg_storage_full";
                m.ExpiresAt = null;
                return;
            }
            var award = new FakeReceipt { Accepted = true, RequestId = "MAIL_" + m.Id, SettledAt = now };
            ClaimMail(award, m);
            Apply(_s, award);
        }

        void Grant(FakeReceipt r, QuestReward[] rewards, string source)
        {
            foreach (var rw in rewards)
            {
                switch (rw.Type)
                {
                    case QuestReward.Kind.Resource:
                        if (rw.Id == "leader_xp") r.LeaderXp += rw.Qty;
                        else r.BalanceDelta[rw.Id] = (r.BalanceDelta.TryGetValue(rw.Id, out var b) ? b : 0) + rw.Qty;
                        break;
                    case QuestReward.Kind.Item:
                        r.ItemDelta[rw.Id] = (r.ItemDelta.TryGetValue(rw.Id, out var i) ? i : 0) + rw.Qty;
                        break;
                    default:
                        // The receipt records the award. Apply checks reserved nest slots.
                        for (int n = 0; n < Math.Max(1, rw.Qty); n++)
                            r.NewEggs.Add(new EggState
                            {
                                Id = "EGG_" + r.RequestId + "_" + r.NewEggs.Count, SpeciesId = rw.Id,
                                Rarity = _rules.Species.Get(rw.Id)?.BaseRarity ?? "Common", Source = source, ReceivedAt = r.SettledAt,
                            });
                        break;
                }
            }
        }

        /// <summary>
        /// dragon.roster_move (ROSTER_V1 §2, §4): chỉ rồng rảnh; không cất đại diện hay rồng hoạt động cuối; chờ 300 s mỗi rồng;
        /// đàn hoạt động đầy thì đổi chỗ nguyên tử với một rồng rảnh. Hồ sơ giữ nguyên, không hồi máu/no.
        /// </summary>
        string RosterMove(FakeReceipt r, string id, string destination, string swapId, string expectedRevision)
        {
            long now = _now();
            if (expectedRevision != null && expectedRevision != _s.Revision.ToString()) return "VERSION_MISMATCH";
            bool toPreserved = destination == "preserved";
            if (!toPreserved && destination != "active") return "ROSTER_MOVE_BLOCKED";
            var d = toPreserved ? _s.Dragon(id) : _s.Preserved.Find(x => x.Id == id);
            if (d == null) return _s.AnyDragon(id) == null ? "NOT_OWNED" : "ROSTER_MOVE_BLOCKED";
            if (toPreserved)
            {
                string block = DragonPresenter.RosterBlock(_s, d, now);
                if (block != null) return block;
            }
            else
            {
                if (now < d.LastRosterMoveAt + DragonPresenter.RosterCooldownSeconds) return "ROSTER_MOVE_COOLDOWN";
                if (_s.ActiveCap > 0 && _s.Dragons.Count >= _s.ActiveCap)
                {
                    var swap = swapId == null ? null : _s.Dragon(swapId);
                    if (swap == null) return swapId == null ? "ACTIVE_ROSTER_FULL" : "NOT_OWNED";
                    // Đổi chỗ giữ đủ số hoạt động nên chỉ cần đại diện, rảnh và hết chờ.
                    string block = DragonPresenter.RosterBlock(_s, swap, now, swapping: true);
                    if (block != null) return block;
                    r.RosterSwapDragon = swap.Id;
                }
            }
            r.RosterDragon = d.Id;
            r.RosterDestination = destination;
            r.SettledAt = now;
            return null;
        }

        static string Arg(string payload, string key)
        {
            if (payload == null) return null;
            foreach (var part in payload.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && part.Substring(0, eq) == key) return part.Substring(eq + 1);
            }
            return null;
        }

        // UX09 §6. A reward never fills a slot reserved by an ongoing breed.
        // A waiting letter is claimable for 30 days once a slot becomes free.
        static void RefreshEggMail(IslandState s, long now)
        {
            int free = BreedPresenter.EggCap(s) - BreedPresenter.EggUsed(s);
            foreach (var m in s.Mail)
            {
                if (m.ClaimedAt.HasValue || MailPresenter.Expired(m, now) ||
                    m.Id?.StartsWith("MAIL_EGG_", StringComparison.Ordinal) != true) continue;
                if (free-- > 0)
                {
                    m.WaitingReason = null;
                    m.ExpiresAt ??= now + 30L * 86400;
                }
                else
                {
                    m.WaitingReason = "egg_storage_full";
                    m.ExpiresAt = null;
                }
            }
        }

        /// <summary>Áp biên nhận vào kho đúng một lần.</summary>
        public static void Apply(IslandState s, FakeReceipt r)
        {
            if (!r.Accepted || r.Pending) return;
            if (r.DemoCommand.HasValue && !s.AppliedDemoRequests.Add(r.RequestId)) return;
            if (r.SessionEpoch > 0) s.SessionEpoch = r.SessionEpoch;
            foreach (var kv in r.BalanceDelta) s.Balances[kv.Key] = s.Balance(kv.Key) + kv.Value;
            foreach (var kv in r.SatietyAfter)
            {
                var d = s.Dragon(kv.Key);
                if (d != null) DemoGrowth.SetSatiety(d, kv.Value);
            }
            foreach (var kv in r.CollectedMilli)
            {
                var b = s.Building(kv.Key);
                if (b == null) continue;
                Settle(b, r.SettledAt);
                b.CarryMilli = Math.Max(0, b.CarryMilli - kv.Value);
            }
            if (r.NewBuilding != null) s.Buildings.Add(r.NewBuilding);
            if (r.RemovedBuilding != null) s.Buildings.RemoveAll(b => b.Id == r.RemovedBuilding);
            var sd = r.SkillDragonId != null ? s.Dragon(r.SkillDragonId) : null;
            if (sd != null)
            {
                if (r.SkillLearned != null) sd.Skills.Add(new DragonSkill { Id = r.SkillLearned, Level = 1 });
                if (r.SkillSlots != null)
                {
                    foreach (var k in sd.Skills) k.Slot = 0;
                    for (int i = 0; i < r.SkillSlots.Length; i++)
                    {
                        var k = r.SkillSlots[i] != null ? sd.Skills.Find(x => x.Id == r.SkillSlots[i]) : null;
                        if (k != null) k.Slot = i + 1;
                    }
                }
                if (r.SkillUpgraded != null)
                {
                    var k = sd.Skills.Find(x => x.Id == r.SkillUpgraded);
                    if (k != null) k.Level = r.SkillLevel;
                }
            }
            s.Gear.AddRange(r.NewGear);
            if (r.TutorialEvent != null) s.Account.TutorialFlags.Add(r.TutorialEvent);
            foreach (var ev in r.JourneyEvents)
                if (s.Account.TutorialFlags.Add(ev) && ev == JourneyPresenter.Clearing)
                    s.Quests.Lifetime[ev] = r.SettledAt + 30;
            if (r.BuildersOwnedSet > s.Account.BuildersOwned) s.Account.BuildersOwned = r.BuildersOwnedSet;
            if (r.TutorialCompleted) s.Account.TutorialDone = true;
            if (r.TutorialBushCleared) s.TutorialBush = null;
            if (r.LevelUpDragon != null)
            {
                var lu = s.Dragon(r.LevelUpDragon);
                if (lu != null)
                {
                    lu.Level = r.LevelUpTo;
                    lu.NextXp = DemoBattleXp.Plan(lu, 0).next;
                }
            }
            if (r.LeaderCreatedName != null)
            {
                s.Account.LeaderName = r.LeaderCreatedName;
                s.Account.LeaderModel = r.LeaderCreatedModel;
            }
            if (r.LinkedProvider != null)
            {
                s.Account.LinkedProvider = r.LinkedProvider;
                s.Account.LinkedEmail = r.LinkedEmail;
            }
            if (r.GearEnhanced != null)
            {
                var g = s.GearById(r.GearEnhanced);
                if (g != null) { g.Enhance = r.GearLevel; g.Fails = r.GearFails; }
            }
            if (r.GearPresetDragon != null)
            {
                var pd = s.Dragon(r.GearPresetDragon);
                if (pd != null)
                {
                    pd.ActivePreset = r.GearPresetIndex;
                    Array.Copy(r.GearPresetIds, pd.GearPresets[r.GearPresetIndex], r.GearPresetIds.Length);
                }
            }
            if (r.GearOwner.Count > 0)
            {
                var touched = new HashSet<string>(StringComparer.Ordinal);
                foreach (var kv in r.GearOwner)
                {
                    var g = s.GearById(kv.Key);
                    if (g == null) continue;
                    if (g.DragonId != null) touched.Add(g.DragonId);
                    g.DragonId = kv.Value.Length == 0 ? null : kv.Value;
                    if (g.DragonId != null) touched.Add(g.DragonId);
                }
                // Bộ đang dùng phản chiếu món đang mặc.
                foreach (var id in touched)
                {
                    var td = s.Dragon(id);
                    if (td == null) continue;
                    var set = td.GearPresets[td.ActivePreset];
                    for (int i = 0; i < set.Length; i++) set[i] = GearPresenter.Worn(s, id, GearCatalog.Slots[i], GearCatalog.P1)?.Id;
                }
            }
            if (r.BreedParents != null && r.StartedJob != null)
                foreach (var id in r.BreedParents)
                {
                    var d = s.Dragon(id);
                    if (d == null) continue;
                    d.Task = new DragonTask { Kind = "breed", BuildingId = s.Buildings.Find(x => x.TypeId == "BLD_003")?.Id, BuildingName = r.StartedJob.BuildingName, EndAt = r.StartedJob.EndAt };
                    d.BreedReadyAt = r.BreedReadyAt[id];
                }
            if (r.StartedJob != null) s.Jobs.Add(r.StartedJob);
            foreach (var kv in r.ItemDelta) s.Inventory[kv.Key] = (s.Inventory.TryGetValue(kv.Key, out var n) ? n : 0) + kv.Value;
            if (r.LeaderXp > 0)
            {
                var leader = s.Account;
                leader.LeaderExp += r.LeaderXp;
                while (leader.LeaderLevel > 0 && leader.LeaderLevel < AchievementCatalog.LeaderLevelMax)
                {
                    long next = AchievementCatalog.LeaderNextXp[leader.LeaderLevel - 1];
                    if (leader.LeaderExp < next) { leader.LeaderNextXp = next; break; }
                    leader.LeaderExp -= next;
                    leader.LeaderLevel++;
                }
                if (leader.LeaderLevel == AchievementCatalog.LeaderLevelMax)
                {
                    leader.LeaderNextXp = null;
                    leader.LeaderExp = 0;
                }
            }
            foreach (var e in r.NewEggs)
            {
                if (e.SpeciesId != null) s.CodexSeen.Add(e.SpeciesId);
                if (e.Source == "tutorial" || BreedPresenter.EggUsed(s) < BreedPresenter.EggCap(s))
                    s.Eggs.Add(e);
                else
                    s.Mail.Add(new MailState
                    {
                        Id = "MAIL_" + e.Id, Kind = "reward", CreatedAt = r.SettledAt,
                        Title = new Text2("Trứng thưởng", "Reward egg"),
                        Body = new Text2("Nhận trứng khi kho còn chỗ. Thời hạn 30 ngày bắt đầu khi có chỗ trống.",
                            "Claim this egg when you have room. The 30-day claim period starts when space opens up."),
                        WaitingReason = "egg_storage_full",
                        Rewards = new[] { new QuestReward { Type = QuestReward.Kind.Egg, Id = e.SpeciesId, Qty = 1 } },
                    });
            }
            if (r.EggConsumed != null) s.Eggs.RemoveAll(e => e.Id == r.EggConsumed);
            if (r.ClaimedJobId != null) s.Jobs.RemoveAll(j => j.Id == r.ClaimedJobId);
            if (r.RosterDragon != null)
            {
                bool toPreserved = r.RosterDestination == "preserved";
                var from = toPreserved ? s.Dragons : s.Preserved;
                var to = toPreserved ? s.Preserved : s.Dragons;
                var d = from.Find(x => x.Id == r.RosterDragon);
                if (d != null)
                {
                    from.Remove(d);
                    to.Add(d);
                    d.LastRosterMoveAt = r.SettledAt;
                    DemoGrowth.SetPreserved(d, toPreserved, r.SettledAt, s.Memories);
                }
                var w = r.RosterSwapDragon == null ? null : s.Dragons.Find(x => x.Id == r.RosterSwapDragon);
                if (w != null)
                {
                    s.Dragons.Remove(w);
                    s.Preserved.Add(w);
                    w.LastRosterMoveAt = r.SettledAt;
                    DemoGrowth.SetPreserved(w, true, r.SettledAt, s.Memories);
                }
            }
            if (r.NewDragon != null)
            {
                if (r.HatchPreserved) s.Preserved.Add(r.NewDragon);
                else s.Dragons.Add(r.NewDragon);
                s.CodexSpecies.Add(r.NewDragon.SpeciesId);
                s.Memories.Hatch(s, r.NewDragon, r.SettledAt);
            }
            var q = s.Quests;
            if (r.QuestClaimKey != null) q.Claimed[r.QuestClaimKey] = r.SettledAt;
            foreach (var kv in r.JobEndAt)
            {
                var j = s.Jobs.Find(x => x.Id == kv.Key);
                if (j != null) j.EndAt = kv.Value;
                else if (s.Research.Running(kv.Key) is { } study) study.EndAt = Math.Max(study.StartAt, kv.Value);
                else if (s.Dragon(kv.Key) is { } young) DemoGrowth.Catalyze(young);
            }
            foreach (var id in r.MailClaimed)
            {
                var m = s.MailById(id);
                if (m == null) continue;
                m.ClaimedAt = r.SettledAt;
                if (m.ReadAt == null) m.ReadAt = r.SettledAt;
            }
            if (r.EggConsumed != null || r.NewEggs.Count != 0 || r.StartedJob?.Kind == JobKind.Breed)
                RefreshEggMail(s, r.SettledAt);
            foreach (var kv in r.DragonXp)
            {
                var d = s.Dragon(kv.Key);
                if (d == null) continue;
                var plan = DemoBattleXp.Plan(d, (int)kv.Value);
                d.Exp = plan.exp;
                d.NextXp = plan.next;
                int before = d.Level;
                d.Level = plan.level;
                s.Memories.Rise(d, before, r.SettledAt);
            }
            if (r.Battle != null)
            {
                var p = s.Pve;
                var o = r.Battle;
                if (o.Win && o.FirstWin) p.FirstWins.Add(o.StageId);
                else if (o.Win && o.Rewards != null)
                {
                    long day = QuestProgress.Day(r.SettledAt);
                    if (p.RepeatDay != day) { p.RepeatDay = day; p.RepeatUsed = 0; }
                    p.RepeatUsed++;
                    DailyScale.Note(s, o);
                }
                p.LastStage = o.StageId;
                p.LastLineup = new string[PveCatalog.TeamMax];
                for (int i = 0; i < o.Team.Count; i++)
                {
                    int position = o.Portraits?.Get(o.Team[i])?.Slot ?? i;
                    p.LastLineup[position] = o.Team[i];
                }
                p.Tactics = r.Tactics;
                s.Mastery.Learn(s, o);
                if (o.Win) s.Memories.Win(o.Team, r.SettledAt);
            }
            foreach (var kv in r.ProgressDelta)
            {
                q.Lifetime[kv.Key] = (q.Lifetime.TryGetValue(kv.Key, out var a) ? a : 0) + kv.Value;
                q.Daily[kv.Key] = (q.Daily.TryGetValue(kv.Key, out var d) ? d : 0) + kv.Value;
                q.Weekly[kv.Key] = (q.Weekly.TryGetValue(kv.Key, out var w) ? w : 0) + kv.Value;
            }
        }
    }
}

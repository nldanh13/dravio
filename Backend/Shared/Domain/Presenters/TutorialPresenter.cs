using System.Collections.Generic;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;

namespace WingsToLight.Domain.Presenters
{
    public enum TutorialAnchor { None, Screen, Cell, Building, Dragon }

    /// <summary>Một bước bắt buộc theo <c>tutorial_mapping</c> (GameData/design/vertical-slice-wire-v1.json).</summary>
    public sealed class TutorialStepDef
    {
        public string Id, Endpoint, PreviousEvent, Event;
        /// <summary>Số bước theo bảng S04 §4 (1–10).</summary>
        public int Number;
        public TutorialAnchor Anchor;
        /// <summary>Khóa câu bong bóng (≤ 60 ký tự); null = không có chữ.</summary>
        public string BubbleKey;

        public TutorialStepDef(string id, int number, string endpoint, string prev, string ev, TutorialAnchor anchor, string bubble)
        {
            Id = id; Number = number; Endpoint = endpoint; PreviousEvent = prev; Event = ev; Anchor = anchor; BubbleKey = bubble;
        }
    }

    public sealed class TutorialStepVM
    {
        public TutorialStepDef Def;
        public TutorialAnchor Anchor;
        /// <summary>Mã màn (Screen), id công trình (Building), id rồng (Dragon).</summary>
        public string AnchorId;
        public int CellX, CellY, CellSize = 1;
        public string BubbleText;
        /// <summary>Có lỗ sáng + bàn tay; false với cảnh cập đảo và màn tạo thủ lĩnh.</summary>
        public bool Scrim;
        /// <summary>Chạm trong lỗ gửi lệnh; false khi bước tự xong (ấp).</summary>
        public bool Tappable;
        public string Endpoint, TargetId, Payload;
        /// <summary>Bước ấp: giây còn lại; -1 khi không áp dụng.</summary>
        public long SecondsLeft = -1;
        /// <summary>Lệnh tự gửi không cần chạm (cảnh cập đảo hết giờ, ấp xong).</summary>
        public bool AutoSend;
    }

    /// <summary>
    /// S08 <c>tutorial</c> (S04-onboarding §4, H06 §4, D02-Tutorial-Detail): bước hiện tại = bước đầu tiên có cờ trước đã có
    /// mà cờ của nó chưa có. Máy chủ ghi cờ trong biên nhận của chính hành động, nên mở lại app tiếp tục đúng bước.
    /// </summary>
    public static class TutorialPresenter
    {
        public const string CollectEndpoint = BuildingPresenter.CollectEndpoint;
        public const int IntroSkipAfterSeconds = 3, IntroSeconds = 15, HatchSeconds = 7;
        public const int FeedFood = 50;
        public const string FirstSpecies = "DRG_001", FarmType = "BLD_004", NestType = "BLD_003";
        public const string FarmId = "B_TFARM";
        /// <summary>Ô cố định cạnh nhà chính cho nông trại đầu (S04 §4 bước 7).</summary>
        public const int FarmOffsetX = 6;

        public static readonly TutorialStepDef[] Steps =
        {
            new TutorialStepDef("TUT_002", 1, "intro.complete_or_skip", "region_ok", "intro_seen", TutorialAnchor.None, null),
            new TutorialStepDef("TUT_003", 2, LeaderCreatePresenter.Endpoint, "intro_seen", "leader_created", TutorialAnchor.Screen, null),
            new TutorialStepDef("TUT_004", 3, "tutorial.find_egg", "leader_created", "egg_found", TutorialAnchor.Cell, null),
            new TutorialStepDef("TUT_005", 4, "tutorial.place_egg", "egg_found", "egg_placed", TutorialAnchor.Building, null),
            new TutorialStepDef("TUT_006", 5, "tutorial.hatch_complete", "egg_placed", "egg_hatched", TutorialAnchor.Building, null),
            new TutorialStepDef("TUT_007", 6, "tutorial.dragon_seen", "egg_hatched", "dragon_1_id", TutorialAnchor.Dragon, "ui.tut.hello"),
            new TutorialStepDef("TUT_008", 7, "tutorial.build_farm", "dragon_1_id", "farm_1_built", TutorialAnchor.Cell, "ui.tut.build_farm"),
            new TutorialStepDef("TUT_009", 8, CollectEndpoint, "farm_1_built", "first_harvest", TutorialAnchor.Building, "ui.tut.harvest"),
            new TutorialStepDef("TUT_010", 9, "tutorial.feed", "first_harvest", "first_feed", TutorialAnchor.Dragon, "ui.tut.feed"),
            new TutorialStepDef("TUT_011", 10, "tutorial.complete", "first_feed", "tutorial_done", TutorialAnchor.None, "ui.tut.free"),
        };

        public static TutorialStepDef Def(string endpoint)
        {
            foreach (var d in Steps) if (d.Endpoint == endpoint) return d;
            return null;
        }

        public static TutorialStepDef CurrentDef(IslandState s)
        {
            if (s.Account.TutorialDone) return null;
            var f = s.Account.TutorialFlags;
            foreach (var d in Steps)
                if (f.Contains(d.PreviousEvent) && !f.Contains(d.Event)) return d;
            return null;
        }

        public static BuildingState Nest(IslandState s) => s.Buildings.Find(b => b.TypeId == NestType);
        public static BuildingState Hq(IslandState s) => s.Buildings.Find(b => b.TypeId == BuildingCatalog.Hq);
        public static DragonState FirstDragon(IslandState s) => s.Dragons.Find(d => d.SpeciesId == FirstSpecies) ?? (s.Dragons.Count > 0 ? s.Dragons[0] : null);
        public static JobState HatchJob(IslandState s) => s.Jobs.Find(j => j.Kind == JobKind.Incubate);

        public static (int X, int Y) FarmCell(IslandState s)
        {
            var hq = Hq(s);
            return hq == null ? (0, 0) : (hq.X + FarmOffsetX, hq.Y);
        }

        /// <param name="introElapsed">Giây kể từ khi cảnh cập đảo bắt đầu (bước 1).</param>
        public static TutorialStepVM Current(IslandState s, long now, long introElapsed, Lang lang, P1Rules rules)
        {
            var def = CurrentDef(s);
            if (def == null) return null;
            var vm = new TutorialStepVM
            {
                Def = def, Anchor = def.Anchor, Endpoint = def.Endpoint, Scrim = true, Tappable = true,
                BubbleText = def.BubbleKey != null ? Loc.Get(def.BubbleKey, lang) : null,
            };
            switch (def.Id)
            {
                case "TUT_002":
                    vm.Scrim = vm.Tappable = false;
                    vm.AutoSend = introElapsed >= IntroSeconds;
                    vm.Payload = "mode=complete";
                    break;
                case "TUT_003":
                    vm.Scrim = vm.Tappable = false;
                    vm.AnchorId = "leader_create";
                    vm.Endpoint = null; // màn leader_create tự gửi.
                    break;
                case "TUT_004":
                    if (s.TutorialBush.HasValue) { vm.CellX = s.TutorialBush.Value.X; vm.CellY = s.TutorialBush.Value.Y; }
                    break;
                case "TUT_005":
                {
                    var nest = Nest(s);
                    vm.AnchorId = nest?.Id;
                    var egg = s.Eggs.Count > 0 ? s.Eggs[0] : null;
                    vm.Payload = "egg_id=" + egg?.Id + "&nest_id=" + nest?.Id;
                    break;
                }
                case "TUT_006":
                {
                    vm.AnchorId = Nest(s)?.Id;
                    vm.Tappable = false;
                    var j = HatchJob(s);
                    vm.SecondsLeft = j == null ? 0 : System.Math.Max(0, j.EndAt - now);
                    vm.AutoSend = j != null && vm.SecondsLeft == 0;
                    vm.Payload = "job_id=" + j?.Id;
                    break;
                }
                case "TUT_007":
                case "TUT_010":
                {
                    var d = FirstDragon(s);
                    vm.AnchorId = d?.Id;
                    vm.Payload = "dragon_id=" + d?.Id;
                    break;
                }
                case "TUT_008":
                {
                    var c = FarmCell(s);
                    vm.CellX = c.X; vm.CellY = c.Y;
                    vm.CellSize = rules.Buildings.Get(FarmType)?.Footprint ?? 1;
                    break;
                }
                case "TUT_009":
                    vm.AnchorId = FarmId;
                    vm.TargetId = FarmId;
                    break;
                case "TUT_011":
                    vm.Anchor = TutorialAnchor.None;
                    break;
            }
            return vm;
        }
    }
}

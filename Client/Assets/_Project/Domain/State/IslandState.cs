using System;
using System.Collections.Generic;
using Dravio.Core.Text;

namespace Dravio.Domain.State
{
    /// <summary>Tên hai ngôn ngữ lấy từ catalog (name_vi) và gói bản địa hóa.</summary>
    public readonly struct Text2
    {
        public readonly string Vi;
        public readonly string En;
        public Text2(string vi, string en) { Vi = vi; En = en ?? vi; }
        public string Get(Lang lang) => lang == Lang.Vi ? Vi : En;
    }

    public enum AgeStage { Baby, Juvenile, Adult }

    public enum JobKind { Build, Upgrade, Incubate, Evolve }

    public sealed class AccountState
    {
        public string LeaderName;
        public int LeaderLevel;
        public long LeaderExp;
        /// <summary>XP cần cho cấp kế; null khi đã tối đa.</summary>
        public long? LeaderNextXp;
        public int HqLevel;
        public bool TutorialDone;
        public int BuildersOwned;
    }

    public sealed class JobState
    {
        public string Id;
        public JobKind Kind;
        public Text2 BuildingName;
        public int TargetLevel;
        public long StartAt;
        public long EndAt;
    }

    public sealed class DragonTask
    {
        public string Kind; // "build" | "production"
        public Text2 BuildingName;
        public long EndAt;
    }

    public sealed class CombatStats
    {
        public long Hp, Atk, Def, Spd;
        /// <summary>Phần trăm, đã do máy chủ tính.</summary>
        public double Crit, Res;
    }

    public sealed class DragonState
    {
        public string Id;
        public string SpeciesId;
        public Text2 SpeciesName;
        public string Nickname;
        public string Rarity;
        public int Level;
        public long Exp;
        public long? NextXp;
        public AgeStage Age;
        public string ElementPrimary;
        public string[] ElementSecondary = Array.Empty<string>();
        public int Satiety;
        public int Energy;
        public int Health;
        public DragonTask Task;
        public bool Evolving;
        /// <summary>Chỉ số chiến đấu do máy chủ trả (dragon.get.stats); null khi chưa tải.</summary>
        public CombatStats Stats;
        public long BornAt;
    }

    /// <summary>
    /// Kho trạng thái phía client cho khung UI (H02 §2). Bản này là dữ liệu giả; khi có Network thì
    /// snapshot/delta/biên nhận cập nhật kho, còn UI chỉ đọc view-model.
    /// </summary>
    public sealed class IslandState
    {
        public AccountState Account = new AccountState();
        public readonly Dictionary<string, long> Balances = new Dictionary<string, long>(StringComparer.Ordinal);
        public readonly List<JobState> Jobs = new List<JobState>();
        public readonly List<DragonState> Dragons = new List<DragonState>();
        public int ActiveCap;
        public int BuildingsFull;
        public int StoredEggs;
        public int FreeNests;
        public int UnclaimedMail;
        public int QuestClaimable;
        public int CodexClaimable;
        public bool BagHasNew;
        public bool RecommendedUpdate;
        public bool Online = true;
        /// <summary>Thời điểm việc kế tiếp xong hoặc đệm đầy, cho dòng todo.empty.</summary>
        public long NextEventAt;

        /// <summary>Mục tiêu đang chờ biên nhận, dạng "feed:DRG_x" (H01 quy tắc vàng 2).</summary>
        public readonly HashSet<string> Pending = new HashSet<string>(StringComparer.Ordinal);

        public long Revision { get; private set; }
        public event Action Changed;

        public long Balance(string id) => Balances.TryGetValue(id, out var v) ? v : 0;

        public DragonState Dragon(string id) => Dragons.Find(d => d.Id == id);

        /// <summary>Báo đổi trạng thái; chỉ gọi sau khi áp biên nhận/delta hoặc đổi trạng thái chờ.</summary>
        public void NotifyChanged()
        {
            Revision++;
            Changed?.Invoke();
        }
    }
}

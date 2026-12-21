using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Domain.State;

namespace Dravio.Domain.Presenters
{
    /// <summary>Loại thông báo đẩy. Hai loại cuối là cảnh báo sống còn, chỉ gửi khi người chơi tự bật.</summary>
    public enum PushKind
    {
        Economy,
        Hatch,
        Evolve,
        Quest,
        Research,
        Event,
        IslandAttacked,
        AllianceRally,
    }

    /// <summary>Một việc muốn báo: <see cref="Id"/> chống gửi lặp (ví dụ job id), <see cref="DueUtc"/> là lúc việc xảy ra.</summary>
    public readonly struct PushRequest
    {
        public readonly string Id;
        public readonly PushKind Kind;
        public readonly DateTime DueUtc;

        public PushRequest(string id, PushKind kind, DateTime dueUtc)
        {
            Id = id;
            Kind = kind;
            DueUtc = DateTime.SpecifyKind(dueUtc, DateTimeKind.Utc);
        }
    }

    /// <summary>Một thông báo thật sự được đặt lịch. Nhiều việc thường có thể gom vào một lần gửi.</summary>
    public sealed class PushDelivery
    {
        public DateTime AtUtc;
        public bool Critical;
        public readonly List<PushKind> Kinds = new List<PushKind>();
        public readonly List<string> RequestIds = new List<string>();
        public int Count => RequestIds.Count;
        /// <summary>Khóa chữ: một loại thì "push.body.&lt;loại&gt;", gom nhiều loại thì "push.body.digest" kèm {n}.</summary>
        public string BodyKey => Kinds.Count == 1 ? "push.body." + KindKey(Kinds[0]) : "push.body.digest";

        public static string KindKey(PushKind k)
        {
            switch (k)
            {
                case PushKind.Economy: return "economy";
                case PushKind.Hatch: return "hatch";
                case PushKind.Evolve: return "evolve";
                case PushKind.Quest: return "quest";
                case PushKind.Research: return "research";
                case PushKind.Event: return "event";
                case PushKind.IslandAttacked: return "attack";
                default: return "rally";
            }
        }
    }

    /// <summary>
    /// Lập lịch thông báo đẩy thông minh (S55 §2, D11.49, INTERNATIONAL-MARKETS-V1 §4). Hàm thuần, không gửi gì:
    /// lớp nền tảng (Android/iOS local notification hoặc máy chủ) chỉ đặt đúng các <see cref="PushDelivery"/> trả về.
    /// <list type="bullet">
    /// <item>Giờ yên tĩnh 22:00–08:00 theo múi giờ thiết bị (kể cả DST). Tin thường rơi vào đó dời tới 08:00.</item>
    /// <item>Tin thường trong cùng cửa sổ 30 phút gom thành một lần gửi, gửi lúc việc muộn nhất xảy ra, không báo trước.</item>
    /// <item>Tin kinh tế tối đa một lần mỗi ngày địa phương; các lần sau trong ngày không gửi.</item>
    /// <item>Chỉ "Đảo bị tấn công" và "Liên minh phát động tập kết" được gửi trong giờ yên tĩnh, và chỉ khi người chơi tự bật;
    /// cùng loại trong 10 phút gộp một lần để không dội chuông.</item>
    /// </list>
    /// </summary>
    public static class PushPlanner
    {
        public const int QuietStartMinute = 22 * 60;
        public const int QuietEndMinute = 8 * 60;
        public static readonly TimeSpan BatchWindow = TimeSpan.FromMinutes(30);
        public static readonly TimeSpan CriticalCoalesce = TimeSpan.FromMinutes(10);

        public static bool IsCritical(PushKind k) => k == PushKind.IslandAttacked || k == PushKind.AllianceRally;

        public static bool Allowed(SettingsValues v, PushKind k)
        {
            if (v == null || !v.PushMaster) return false;
            switch (k)
            {
                case PushKind.Economy: return v.PushEconomy;
                case PushKind.Hatch: return v.PushHatch;
                case PushKind.Evolve: return v.PushEvolve;
                case PushKind.Quest: return v.PushQuest;
                case PushKind.Research: return v.PushResearch;
                case PushKind.Event: return v.PushEvent;
                case PushKind.IslandAttacked: return v.PushAttack;
                case PushKind.AllianceRally: return v.PushRally;
                default: return false;
            }
        }

        public static bool InQuietHours(DateTime local)
        {
            int m = local.Hour * 60 + local.Minute;
            return QuietStartMinute > QuietEndMinute
                ? m >= QuietStartMinute || m < QuietEndMinute
                : m >= QuietStartMinute && m < QuietEndMinute;
        }

        /// <summary>Thời điểm UTC sớm nhất không còn trong giờ yên tĩnh, tính từ <paramref name="utc"/>.</summary>
        public static DateTime NextAllowedUtc(DateTime utc, TimeZoneInfo zone)
        {
            utc = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            var local = TimeZoneInfo.ConvertTimeFromUtc(utc, zone);
            if (!InQuietHours(local)) return utc;
            var endDate = local.Hour * 60 + local.Minute >= QuietStartMinute && QuietStartMinute > QuietEndMinute
                ? local.Date.AddDays(1)
                : local.Date;
            var endLocal = DateTime.SpecifyKind(endDate.AddMinutes(QuietEndMinute), DateTimeKind.Unspecified);
            // 08:00 không bao giờ rơi vào khoảng nhảy giờ DST thông thường (thường 01:00–03:00); vẫn phòng hờ.
            while (zone.IsInvalidTime(endLocal)) endLocal = endLocal.AddMinutes(30);
            return TimeZoneInfo.ConvertTimeToUtc(endLocal, zone);
        }

        public static List<PushDelivery> Plan(IEnumerable<PushRequest> requests, SettingsValues settings, TimeZoneInfo zone)
        {
            if (zone == null) throw new ArgumentNullException(nameof(zone));
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var critical = new List<PushRequest>();
            var routine = new List<(PushRequest r, DateTime at)>();
            foreach (var r in requests ?? Enumerable.Empty<PushRequest>())
            {
                if (string.IsNullOrEmpty(r.Id) || !seen.Add(r.Id) || !Allowed(settings, r.Kind)) continue;
                if (IsCritical(r.Kind)) critical.Add(r);
                else routine.Add((r, NextAllowedUtc(r.DueUtc, zone)));
            }

            var result = new List<PushDelivery>();

            foreach (var group in critical.GroupBy(r => r.Kind))
            {
                PushDelivery cur = null;
                foreach (var r in group.OrderBy(r => r.DueUtc).ThenBy(r => r.Id, StringComparer.Ordinal))
                {
                    if (cur == null || r.DueUtc - cur.AtUtc >= CriticalCoalesce)
                    {
                        cur = new PushDelivery { AtUtc = r.DueUtc, Critical = true };
                        cur.Kinds.Add(r.Kind);
                        result.Add(cur);
                    }
                    cur.RequestIds.Add(r.Id);
                }
            }

            // Kinh tế: tối đa một lần mỗi ngày địa phương. Giữ việc sớm nhất; các việc sau trong ngày không báo trước giờ
            // chúng xảy ra, nên bỏ qua (người chơi thấy ở thẻ tin khi đăng nhập, D11.49).
            var economyDays = new HashSet<DateTime>();
            routine = routine.OrderBy(x => x.at).ThenBy(x => x.r.Id, StringComparer.Ordinal)
                .Where(x => x.r.Kind != PushKind.Economy || economyDays.Add(TimeZoneInfo.ConvertTimeFromUtc(x.at, zone).Date))
                .ToList();

            PushDelivery batch = null;
            DateTime batchStart = default;
            foreach (var (r, at) in routine.OrderBy(x => x.at).ThenBy(x => x.r.Id, StringComparer.Ordinal))
            {
                if (batch == null || at - batchStart >= BatchWindow)
                {
                    batch = new PushDelivery { AtUtc = at };
                    batchStart = at;
                    result.Add(batch);
                }
                if (at > batch.AtUtc) batch.AtUtc = at;
                if (!batch.Kinds.Contains(r.Kind)) batch.Kinds.Add(r.Kind);
                batch.RequestIds.Add(r.Id);
            }

            result.Sort((a, b) =>
            {
                int c = a.AtUtc.CompareTo(b.AtUtc);
                return c != 0 ? c : b.Critical.CompareTo(a.Critical);
            });
            return result;
        }
    }
}

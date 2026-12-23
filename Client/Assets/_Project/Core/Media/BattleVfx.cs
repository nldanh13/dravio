using System;
using Dravio.Core.Network;
using Dravio.Core.Procedural;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Hiệu ứng hình của trận PvE, suy ra từ sự kiện đã có trong nhật ký (GAME_FEEL_SPECS §1–2). Tuổi hiệu ứng tính
    /// bằng tick của bản phát lại, nên tạm dừng, tua và 2×/4× luôn khớp. Không đổi máu, thời điểm hay kết quả.
    /// </summary>
    public static class BattleVfx
    {
        public enum Kind { None, Hit, Skill, Counter, Heal, LifeSap }

        public const int LifeSapSkill = 4; // SKL_004 Nhựa sống
        const int BossPhaseSkill = 900;    // replay_v1: 900+ là đổi pha của boss, không phải kỹ năng
        static readonly string[] Elements = { "fire", "wood", "earth", "lightning", "water", "ice", "wind", "light", "dark" };
        public static int ElementCount => Elements.Length;
        public static string ElementId(int tint) => Elements[tint];
        public const int Neutral = 9, Green = 10, Sap = 11, White = 12, Tints = 13;
        /// <summary>Số chấm lớn nhất của một hiệu ứng.</summary>
        public const int MaxDots = 32;
        /// <summary>Rung nhẹ theo §2: 0,06 m, 120 ms, 20 Hz.</summary>
        public const float ShakeMeters = .06f, ShakeTicks = 1.2f, FlashTicks = 1f;
        const float Tau = 2 * (float)Math.PI;

        /// <summary>Màu của nguyên tố trong bảng 9 màu; không rõ nguyên tố thì dùng màu trung tính.</summary>
        public static int Tint(string element)
        {
            int i = Array.IndexOf(Elements, element);
            return i < 0 ? Neutral : i;
        }

        /// <summary>
        /// Chọn hiệu ứng. Đòn trượt hoặc bị khiên chặn hết thì không có. <paramref name="castSkill"/> là kỹ năng nguồn vừa
        /// tung, vì sự kiện hồi máu của máy chủ không ghi kỹ năng.
        /// </summary>
        public static Kind Choose(BattleReplayV1.Event ev, int castSkill)
        {
            if (ev.Amount <= 0) return Kind.None;
            if (ev.Kind == BattleReplayV1.Kind.Heal)
                return ev.Shield ? Kind.None : (ev.Skill != 0 ? ev.Skill : castSkill) == LifeSapSkill ? Kind.LifeSap : Kind.Heal;
            if (ev.Kind != BattleReplayV1.Kind.Hit || (ev.Flags & BattleReplayV1.HitMiss) != 0) return Kind.None;
            if ((ev.Flags & (BattleReplayV1.HitDot | BattleReplayV1.HitReflect)) != 0) return Kind.Hit;
            return ev.Counter ? Kind.Counter : ev.Skill > 0 && ev.Skill < BossPhaseSkill ? Kind.Skill : Kind.Hit;
        }

        /// <summary>Chỉ kỹ năng gây sát thương và đòn khắc chế mới rung.</summary>
        public static bool Shakes(Kind kind) => kind == Kind.Skill || kind == Kind.Counter;

        public static float Duration(Kind kind)
        {
            switch (kind)
            {
                case Kind.Hit: return 3.2f;
                case Kind.Skill: return 4.5f;
                case Kind.Counter: return 6f;
                case Kind.Heal: return 9f;
                case Kind.LifeSap: return 12f;
                default: return 0;
            }
        }

        /// <summary>Độ lệch camera theo trục ngang và dọc; bắt đầu và kết thúc đều ở 0.</summary>
        public static void Shake(float age, out float x, out float y)
        {
            x = y = 0;
            if (age <= 0 || age >= ShakeTicks) return;
            float fade = ShakeMeters * (1 - age / ShakeTicks);
            x = fade * Sin(Tau * 2f * age);
            y = .55f * fade * Sin(Tau * 2.6f * age);
        }

        /// <summary>Độ chớp sáng 0…1 của mục tiêu, tắt dần trong 100 ms.</summary>
        public static float Flash(float age) => age < 0 || age >= FlashTicks ? 0 : 1 - age / FlashTicks;

        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Out(float k) => 1 - (1 - k) * (1 - k);

        /// <param name="ground">Điểm chân mục tiêu.</param>
        /// <param name="chest">Điểm giữa thân mục tiêu, đã kéo về phía camera để thân không che.</param>
        /// <param name="source">Điểm giữa thân nguồn, dùng cho dòng nhựa sống.</param>
        public static void Add(VfxBuffer into, Kind kind, int tint, int seed, float age, V3 ground, V3 chest, V3 source,
            float height, V3 right, V3 up)
        {
            float life = Duration(kind);
            if (life <= 0 || age < 0 || age >= life) return;
            float k = age / life;
            if (kind == Kind.Heal || kind == Kind.LifeSap)
            {
                AddHeal(into, kind == Kind.LifeSap, k, ground, chest, source, height, right, up);
                return;
            }
            bool counter = kind == Kind.Counter;
            int shards = counter ? 9 : kind == Kind.Skill ? 7 : 5;
            float reach = counter ? .88f : kind == Kind.Skill ? .68f : .48f;
            float fade = 1 - k * k, grow = Out(k);
            float glow = reach * (.55f + .35f * grow);
            into.Add(chest, right * glow, up * glow, (counter ? .62f : .46f) * (1 - k), 0, tint);
            for (int i = 0; i < shards; i++)
            {
                float a = Tau * (i + .35f * Sin(seed * 1.7f + i * 2.3f)) / shards + seed * .9f;
                var dir = right * Cos(a) + up * Sin(a);
                var side = up * Cos(a) - right * Sin(a);
                float length = reach * (.34f - .16f * k);
                into.Add(chest + dir * (reach * (.22f + .78f * grow)), dir * length, side * (.055f * (1 - .5f * k)),
                    fade, fade * .45f, i % 3 == 2 ? White : tint);
            }
            if (counter) AddRing(into, ground, 14, .30f + .78f * grow, .055f, fade * .9f, tint);
        }

        static void AddRing(VfxBuffer into, V3 ground, int beads, float radius, float width, float alpha, int tint)
        {
            float length = radius * 2.5f / beads;
            for (int i = 0; i < beads; i++)
            {
                float a = Tau * i / beads;
                var outward = new V3(Cos(a), 0, Sin(a));
                var along = new V3(-outward.Z, 0, outward.X);
                into.Add(ground + outward * radius + V3.Up * .03f, along * length, outward * width, alpha, alpha * .4f, tint);
            }
        }

        static void AddHeal(VfxBuffer into, bool sap, float k, V3 ground, V3 chest, V3 source, float height, V3 right, V3 up)
        {
            float fade = Math.Min(1, (1 - k) * 2.2f);
            float glow = .42f + .20f * Out(k);
            into.Add(chest, right * glow, up * (glow * 1.25f), .38f * (1 - k), 0, Green);
            AddRing(into, ground, 11, .26f + .40f * Out(k), .045f, .85f * (1 - k), Green);
            // Ba dấu cộng bay lên: đọc được là hồi máu kể cả khi khó phân biệt màu.
            var middle = chest - ground;
            for (int i = 0; i < 3; i++)
            {
                float rise = k * 1.25f - i * .13f;
                if (rise <= 0) continue;
                var at = ground + middle + right * ((i - 1) * .27f + .04f * Sin(k * 9 + i)) + up * (-.35f * height + rise * (.55f + height * .6f));
                float alpha = fade * Math.Min(1, rise * 6), arm = .125f, thick = .040f;
                into.Add(at, right * arm, up * thick, alpha, alpha * .85f, i == 1 ? White : Green);
                into.Add(at, right * thick, up * arm, alpha, alpha * .85f, i == 1 ? White : Green);
            }
            if (!sap) return;
            // Nhựa sống: dòng giọt vàng lục đi vòng cung từ người hồi sang đồng đội.
            var path = chest - source;
            bool self = path.Length < .5f;
            for (int i = 0; i < 9; i++)
            {
                V3 at;
                float alpha, size = .075f + .025f * Sin(i * 2.2f);
                if (self)
                {
                    float a = Tau * (i / 9f + k * .9f);
                    at = chest + right * (.40f * Cos(a)) + up * (.40f * Sin(a) * .6f + (k - .5f) * height);
                    alpha = fade * Math.Min(1, k * 8);
                }
                else
                {
                    float f = k / .45f - i * .055f;
                    if (f <= 0 || f >= 1) continue;
                    at = source + path * f + up * (.42f * Sin(f * (float)Math.PI));
                    alpha = Math.Min(1, Math.Min(f, 1 - f) * 7);
                }
                into.Add(at, right * size, up * size, alpha, alpha * .35f, i % 3 == 0 ? White : Sap);
            }
        }
    }
}

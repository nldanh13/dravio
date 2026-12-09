namespace Dravio.Core.Media
{
    /// <summary>
    /// Ngoại hình theo độ hiếm trên thẻ và hồ sơ (EMOTIONAL_REWARD_V1 §5). Chỉ để nhìn: không đổi chỉ số, giá hay quyền.
    /// Nhãn chữ độ hiếm vẫn luôn có; ánh sáng chỉ là tín hiệu phụ (UX05 §1.4).
    /// </summary>
    public readonly struct RarityFlair
    {
        /// <summary>Chu kỳ ánh lướt qua thẻ, giây; 0 = không có.</summary>
        public readonly float SheenPeriodSeconds;
        /// <summary>Viền động chậm (Mythic).</summary>
        public readonly bool AnimatedBorder;

        public const float EpicSheenSeconds = 8f;
        public const float LegendarySheenSeconds = 6f;
        /// <summary>Thời gian một lượt ánh lướt chạy hết thẻ.</summary>
        public const float SheenSweepSeconds = 0.6f;
        /// <summary>Chu kỳ một nhịp sáng của viền động.</summary>
        public const float BorderPulseSeconds = 3f;

        public RarityFlair(float sheenPeriodSeconds, bool animatedBorder)
        {
            SheenPeriodSeconds = sheenPeriodSeconds;
            AnimatedBorder = animatedBorder;
        }

        public bool Any => SheenPeriodSeconds > 0f || AnimatedBorder;

        /// <summary>
        /// Common–Rare: chỉ viền màu. Epic: ánh lướt mỗi 8 giây. Legendary: mỗi 6 giây. Mythic: viền động chậm.
        /// Primordial đang tắt (content flag) nên không có hiệu ứng riêng. Giảm chuyển động: tắt hết, giữ màu tĩnh.
        /// </summary>
        public static RarityFlair For(string rarity, bool reducedMotion)
        {
            if (reducedMotion) return default;
            switch (rarity)
            {
                case "Epic": return new RarityFlair(EpicSheenSeconds, false);
                case "Legendary": return new RarityFlair(LegendarySheenSeconds, false);
                case "Mythic": return new RarityFlair(0f, true);
                default: return default;
            }
        }

        /// <summary>Lệch pha ổn định theo mã rồng để các thẻ trên cùng trang không lướt cùng lúc.</summary>
        public static float Phase(string id, float period)
        {
            if (period <= 0f || string.IsNullOrEmpty(id)) return 0f;
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in id) h = (h ^ c) * 16777619;
                return (h % 1000u) / 1000f * period;
            }
        }
    }
}

using System;

namespace Dravio.Core.Media
{
    /// <summary>
    /// Nhịp của lớp nở trứng (S39, EMOTIONAL_REWARD_V1 §2): hai nhịp lắc, ánh sáng bung một lần, rồng hiện, thẻ thông tin rồi
    /// hàng nút. Chỉ là hàm của thời gian nên tua nhanh là nhảy tới <see cref="Settled"/>; không biết gì về Unity.
    /// </summary>
    public static class HatchRevealPlan
    {
        public const float FirstKnock = 0.30f, SecondKnock = 0.80f, KnockSeconds = 0.38f;
        public const float Burst = 1.30f, Portrait = 1.42f, Info = 1.85f, Actions = 2.2f, Settled = 2.5f;
        /// <summary>Âm chúc mừng nối sau tiếng vỏ vỡ, đủ xa để hai âm không dính vào nhau.</summary>
        public const float CheerDelay = 0.35f;
        const float PortraitSeconds = 0.36f, SlideSeconds = 0.4f;

        static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        static float Ease(float from, float to, float t)
        {
            float k = Clamp01((t - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        static float Knock(float t, float at, float degrees)
        {
            float k = (t - at) / KnockSeconds;
            return k <= 0 || k >= 1 ? 0 : degrees * MathF.Sin(k * 4 * MathF.PI) * (1 - k);
        }

        /// <summary>Góc nghiêng của trứng (độ): đúng hai nhịp, nhịp sau mạnh hơn, giữa hai nhịp đứng yên.</summary>
        public static float Tilt(float t) => Knock(t, FirstKnock, 9) + Knock(t, SecondKnock, 13);

        /// <summary>Vết nứt hiện trong nhịp lắc thứ hai.</summary>
        public static float Crack(float t) => Ease(SecondKnock, SecondKnock + 0.2f, t);

        public static float EggScale(float t) => 0.92f + 0.08f * Ease(0, 0.2f, t) + 0.14f * Ease(Burst - 0.1f, Burst + 0.18f, t);
        public static float EggAlpha(float t) => 1 - Ease(Burst, Burst + 0.18f, t);

        /// <summary>Quầng sáng: le lói qua vết nứt, bung lúc vỏ vỡ rồi dịu lại sau lưng rồng.</summary>
        public static float Glow(float t) =>
            0.3f * Ease(SecondKnock, Burst, t) + 0.7f * Ease(Burst, Burst + 0.2f, t) - 0.3f * Ease(Portrait + 0.2f, Settled, t);

        /// <summary>Phủ sáng toàn màn: một lần, thấp và tắt dần để không chớp vào mắt.</summary>
        public static float Wash(float t) => 0.38f * Ease(Burst - 0.04f, Burst + 0.12f, t) * (1 - Ease(Burst + 0.12f, Info + 0.15f, t));

        public static float PortraitAlpha(float t) => Ease(Portrait, Portrait + 0.2f, t);

        /// <summary>Phồng từ 0,6 lên 1 và vượt nhẹ một lần.</summary>
        public static float PortraitScale(float t)
        {
            float u = Clamp01((t - Portrait) / PortraitSeconds) - 1;
            return 0.6f + 0.4f * (1 + 2.70158f * u * u * u + 1.70158f * u * u);
        }

        /// <summary>0 = rồng đứng giữa màn, 1 = đã nhường chỗ cho thẻ thông tin.</summary>
        public static float Slide(float t) => Ease(Info - 0.05f, Info - 0.05f + SlideSeconds, t);
    }
}

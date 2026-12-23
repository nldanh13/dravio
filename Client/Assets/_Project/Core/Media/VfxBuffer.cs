using Dravio.Core.Procedural;

namespace Dravio.Core.Media
{
    /// <summary>Một chấm mềm: tâm, hai bán trục, độ đậm ở tâm và ở mép, chỉ số màu trong bảng màu của nơi vẽ.</summary>
    public readonly struct VfxDot
    {
        public readonly V3 At, Right, Up;
        public readonly float Core, Edge;
        public readonly int Tint;

        public VfxDot(V3 at, V3 right, V3 up, float core, float edge, int tint)
        {
            At = at; Right = right; Up = up; Core = core; Edge = edge; Tint = tint;
        }
    }

    /// <summary>
    /// Danh sách chấm có sức chứa cố định, dùng lại mỗi khung hình nên không tạo rác. Đầy thì bỏ chấm mới,
    /// vì đây chỉ là trang trí.
    /// </summary>
    public sealed class VfxBuffer
    {
        public readonly VfxDot[] Dots;
        public int Count { get; private set; }

        public VfxBuffer(int capacity) => Dots = new VfxDot[capacity];

        public void Clear() => Count = 0;

        public void Add(V3 at, V3 right, V3 up, float core, float edge, int tint)
        {
            if (Count >= Dots.Length || core <= .004f) return;
            Dots[Count++] = new VfxDot(at, right, up, core, edge, tint);
        }
    }
}

namespace Dravio.Core.Procedural
{
    /// <summary>
    /// Người chibi low-poly (rig HUM, AN01 §1: đầu khoảng 1/4 chiều cao) cho thủ lĩnh đứng trước Nhà chính và thợ xây
    /// ở công trình đang nâng. Cao ~0,9 m, mặt hướng +z. Khóa màu: skin, cloth, cloth2, hair, hat, tool, dark.
    /// </summary>
    public static class CharacterShapes
    {
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        public static ProcMesh Leader() => Person(cape: true, helmet: false, tool: false);

        public static ProcMesh Builder() => Person(cape: false, helmet: true, tool: true);

        static ProcMesh Person(bool cape, bool helmet, bool tool)
        {
            var m = new ProcMesh();
            foreach (var sx in new[] { -1f, 1f })
            {
                m.Segment("cloth2", P(sx * 0.07f, 0.32f, 0), P(sx * 0.07f, 0.06f, 0), 0.055f, 0.05f, 5);
                m.Box("dark", P(sx * 0.07f, 0.04f, 0.03f), P(0.09f, 0.08f, 0.15f));
            }
            m.Segment("cloth", P(0, 0.3f, 0), P(0, 0.6f, 0), 0.15f, 0.12f, 7);
            foreach (var sx in new[] { -1f, 1f })
            {
                m.Segment("cloth", P(sx * 0.15f, 0.56f, 0), P(sx * 0.2f, 0.38f, 0.04f), 0.045f, 0.04f, 5);
                m.Ellipsoid("skin", P(sx * 0.2f, 0.35f, 0.05f), P(0.045f, 0.045f, 0.045f), 5, 3);
            }
            m.Ellipsoid("skin", P(0, 0.76f, 0), P(0.15f, 0.15f, 0.14f), 8, 5);
            m.Box("dark", P(-0.05f, 0.78f, 0.13f), P(0.03f, 0.04f, 0.02f));
            m.Box("dark", P(0.05f, 0.78f, 0.13f), P(0.03f, 0.04f, 0.02f));
            if (helmet)
            {
                m.Ellipsoid("hat", P(0, 0.84f, 0), P(0.16f, 0.09f, 0.16f), 8, 3);
                m.Box("hat", P(0, 0.82f, 0.12f), P(0.22f, 0.02f, 0.1f));
            }
            else m.Ellipsoid("hair", P(0, 0.83f, -0.02f), P(0.155f, 0.1f, 0.15f), 8, 3);
            if (cape) m.Sheet("cloth2", P(-0.14f, 0.6f, -0.1f), P(0.14f, 0.6f, -0.1f), P(0.18f, 0.24f, -0.16f), P(-0.18f, 0.24f, -0.16f));
            if (tool)
            {
                m.Segment("tool", P(0.2f, 0.35f, 0.05f), P(0.24f, 0.7f, 0.12f), 0.02f, 0.02f, 4);
                m.Box("dark", P(0.24f, 0.72f, 0.12f), P(0.14f, 0.07f, 0.06f), 15);
            }
            return m;
        }
    }
}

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

        // Reuse the original geometry with pivots at hips, shoulders and hand
        // for the animated builder. The demo still uses a single static mesh.
        public static V3 Hip(bool right) => P(right ? .07f : -.07f, .32f, 0);
        public static V3 Shoulder(bool right) => P(right ? .15f : -.15f, .56f, 0);
        public static V3 Hand => P(.2f, .35f, .05f);

        public static ProcMesh BuilderTorso()
        {
            var m = new ProcMesh();
            Torso(m, false, true);
            return m;
        }

        public static ProcMesh BuilderLeg()
        {
            var m = new ProcMesh { Offset = Hip(true) * -1 };
            Leg(m, true);
            return m;
        }

        public static ProcMesh BuilderArm(bool right)
        {
            var m = new ProcMesh { Offset = Shoulder(right) * -1 };
            Arm(m, right);
            return m;
        }

        public static ProcMesh BuilderTool()
        {
            var m = new ProcMesh { Offset = Hand * -1 };
            Tool(m);
            return m;
        }

        static ProcMesh Person(bool cape, bool helmet, bool tool)
        {
            var m = new ProcMesh();
            Leg(m, false);
            Leg(m, true);
            Torso(m, cape, helmet);
            Arm(m, false);
            Arm(m, true);
            if (tool) Tool(m);
            return m;
        }

        static void Leg(ProcMesh m, bool right)
        {
            var hip = Hip(right);
            m.Segment("cloth2", hip, P(hip.X, 0.06f, 0), 0.055f, 0.05f, 5);
            m.Box("dark", P(hip.X, 0.04f, 0.03f), P(0.09f, 0.08f, 0.15f));
        }

        static void Arm(ProcMesh m, bool right)
        {
            float x = right ? Hand.X : -Hand.X;
            m.Segment("cloth", Shoulder(right), P(x, 0.38f, 0.04f), 0.045f, 0.04f, 5);
            m.Ellipsoid("skin", P(x, Hand.Y, Hand.Z), P(0.045f, 0.045f, 0.045f), 5, 3);
        }

        static void Tool(ProcMesh m)
        {
            m.Segment("tool", Hand, P(0.24f, 0.7f, 0.12f), 0.02f, 0.02f, 4);
            m.Box("dark", P(0.24f, 0.72f, 0.12f), P(0.14f, 0.07f, 0.06f), 15);
        }

        static void Torso(ProcMesh m, bool cape, bool helmet)
        {
            m.Segment("cloth", P(0, 0.3f, 0), P(0, 0.6f, 0), 0.15f, 0.12f, 7);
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
        }
    }
}

using System;
using System.Collections.Generic;

namespace Dravio.Core.Procedural
{
    /// <summary>Vector 3 tối giản (không phụ thuộc Unity) cho mô hình dựng bằng code.</summary>
    public readonly struct V3
    {
        public readonly float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static readonly V3 Zero = new V3(0, 0, 0);
        public static readonly V3 Up = new V3(0, 1, 0);
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, float s) => new V3(a.X * s, a.Y * s, a.Z * s);
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public float Length => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public V3 Normalized { get { float l = Length; return l > 1e-6f ? this * (1f / l) : Up; } }
        public static V3 Lerp(V3 a, V3 b, float t) => a + (b - a) * t;
        public override string ToString() => $"({X:0.###}, {Y:0.###}, {Z:0.###})";
    }

    /// <summary>
    /// Lưới tam giác low-poly phẳng mặt (mỗi tam giác đỉnh riêng → cạnh sắc khi tính pháp tuyến) chia theo khóa
    /// màu ("wall", "roof", "main"…). Lớp Unity đổi mỗi khóa thành một submesh/vật liệu theo bảng màu.
    /// Mọi hàm dựng nhận tâm/kích thước theo mét (1 m = 1 ô lưới đảo), y hướng lên, z hướng trước.
    /// </summary>
    public sealed class ProcMesh
    {
        public readonly Dictionary<string, List<V3>> Parts = new Dictionary<string, List<V3>>();
        readonly List<string> _order = new List<string>();

        /// <summary>Khóa màu theo thứ tự xuất hiện (thứ tự submesh).</summary>
        public IReadOnlyList<string> Keys => _order;

        /// <summary>Phép biến đổi áp cho mọi đỉnh thêm vào: quay quanh trục y (độ) rồi dời.</summary>
        public float YawDeg;
        public V3 Offset = V3.Zero;

        public int TriangleCount
        {
            get { int n = 0; foreach (var p in Parts.Values) n += p.Count / 3; return n; }
        }

        V3 Xf(V3 p)
        {
            if (YawDeg != 0)
            {
                double a = YawDeg * Math.PI / 180.0;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                p = new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c);
            }
            return p + Offset;
        }

        List<V3> List(string key)
        {
            if (!Parts.TryGetValue(key, out var l))
            {
                Parts[key] = l = new List<V3>();
                _order.Add(key);
            }
            return l;
        }

        /// <summary>Tam giác a-b-c, thứ tự ngược chiều kim đồng hồ khi nhìn từ phía mặt (pháp tuyến ra ngoài).</summary>
        public void Tri(string key, V3 a, V3 b, V3 c)
        {
            var l = List(key);
            l.Add(Xf(a)); l.Add(Xf(b)); l.Add(Xf(c));
        }

        public void Quad(string key, V3 a, V3 b, V3 c, V3 d)
        {
            Tri(key, a, b, c);
            Tri(key, a, c, d);
        }

        /// <summary>
        /// Tam giác hướng ra ngoài: đổi thứ tự nếu pháp tuyến Cross(b−a, c−a) (quy ước mặt trước của Unity) quay về
        /// phía điểm trong <paramref name="inside"/>. Mọi khối kín dùng hàm này nên không phải canh chiều quấn tay.
        /// </summary>
        public void TriOut(string key, V3 a, V3 b, V3 c, V3 inside)
        {
            var n = V3.Cross(b - a, c - a);
            var mid = (a + b + c) * (1f / 3f);
            if (V3.Dot(n, mid - inside) < 0) Tri(key, a, c, b);
            else Tri(key, a, b, c);
        }

        public void QuadOut(string key, V3 a, V3 b, V3 c, V3 d, V3 inside)
        {
            TriOut(key, a, b, c, inside);
            TriOut(key, a, c, d, inside);
        }

        /// <summary>Hộp tâm <paramref name="c"/>, kích thước <paramref name="s"/>; <paramref name="yaw"/> quay riêng hộp.</summary>
        public void Box(string key, V3 c, V3 s, float yaw = 0)
        {
            float x = s.X / 2, y = s.Y / 2, z = s.Z / 2;
            V3 P(float px, float py, float pz) => c + RotY(new V3(px, py, pz), yaw);
            V3 a = P(-x, -y, -z), b = P(x, -y, -z), cc = P(x, -y, z), d = P(-x, -y, z);
            V3 e = P(-x, y, -z), f = P(x, y, -z), g = P(x, y, z), h = P(-x, y, z);
            QuadOut(key, e, h, g, f, c);     // trên
            QuadOut(key, a, b, cc, d, c);    // dưới
            QuadOut(key, a, e, f, b, c);     // sau (-z)
            QuadOut(key, d, cc, g, h, c);    // trước (+z)
            QuadOut(key, a, d, h, e, c);     // trái
            QuadOut(key, b, f, g, cc, c);    // phải
        }

        /// <summary>Mái hai dốc: đáy rộng <paramref name="w"/> (x) × sâu <paramref name="d"/> (z), cao <paramref name="h"/>, chân mái ở y = <paramref name="y"/>, hiên chìa <paramref name="overhang"/>.</summary>
        public void GableRoof(string roofKey, string gableKey, V3 c, float w, float d, float h, float overhang = 0.15f, float yaw = 0)
        {
            float x = w / 2 + overhang, z = d / 2 + overhang;
            V3 P(float px, float py, float pz) => c + RotY(new V3(px, py, pz), yaw);
            V3 l0 = P(-x, 0, -z), r0 = P(x, 0, -z), r1 = P(x, 0, z), l1 = P(-x, 0, z);
            V3 t0 = P(0, h, -z), t1 = P(0, h, z);
            var inside = c + V3.Up * (h * 0.33f);
            QuadOut(roofKey, l0, l1, t1, t0, inside);   // dốc trái
            QuadOut(roofKey, r0, t0, t1, r1, inside);   // dốc phải
            TriOut(gableKey, l0, t0, r0, inside);       // đầu hồi sau
            TriOut(gableKey, l1, r1, t1, inside);       // đầu hồi trước
            QuadOut(roofKey, l0, r0, r1, l1, inside);   // mặt dưới
        }

        /// <summary>Chóp n cạnh (mái kim tự tháp, sừng, mũ): đáy bán kính r ở c, đỉnh cao h theo hướng dir.</summary>
        public void Cone(string key, V3 c, float r, float h, int sides = 6, V3? dir = null, float startDeg = 0)
        {
            var axis = (dir ?? V3.Up).Normalized;
            Basis(axis, out var u, out var v);
            var tip = c + axis * h;
            for (int i = 0; i < sides; i++)
            {
                var p0 = Ring(c, u, v, r, i, sides, startDeg);
                var p1 = Ring(c, u, v, r, i + 1, sides, startDeg);
                var inside = c + axis * (h * 0.25f);
                TriOut(key, p0, p1, tip, inside);
                TriOut(key, p1, p0, c, inside);
            }
        }

        /// <summary>Lăng trụ/khúc thon n cạnh từ a (bán kính ra) tới b (bán kính rb), có nắp hai đầu.</summary>
        public void Segment(string key, V3 a, V3 b, float ra, float rb, int sides = 6, float startDeg = 0, bool caps = true)
        {
            var axis = (b - a).Normalized;
            Basis(axis, out var u, out var v);
            for (int i = 0; i < sides; i++)
            {
                var a0 = Ring(a, u, v, ra, i, sides, startDeg);
                var a1 = Ring(a, u, v, ra, i + 1, sides, startDeg);
                var b0 = Ring(b, u, v, rb, i, sides, startDeg);
                var b1 = Ring(b, u, v, rb, i + 1, sides, startDeg);
                var inside = (a + b) * 0.5f;
                QuadOut(key, a0, a1, b1, b0, inside);
                if (caps)
                {
                    TriOut(key, a1, a0, a, inside);
                    if (rb > 0) TriOut(key, b0, b1, b, inside);
                }
            }
        }

        /// <summary>Trụ đứng n cạnh (tháp, thùng, khúc gỗ dựng).</summary>
        public void Cylinder(string key, V3 bottom, float r, float h, int sides = 8) =>
            Segment(key, bottom, bottom + V3.Up * h, r, r, sides);

        /// <summary>Khối tròn low-poly (ê-líp) tâm c, bán trục s, chia <paramref name="lon"/> × <paramref name="lat"/>.</summary>
        public void Ellipsoid(string key, V3 c, V3 s, int lon = 8, int lat = 5, float yaw = 0)
        {
            V3 P(int i, int j)
            {
                double th = Math.PI * j / lat, ph = 2 * Math.PI * i / lon;
                var p = new V3((float)(Math.Sin(th) * Math.Cos(ph)) * s.X, (float)Math.Cos(th) * s.Y, (float)(Math.Sin(th) * Math.Sin(ph)) * s.Z);
                return c + RotY(p, yaw);
            }
            for (int j = 0; j < lat; j++)
            for (int i = 0; i < lon; i++)
            {
                V3 a = P(i, j), b = P(i + 1, j), cc = P(i + 1, j + 1), d = P(i, j + 1);
                if (j == 0) TriOut(key, a, cc, d, c);
                else if (j == lat - 1) TriOut(key, a, b, d, c);
                else QuadOut(key, a, b, cc, d, c);
            }
        }

        /// <summary>Tấm phẳng hai mặt theo đa giác lồi (cánh màng, cờ, vây).</summary>
        public void Sheet(string key, params V3[] pts)
        {
            for (int i = 1; i + 1 < pts.Length; i++)
            {
                Tri(key, pts[0], pts[i], pts[i + 1]);
                Tri(key, pts[0], pts[i + 1], pts[i]);
            }
        }

        static V3 RotY(V3 p, float yaw)
        {
            if (yaw == 0) return p;
            double a = yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c);
        }

        static void Basis(V3 axis, out V3 u, out V3 v)
        {
            var refv = Math.Abs(axis.Y) < 0.9f ? V3.Up : new V3(1, 0, 0);
            u = V3.Cross(refv, axis).Normalized;
            v = V3.Cross(axis, u).Normalized;
        }

        static V3 Ring(V3 c, V3 u, V3 v, float r, int i, int n, float startDeg)
        {
            double a = 2 * Math.PI * i / n + startDeg * Math.PI / 180.0;
            return c + u * (float)(Math.Cos(a) * r) + v * (float)(Math.Sin(a) * r);
        }

        /// <summary>Hộp bao (min, max) của mọi đỉnh.</summary>
        public (V3 min, V3 max) Bounds()
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, z1 = float.MinValue;
            foreach (var l in Parts.Values)
            foreach (var p in l)
            {
                if (p.X < x0) x0 = p.X; if (p.Y < y0) y0 = p.Y; if (p.Z < z0) z0 = p.Z;
                if (p.X > x1) x1 = p.X; if (p.Y > y1) y1 = p.Y; if (p.Z > z1) z1 = p.Z;
            }
            return (new V3(x0, y0, z0), new V3(x1, y1, z1));
        }

        /// <summary>Xuất OBJ (mỗi khóa một nhóm) để xem trước ngoài Unity.</summary>
        public string ToObj()
        {
            var sb = new System.Text.StringBuilder();
            int idx = 1;
            foreach (var k in _order)
            {
                sb.Append("g ").Append(k).Append('\n');
                var l = Parts[k];
                foreach (var p in l)
                    sb.Append("v ").Append(p.X.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(' ')
                        .Append(p.Y.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(' ')
                        .Append(p.Z.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
                for (int i = 0; i < l.Count; i += 3)
                    sb.Append("f ").Append(idx + i).Append(' ').Append(idx + i + 1).Append(' ').Append(idx + i + 2).Append('\n');
                idx += l.Count;
            }
            return sb.ToString();
        }
    }
}

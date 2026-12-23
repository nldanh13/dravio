using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Dravio.ArtReview
{
    public enum GateResult { Pass, Warn, Fail }

    public sealed class GateRow
    {
        public GateResult Result;
        public string Check, Detail;
    }

    public sealed class ArtTexture
    {
        public string Name;
        /// <summary>Cỡ ảnh gốc.</summary>
        public int Width, Height;
        public string AndroidFormat;
        public bool Readable, Embedded;
    }

    public sealed class ArtClip
    {
        public string Name;
        public bool Legacy, Loop, RootMotion;
        public float Seconds;
    }

    /// <summary>Số đo của một model, do ArtProbe đọc trong Unity. Lớp thuần để kiểm luật bằng dotnet.</summary>
    public sealed class ArtFacts
    {
        public string Path;
        public bool LinearProject = true;
        public readonly List<int> LodTris = new List<int>();
        public bool HasLodGroup;
        /// <summary>Khối bao LOD0 trong không gian của gốc model, theo tỷ lệ trong tệp (m).</summary>
        public float SizeX, SizeY, SizeZ, CenterX, CenterZ, MinY;
        /// <summary>Độ lệch lớn nhất của tỷ lệ gốc so với 1, và góc xoay gốc (độ).</summary>
        public float RootScaleError, RootTilt;
        public bool MeshReadable;
        public int Materials, MissingMaterials, BrokenShaders, SkinnedMeshes, Bones;
        public readonly List<ArtTexture> Textures = new List<ArtTexture>();
        public readonly List<ArtClip> Clips = new List<ArtClip>();
        public readonly List<string> Sockets = new List<string>();
        public readonly List<string> Scripts = new List<string>();
        public readonly List<string> LeakyScripts = new List<string>();
        public int MissingScripts, Rigidbodies, Colliders, LightsOrCameras;
        /// <summary>Tài nguyên bị chép vào nhiều nhóm.</summary>
        public readonly List<string> Duplicates = new List<string>();
        /// <summary>false khi chưa cài Addressables: mới so được giữa nhóm công trình và nhóm rồng trong thư mục Alpha.</summary>
        public bool AddressablesInstalled;
    }

    public sealed class ArtReport
    {
        public AlphaArtItem Item;
        public string Path;
        public readonly List<GateRow> Rows = new List<GateRow>();

        public bool Passed => Rows.Count > 0 && Count(GateResult.Fail) == 0;

        public int Count(GateResult result)
        {
            int n = 0;
            foreach (var row in Rows) if (row.Result == result) n++;
            return n;
        }

        public string Table()
        {
            var sb = new StringBuilder();
            sb.Append(Passed ? "PASS · " : "FAIL · ").Append(Item.Id).Append(' ').Append(Item.NameVi).Append(" · ").Append(Path)
                .Append('\n').Append(Count(GateResult.Pass)).Append(" đạt, ").Append(Count(GateResult.Warn)).Append(" cảnh báo, ")
                .Append(Count(GateResult.Fail)).Append(" lỗi\n");
            int width = 0;
            foreach (var row in Rows) width = Math.Max(width, row.Check.Length);
            foreach (var row in Rows)
                sb.Append(ArtGate.Label(row.Result)).Append(" | ").Append(row.Check.PadRight(width)).Append(" | ").Append(row.Detail).Append('\n');
            return sb.ToString();
        }
    }

    /// <summary>Luật PASS/FAIL cho art Alpha. FAIL chặn đánh dấu; WARN cần người duyệt nhìn lại.</summary>
    public static class ArtGate
    {
        public const float FootTolerance = 0.01f, CenterTolerance = 0.05f, SizeTolerance = 0.05f;

        public static string Label(GateResult result) => result == GateResult.Pass ? "PASS" : result == GateResult.Warn ? "WARN" : "FAIL";

        public static ArtReport Review(AlphaArtItem item, ArtFacts f)
        {
            var report = new ArtReport { Item = item, Path = f.Path };
            void Add(string check, GateResult result, string detail) =>
                report.Rows.Add(new GateRow { Check = check, Result = result, Detail = detail });
            void Must(string check, bool ok, string detail) => Add(check, ok ? GateResult.Pass : GateResult.Fail, detail);

            Must("Không gian màu", f.LinearProject, f.LinearProject ? "Linear" : "Dự án đang ở Gamma, đổi lại Linear trong Player Settings");
            Lods(item, f, Must);
            Must("Pivot", PivotOk(item, f), PivotText(item, f));
            Size(item, f, Must);
            Must("Tỷ lệ và hướng gốc", f.RootScaleError <= 0.001f && f.RootTilt <= 1f,
                f.RootScaleError <= 0.001f && f.RootTilt <= 1f ? "Scale 1, không xoay"
                    : "Scale gốc lệch " + N(f.RootScaleError) + ", xoay " + N(f.RootTilt) + "°. Áp transform trước khi xuất (+Z trước, +Y lên)");
            Textures(f, Must);
            Must("Read/Write của mesh", !f.MeshReadable, f.MeshReadable ? "Tắt Read/Write trong tab Model" : "Đã tắt");
            bool materials = f.Materials > 0 && f.Materials <= AlphaArtSpec.MaxMaterials && f.MissingMaterials == 0 && f.BrokenShaders == 0;
            Must("Vật liệu", materials, f.Materials + " vật liệu (tối đa " + AlphaArtSpec.MaxMaterials + ")"
                + (f.MissingMaterials > 0 ? ", " + f.MissingMaterials + " ô trống" : "") + (f.BrokenShaders > 0 ? ", " + f.BrokenShaders + " shader hỏng" : ""));
            Must("renderer.material", f.LeakyScripts.Count == 0 && f.MissingScripts == 0,
                f.LeakyScripts.Count > 0 ? "Script tạo bản sao vật liệu: " + string.Join(", ", f.LeakyScripts) + ". Dùng sharedMaterial"
                    : f.MissingScripts > 0 ? f.MissingScripts + " script bị mất" : "Không có script tạo bản sao vật liệu");
            if (f.Scripts.Count > 0) Add("Script", GateResult.Warn, "Model hiển thị không nên có script: " + string.Join(", ", f.Scripts));
            Must("Thành phần thừa", f.Rigidbodies == 0 && f.LightsOrCameras == 0,
                f.Rigidbodies + " Rigidbody, " + f.LightsOrCameras + " đèn/camera");
            if (f.Colliders > 0) Add("Collider", GateResult.Warn, f.Colliders + " collider, game sẽ bỏ khi tạo");
            Must("Trùng giữa các nhóm", f.Duplicates.Count == 0,
                f.Duplicates.Count > 0 ? "Đưa vào nhóm Shared_Common: " + string.Join(", ", f.Duplicates)
                    : f.AddressablesInstalled ? "Không có"
                    : "Không có tệp dùng chung giữa nhóm công trình và nhóm rồng. Chưa cài Addressables nên chưa so được nhóm thật");
            if (item.Kind == ArtKind.Dragon) Dragon(f, Must, Add);
            return report;
        }

        static void Lods(AlphaArtItem item, ArtFacts f, Action<string, bool, string> must)
        {
            bool ok = f.HasLodGroup && f.LodTris.Count == item.MaxTris.Length;
            var got = new List<string>();
            var max = new List<string>();
            for (int i = 0; i < f.LodTris.Count; i++)
            {
                got.Add(I(f.LodTris[i]));
                if (f.LodTris[i] <= 0 || i < item.MaxTris.Length && f.LodTris[i] > item.MaxTris[i] || i > 0 && f.LodTris[i] >= f.LodTris[i - 1]) ok = false;
            }
            foreach (int n in item.MaxTris) max.Add(I(n));
            must("Tam giác LOD0/1/2", ok, string.Join(" / ", got) + " (tối đa " + string.Join(" / ", max) + ")"
                + (f.HasLodGroup ? "" : ". Thiếu LODGroup: đặt tên mesh _LOD0, _LOD1, _LOD2"));
        }

        static bool PivotOk(AlphaArtItem item, ArtFacts f) => Math.Abs(f.MinY) <= FootTolerance && Math.Abs(f.CenterX) <= CenterTolerance
            && Math.Abs(f.CenterZ) <= CenterZTolerance(item);

        // Đầu và đuôi rồng dài khác nhau, nên pivot giữa bốn chân không trùng tâm khối bao theo trục Z.
        static float CenterZTolerance(AlphaArtItem item) => item.Kind == ArtKind.Building ? CenterTolerance : item.SizeM * 0.15f;

        static string PivotText(AlphaArtItem item, ArtFacts f) => "Đáy lệch " + N(f.MinY) + " m, tâm lệch X " + N(f.CenterX) + " m, Z " + N(f.CenterZ)
            + " m" + (PivotOk(item, f) ? "" : ". Đặt pivot ở " + (item.Kind == ArtKind.Building ? "giữa đáy công trình" : "giữa bốn chân, ngang mặt đất"));

        static void Size(AlphaArtItem item, ArtFacts f, Action<string, bool, string> must)
        {
            float measured = item.Kind == ArtKind.Building ? Math.Max(f.SizeX, f.SizeZ) : f.SizeZ;
            must("Kích thước", Math.Abs(measured - item.SizeM) <= item.SizeM * SizeTolerance,
                "Rộng " + N(f.SizeX) + " × cao " + N(f.SizeY) + " × dài " + N(f.SizeZ) + " m. "
                + (item.Kind == ArtKind.Building ? "Cạnh lớn nhất cần " + N(item.SizeM) + " m trên ô " + item.Footprint + " × " + item.Footprint
                    : "Dài theo +Z cần " + N(item.SizeM) + " m") + " (±5%)");
        }

        static void Textures(ArtFacts f, Action<string, bool, string> must)
        {
            var size = new List<string>();
            var format = new List<string>();
            foreach (var t in f.Textures)
            {
                if (t.Embedded) { format.Add(t.Name + ": đang nhúng trong FBX, bấm Extract Textures"); continue; }
                if (Math.Max(t.Width, t.Height) > AlphaArtSpec.MaxTexture) size.Add(t.Name + " " + t.Width + "×" + t.Height);
                if (t.AndroidFormat == null || !t.AndroidFormat.StartsWith("ASTC", StringComparison.Ordinal))
                    format.Add(t.Name + ": " + (t.AndroidFormat ?? "chưa đặt riêng cho Android"));
                if (t.Readable) format.Add(t.Name + ": đang bật Read/Write");
            }
            string none = f.Textures.Count == 0 ? "Không dùng texture" : null;
            must("Cỡ texture", size.Count == 0, size.Count > 0 ? "Xuất lại ảnh gốc tối đa " + AlphaArtSpec.MaxTexture + " px: " + string.Join(", ", size)
                : none ?? f.Textures.Count + " texture, đều trong " + AlphaArtSpec.MaxTexture + " px");
            must("Nén Android", format.Count == 0, format.Count > 0 ? string.Join("; ", format) : none ?? "ASTC, Read/Write tắt");
        }

        static void Dragon(ArtFacts f, Action<string, bool, string> must, Action<string, GateResult, string> add)
        {
            must("Xương LOD0", f.Bones > 0 && f.Bones <= AlphaArtSpec.MaxBones, f.Bones + " xương (tối đa " + AlphaArtSpec.MaxBones + ")");
            if (f.SkinnedMeshes != 1) add("Skinned mesh LOD0", GateResult.Warn, f.SkinnedMeshes + " mesh, nên gộp còn 1");
            var missing = new List<string>();
            foreach (string s in AlphaArtSpec.Sockets) if (!f.Sockets.Contains(s)) missing.Add(s);
            must("Socket", missing.Count == 0, missing.Count == 0 ? "Đủ " + AlphaArtSpec.Sockets.Length : "Thiếu " + string.Join(", ", missing));

            missing.Clear();
            var bad = new List<string>();
            foreach (string wanted in AlphaArtSpec.RequiredClips)
            {
                var clip = Find(f.Clips, wanted);
                if (clip == null) missing.Add(wanted);
                else if (clip.Legacy) bad.Add(wanted + " là Legacy, đổi Rig sang Generic");
                else if (clip.Seconds <= 0) bad.Add(wanted + " rỗng");
            }
            must("Clip bắt buộc", missing.Count == 0 && bad.Count == 0, missing.Count == 0 && bad.Count == 0 ? "Đủ " + string.Join(", ", AlphaArtSpec.RequiredClips)
                : (missing.Count > 0 ? "Thiếu " + string.Join(", ", missing) : "") + (missing.Count > 0 && bad.Count > 0 ? "; " : "") + string.Join("; ", bad));

            var notes = new List<string>();
            foreach (string wanted in AlphaArtSpec.LoopClips)
                if (Find(f.Clips, wanted) is ArtClip c && !c.Loop) notes.Add(wanted + " chưa bật Loop Time");
            foreach (var c in f.Clips) if (c.RootMotion) notes.Add(c.Name + " có root motion");
            if (notes.Count > 0) add("Cài đặt clip", GateResult.Warn, string.Join("; ", notes));

            missing.Clear();
            foreach (string wanted in AlphaArtSpec.LaterClips) if (Find(f.Clips, wanted) == null) missing.Add(wanted);
            if (missing.Count > 0) add("Clip làm sau", GateResult.Warn, "Chưa có " + string.Join(", ", missing));
        }

        public static ArtClip Find(List<ArtClip> clips, string wanted) => clips.Find(c => AlphaArtSpec.IsClip(c.Name, wanted));

        static readonly Regex NotCode = new Regex(@"@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'|//[^\r\n]*|/\*[\s\S]*?\*/");
        static readonly Regex MaterialCopy = new Regex(@"\.\s*materials?\b");

        /// <summary>Cùng luật với tools/check-runtime-hygiene.mjs, bỏ qua chuỗi và chú thích.</summary>
        public static bool CopiesMaterial(string source) => !string.IsNullOrEmpty(source) && MaterialCopy.IsMatch(NotCode.Replace(source, " "));

        /// <summary>Tệp được dùng ở từ hai nhóm trở lên. Khóa: nhóm; giá trị: các tệp nhóm đó kéo theo.</summary>
        public static SortedSet<string> SharedAcrossGroups(IEnumerable<KeyValuePair<string, IEnumerable<string>>> groups)
        {
            var owner = new Dictionary<string, string>(StringComparer.Ordinal);
            var shared = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var group in groups)
                foreach (string path in group.Value)
                    if (!owner.TryGetValue(path, out string first)) owner[path] = group.Key;
                    else if (first != group.Key) shared.Add(path);
            return shared;
        }

        static string N(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    }
}

using System;
using System.Collections.Generic;

namespace Dravio.ArtReview
{
    public enum ArtKind { Building, Dragon }

    /// <summary>Một model cần có cho bản Alpha.</summary>
    public sealed class AlphaArtItem
    {
        public string Id, NameVi;
        public ArtKind Kind;
        /// <summary>Cạnh ô đất (1 ô = 1 m). Rồng không chiếm ô, lưới duyệt đặt trên 2 × 2 để so cỡ.</summary>
        public int Footprint;
        /// <summary>Số tam giác tối đa của LOD0, LOD1, LOD2.</summary>
        public int[] MaxTris;
        /// <summary>Cỡ đúng trong tệp (m): cạnh ngang lớn nhất của công trình, chiều dài thân của rồng.</summary>
        public float SizeM;
        /// <summary>Màu chính và màu phụ, sRGB.</summary>
        public string Base, Accent;

        public string Folder => AlphaArtSpec.Root + (Kind == ArtKind.Building ? "Buildings/" : "Dragons/");
    }

    /// <summary>
    /// Danh sách tối thiểu và ngân sách art của bản Alpha. Số lấy từ GameData (buildings, art_assets, dragon_profiles,
    /// animation_specs); ArtReviewTests so lại để hai nơi không lệch nhau. Không dùng UnityEngine để chạy được bằng dotnet.
    /// </summary>
    public static class AlphaArtSpec
    {
        public const string Root = "Assets/_Project/Art/Alpha/";
        public const int MaxTexture = 1024;
        /// <summary>AN-D11: một skinned mesh, tối đa hai vật liệu.</summary>
        public const int MaxMaterials = 2;
        /// <summary>Rig QWL ở LOD0 (animation_specs.rigs).</summary>
        public const int MaxBones = 25;
        /// <summary>Game chừa 0,25 m mỗi bên ô đất (WorldBuilding.Rebuild: footprint - 0,5).</summary>
        public const float FootprintMargin = 0.5f;

        /// <summary>Bắt buộc cho Alpha. Tên viết thường, có thể thêm tiền tố rig: <c>QWL@idle</c>.</summary>
        public static readonly string[] RequiredClips = { "idle", "walk", "eat", "happy", "attack", "hit" };
        /// <summary>Phần còn lại của bộ dragon_full: thiếu thì chỉ cảnh báo.</summary>
        public static readonly string[] LaterClips = { "sleep", "work", "skill", "defeat", "hatch", "tired", "victory" };
        public static readonly string[] LoopClips = { "idle", "walk" };
        public static readonly string[] Sockets = { "sk_mouth", "sk_chest", "sk_ground", "sk_head_top", "sk_hit", "sk_tail_tip" };

        static readonly int[] BuildingTris = { 3000, 1200, 300 };
        static readonly int[] DragonTris = { 4500, 1800, 450 };

        public static readonly IReadOnlyList<AlphaArtItem> Items = new[]
        {
            Building("BLD_001", "Nhà chính", 5, "#E8D3A8", "#C0563B"),
            Building("BLD_003", "Tổ rồng", 3, "#CFC4E6", "#7E5BB5"),
            Building("BLD_004", "Nông trại", 3, "#E9DDB8", "#9CBF4E"),
            Building("BLD_005", "Xưởng gỗ", 3, "#C99A67", "#6E4A2A"),
            Building("BLD_006", "Mỏ đá", 3, "#B9C1C7", "#6F7A83"),
            Building("BLD_007", "Mỏ vàng", 3, "#E5D6A6", "#D9A93A"),
            Dragon("DRG_001", "Rồng Mộc", "#6B9E52", "#ABC76E"),
            Dragon("DRG_002", "Rồng Rêu", "#4B7444", "#B7C990"),
            Dragon("DRG_003", "Rồng Dương Xỉ", "#3C8B65", "#9ED6AE"),
            Dragon("DRG_004", "Rồng Nấm", "#856B9E", "#E3B6CC"),
            Dragon("DRG_005", "Rồng Cổ Thụ", "#6D6040", "#7EA65C"),
        };

        static AlphaArtItem Building(string id, string name, int footprint, string wall, string roof) => new AlphaArtItem
        {
            Id = id, NameVi = name, Kind = ArtKind.Building, Footprint = footprint, MaxTris = BuildingTris,
            SizeM = footprint - FootprintMargin, Base = wall, Accent = roof,
        };

        static AlphaArtItem Dragon(string id, string name, string body, string accent) => new AlphaArtItem
        {
            Id = id, NameVi = name, Kind = ArtKind.Dragon, Footprint = 2, MaxTris = DragonTris,
            SizeM = 1.8f, Base = body, Accent = accent,
        };

        /// <summary>Tìm theo tên tệp: <c>BLD_004.fbx</c>, <c>BLD_004_farm.prefab</c>, <c>model.building.BLD_004.fbx</c>.</summary>
        public static AlphaArtItem FromPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string file = path.Substring(path.LastIndexOf('/') + 1);
            foreach (var item in Items)
                if (file.IndexOf(item.Id, StringComparison.OrdinalIgnoreCase) >= 0) return item;
            return null;
        }

        /// <summary>
        /// So tên clip trọn từ sau dấu ngăn (<c>QWL@eat</c>, <c>Armature|eat</c>). Không so đuôi chuỗi, vì "defeat" cũng kết thúc bằng "eat".
        /// </summary>
        public static bool IsClip(string clipName, string wanted)
        {
            if (clipName == null) return false;
            int cut = clipName.LastIndexOfAny(new[] { '@', '|', ':', '/' });
            return string.Equals(clipName.Substring(cut + 1), wanted, StringComparison.OrdinalIgnoreCase);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Dravio.Core.Network
{
    public sealed class P1ActionRoute
    {
        public string Id { get; }
        public string Screen { get; }
        public string Label { get; }
        public string Feature { get; }
        public string Operation { get; }
        public string Endpoint { get; }
        public bool HasWireContract { get; }
        internal P1ActionRoute(string id, string screen, string label, string feature, string operation, string endpoint, bool hasWire)
        { Id = id; Screen = screen; Label = label; Feature = feature; Operation = operation; Endpoint = endpoint; HasWireContract = hasWire; }
    }

    public enum P1ActionBlock
    {
        None, UnknownAction, FeatureLocked, LocalNavigationOnly, MissingWireContract,
        RuntimeUnavailable, NeedTutorialCollect, NotReady, TargetMissing
    }

    // A DTO and screen action do not establish runtime support. The only
    // intersection presently executable by the reviewed local fixture is
    // TUT_009 building.collect, with the snapshot's starter farm identity.
    public static partial class P1ActionRouter
    {
        public static IReadOnlyList<P1ActionRoute> All => Array.AsReadOnly(Routes);
        public static P1ActionRoute Find(string actionId) => Routes.FirstOrDefault(r => r.Id == actionId);

        public static P1ActionBlock Check(string actionId, GameState state, bool localTutorialRoute, string targetId = null)
        {
            var route = Find(actionId);
            if (route == null) return P1ActionBlock.UnknownAction;
            if (route.Feature != "P1") return P1ActionBlock.FeatureLocked;
            if (route.Operation == "local") return P1ActionBlock.LocalNavigationOnly;
            if (!route.HasWireContract) return P1ActionBlock.MissingWireContract;
            if (route.Id != "UI_building_collect" || !localTutorialRoute)
                return P1ActionBlock.RuntimeUnavailable;
            if (state == null || !state.HasSnapshot || state.StepCount != 8 ||
                state.NextEndpoint != "building.collect") return P1ActionBlock.NeedTutorialCollect;
            if (!state.CanWrite) return P1ActionBlock.NotReady;
            var s = state.Snapshot;
            string farm = s.TutorialState.StarterFarmId;
            if (string.IsNullOrEmpty(farm) || targetId != farm ||
                !s.Buildings.Any(b => b.Id == farm && b.DefinitionId == "BLD_004"))
                return P1ActionBlock.TargetMissing;
            return P1ActionBlock.None;
        }

        public static string Reason(P1ActionBlock block)
        {
            switch (block)
            {
                case P1ActionBlock.None: return "";
                case P1ActionBlock.FeatureLocked: return "Tính năng chưa được mở trong P1.";
                case P1ActionBlock.LocalNavigationOnly: return "Điều hướng cục bộ; không có lệnh server.";
                case P1ActionBlock.MissingWireContract: return "Chưa có DTO trong vertical-slice-v1.";
                case P1ActionBlock.RuntimeUnavailable: return "Có DTO, chưa có runtime backend được duyệt.";
                case P1ActionBlock.NeedTutorialCollect: return "Bridge chỉ hỗ trợ thu hoạch đầu tiên (TUT_009).";
                case P1ActionBlock.NotReady: return "Phiên chưa sẵn sàng hoặc còn pending.";
                case P1ActionBlock.TargetMissing: return "Thiếu ID nông trại từ snapshot server.";
                default: return "Action chưa có hợp đồng được duyệt.";
            }
        }
    }
}

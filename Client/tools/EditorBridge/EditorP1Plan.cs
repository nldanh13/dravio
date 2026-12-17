using System;
using System.Linq;
using System.Text.Json;
using Dravio.Core.Network;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Named actions from the existing generated slice contract. Inputs
    // are tied to the displayed checkpoint; targets and next level are resolved
    // again from the adapter's independent, verified read model before saving.
    public static class EditorP1Plan
    {
        public static (string Endpoint, byte[] Payload) Build(TutorialReadView view, LocalP1Command command,
            LocalHatchPreview? preview = null)
        {
            if (view == null || command == null ||
                command.Check(EditorSnapshotMapper.Map(view), true, preview, view.ServerTimeMilliseconds) != LocalP1Block.None)
                throw new InvalidOperationException("Local P1 selection is stale, unavailable or outside its snapshot");
            object payload;
            switch (command.Action)
            {
                case LocalP1Action.HatchPreview:
                    payload = new { egg_id = view.Eggs.Single(e => e.Id == command.TargetId).Id };
                    break;
                case LocalP1Action.HatchStart:
                    payload = new { egg_id = preview!.EggId, slot_id = command.SlotId, preview_id = preview.PreviewId };
                    break;
                case LocalP1Action.HatchClaim:
                    payload = new { job_id = view.Jobs.Single(j => j.Id == command.TargetId).Id };
                    break;
                case LocalP1Action.CollectAll:
                    // Producers are selected and settled atomically by the server.
                    payload = new { };
                    break;
                case LocalP1Action.CollectBuilding:
                    payload = new { building_id = view.Buildings.Single(b => b.Id == command.TargetId).Id };
                    break;
                case LocalP1Action.CreateBuilding:
                    payload = new { def_id = command.DefinitionId, x = command.X, y = command.Y, rotation = command.Rotation };
                    break;
                case LocalP1Action.UpgradeBuilding:
                    var building = view.Buildings.Single(b => b.Id == command.TargetId);
                    payload = new { building_id = building.Id, target_level = building.Level + 1, target_step = 1 };
                    break;
                case LocalP1Action.ClaimQuest:
                    var quest = view.Quests.Single(q => q.Id == command.TargetId && q.PeriodId == command.PeriodId);
                    payload = new { quest_id = quest.Id, period_id = quest.PeriodId };
                    break;
                case LocalP1Action.FeedDragon:
                    payload = new { dragon_id = view.ActiveDragons.Single(d => d.Id == command.TargetId).Id,
                        food_qty = command.FoodQuantity };
                    break;
                default: throw new InvalidOperationException("Unsupported local P1 action");
            }
            return (command.Endpoint, JsonSerializer.SerializeToUtf8Bytes(payload));
        }
    }
}

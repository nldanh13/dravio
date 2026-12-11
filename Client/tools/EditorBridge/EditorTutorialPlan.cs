using System;
using System.Linq;
using System.Text.Json;
using Dravio.Integration.SliceWire;

namespace Dravio.LocalEditorBridge
{
    // Map the 11 existing steps only. Every target ID comes from the validated
    // checkpoint; no fake IDs, catalog writes, or client reward arithmetic.
    public static class EditorTutorialPlan
    {
        public static (string Endpoint, byte[] Payload) Next(TutorialReadView v, string approvedName)
        {
            if (v == null || !v.ServerReady || v.TutorialDone) throw new InvalidOperationException("No ready tutorial step");
            string Required(string? id) => !string.IsNullOrEmpty(id) ? id! : throw new InvalidOperationException("Snapshot target missing");
            var t = v.TutorialState;
            string endpoint;
            object payload;
            switch (v.CompletedSteps.Count)
            {
                case 0: endpoint = "region.profile_confirm"; payload = new { }; break;
                case 1: endpoint = "intro.complete_or_skip"; payload = new { mode = "skip" }; break;
                case 2: endpoint = "leader.create"; payload = new { name = Required(approvedName), template = "m" }; break;
                case 3: endpoint = "tutorial.find_egg"; payload = new { }; break;
                case 4:
                    endpoint = "tutorial.place_egg";
                    var egg = Required(t.StarterEggId);
                    if (!v.Eggs.Any(e => e.Id == egg)) throw new InvalidOperationException("Starter egg missing");
                    payload = new { egg_id = egg, nest_id = v.Buildings.Single(b => b.DefinitionId == "BLD_003").Id };
                    break;
                case 5:
                    endpoint = "tutorial.hatch_complete";
                    var job = Required(t.StarterHatchJobId);
                    if (!v.Jobs.Any(j => j.Id == job && j.Kind == "hatch")) throw new InvalidOperationException("Hatch job missing");
                    payload = new { job_id = job };
                    break;
                case 6: case 9:
                    endpoint = v.CompletedSteps.Count == 6 ? "tutorial.dragon_seen" : "tutorial.feed";
                    var dragon = Required(t.StarterDragonId);
                    if (!v.ActiveDragons.Any(d => d.Id == dragon)) throw new InvalidOperationException("Starter dragon missing");
                    payload = new { dragon_id = dragon };
                    break;
                case 7: endpoint = "tutorial.build_farm"; payload = new { }; break;
                case 8:
                    endpoint = "building.collect";
                    var farm = Required(t.StarterFarmId);
                    if (!v.Buildings.Any(b => b.Id == farm && b.DefinitionId == "BLD_004"))
                        throw new InvalidOperationException("Starter farm missing");
                    payload = new { building_id = farm };
                    break;
                case 10: endpoint = "tutorial.complete"; payload = new { }; break;
                default: throw new InvalidOperationException("Unsupported tutorial step");
            }
            return (endpoint, JsonSerializer.SerializeToUtf8Bytes(payload));
        }
    }
}

using Dravio.Core.Procedural;
using UnityEngine;

namespace Dravio.UI.World
{
    // Split the existing fallback builder around its joints. Meshes and
    // materials are shared. No vertex updates or new objects per frame.
    sealed class BuilderRig
    {
        readonly Transform _legL, _legR, _armL, _armR, _body, _tool;
        static Color Tint(string key) => MeshKit.Human(key, true);

        public BuilderRig(Transform root)
        {
            var parts = new System.Collections.Generic.List<MeshRenderer>(6);
            Transform Part(Transform parent, string name, string key, System.Func<ProcMesh> build, V3 at)
            {
                var t = MeshKit.Spawn(name, parent, "hum:worker:" + key, build, Tint, islandShadow: true).transform;
                parts.Add(t.GetComponent<MeshRenderer>());
                t.localPosition = new Vector3(at.X, at.Y, at.Z);
                return t;
            }
            _legL = Part(root, "LeftLeg", "leg", CharacterShapes.BuilderLeg, CharacterShapes.Hip(false));
            _legR = Part(root, "RightLeg", "leg", CharacterShapes.BuilderLeg, CharacterShapes.Hip(true));
            _body = new GameObject("Hips").transform;
            _body.SetParent(root, false);
            _body.localPosition = Vector3.up * CharacterShapes.Hip(true).Y;
            var torso = Part(_body, "Torso", "body", CharacterShapes.BuilderTorso, V3.Up * -_body.localPosition.y);
            _armL = Part(torso, "LeftArm", "left", () => CharacterShapes.BuilderArm(false), CharacterShapes.Shoulder(false));
            _armR = Part(torso, "RightArm", "right", () => CharacterShapes.BuilderArm(true), CharacterShapes.Shoulder(true));
            _tool = Part(_armR, "Hammer", "tool", CharacterShapes.BuilderTool, CharacterShapes.Hand - CharacterShapes.Shoulder(true));
            MeshKit.BatchShadow(root, parts);
        }

        public void Reset()
        {
            _legL.localRotation = _legR.localRotation = _armL.localRotation = _armR.localRotation =
                _body.localRotation = _tool.localRotation = Quaternion.identity;
        }

        public void Walk(float time)
        {
            float gait = Mathf.Cos(time * (2 * Mathf.PI / .8f));
            _legL.localRotation = Quaternion.Euler(25 * gait, 0, 0);
            _legR.localRotation = Quaternion.Euler(-25 * gait, 0, 0);
            _body.localRotation = Quaternion.Euler(5, 0, 4 * gait);
            _armL.localRotation = Quaternion.Euler(-20 * gait, 0, 0);
            _armR.localRotation = Quaternion.Euler(15 * gait - 15, 0, 0);
            _tool.localRotation = Quaternion.Euler(35, 0, 0);
        }

        // AN08 A8. Anticipation, a fast strike at 0.4 s, then a short hold
        // and recovery. The tool has its own wrist pivot.
        public void Hammer(float cycle)
        {
            float stroke = cycle < .3f ? Mathf.SmoothStep(0, -1, cycle / .3f) :
                cycle < .4f ? Mathf.SmoothStep(-1, 1, (cycle - .3f) / .1f) :
                Mathf.SmoothStep(1, 0, (cycle - .47f) / .53f);
            _body.localRotation = Quaternion.Euler(3 + 12 * stroke, 0, 0);
            _armL.localRotation = Quaternion.Euler(-15 + 15 * stroke, 0, 0);
            _armR.localRotation = Quaternion.Euler(-98 + 35 * stroke, 0, 0);
            _tool.localRotation = Quaternion.Euler(80 + 35 * stroke, 0, 0);
        }
    }
}

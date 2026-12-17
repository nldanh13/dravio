using System.Collections.Generic;
using Dravio.Core.Procedural;
using Dravio.UI.Theme;
using UnityEngine;

namespace Dravio.UI.World
{
    // Snapshot only the expressed traits supplied by the portrait owner. Unknown values
    // keep the family silhouette and element colors. Never consult unhatched data.
    internal readonly struct PortraitTraits
    {
        readonly string _body, _accent;
        readonly bool _antlers, _eyes, _tail;

        public PortraitTraits(IReadOnlyDictionary<string, string> known)
        {
            string Read(string id) => known != null && known.TryGetValue(id, out string value) ? value : null;
            _body = Read("base_color");
            _accent = Read("secondary_color");
            _antlers = Read("horn") == "variant";
            _eyes = Read("eye_color") == "variant";
            _tail = Read("tail") == "variant";
        }

        // Both expressed palettes contribute in the codominant case.
        static Color Mix(Color element, string value)
        {
            switch (value)
            {
                case "palette_a": return Color.Lerp(element, Tokens.Warning, .26f);
                case "palette_b": return Color.Lerp(element, Tokens.Info, .38f);
                case "palette_a+palette_b": return Color.Lerp(Mix(element, "palette_a"), Mix(element, "palette_b"), .5f);
                default: return element;
            }
        }

        public Color Apply(DragonModel rig, int age, Color element, Dictionary<string, Color> palette)
        {
            var coat = Mix(element, _body);
            if (_accent == "palette_a" || _accent == "palette_b" || _accent == "palette_a+palette_b")
            {
                var accent = Mix(element, _accent);
                palette["membrane"] = MeshKit.Dragon("membrane", accent);
                palette["belly"] = MeshKit.Dragon("belly", accent);
                palette["accent"] = MeshKit.Dragon("accent", accent);
            }
            if (_eyes)
            {
                palette["iris"] = Tokens.Element("wind");
                palette["eye"] = Color.Lerp(Tokens.Element("water"), Tokens.Element("dark"), .4f);
            }
            if (!_antlers && !_tail) return coat;
            palette["gem"] = Color.Lerp(Tokens.Info, Tokens.Element("wind"), .53f);
            palette["gilt"] = Tokens.Warning;
            if (_antlers)
            {
                float s = DragonShapes.HeadScale(age) * (rig.FamilyId == "FAM_003" ? 1.1f : 1);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var root = new V3(.15f * sign, .095f, -.04f) * s;
                    var elbow = new V3(.3f * sign, .185f, -.114f) * s;
                    rig.Head.Segment("gilt", root, elbow, .079f * s, .061f * s, 6);
                    rig.Head.Cone("gem", elbow, .068f * s, .19f * s, 6, new V3(.14f * sign, 1, -.45f));
                    rig.Head.Cone("horn", elbow, .045f * s, .13f * s, 5, new V3(.86f * sign, .37f, -.44f));
                }
            }
            if (_tail)
            {
                // Locate the end of the segmented tail, independent of family-specific length.
                var tip = V3.Zero;
                foreach (var p in rig.Tail.Parts["main"])
                    if (p.Z < tip.Z) tip = p;
                rig.Tail.Ellipsoid("gilt", tip, new V3(.094f, .092f, .103f), 7, 4);
                for (int i = -1; i <= 1; i++)
                    rig.Tail.Cone("gem", tip, .081f, .23f, 6, new V3(.19f * i, 1.2f * i, -1));
            }
            return coat;
        }
    }
}

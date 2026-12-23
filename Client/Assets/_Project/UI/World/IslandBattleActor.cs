#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System.Collections.Generic;
using System.Linq;
using Dravio.Core.Media;
using Dravio.Core.Network;
using Dravio.Core.Procedural;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.Domain.ViewModels;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace Dravio.UI.World
{
    public sealed partial class IslandBattleArena
    {
        sealed partial class Actor
        {
            public const int Travel = 4;
            readonly Transform _root, _body, _part, _head, _jaw, _tail, _left, _right, _burst, _charge, _ray;
            readonly Transform _orb;
            readonly DragonVisual _visual;
            readonly RectTransform _badge, _shield;
            readonly ProgressBar _hp;
            readonly Text _number;
            readonly Vector3 _spawn;
            readonly float _scale, _height;
            readonly bool _enemy, _hover;
            float _wind, _hit, _strike, _impact, _yaw;
            bool _critical, _criticalStrike, _moving;
            int _aim, _move;
            public int FallTick;
            public Vector2 BadgePosition => _badge.anchoredPosition;
            public readonly List<BattleReplayV1.Event> Moves = new List<BattleReplayV1.Event>();
            int _contact;

            public Actor(IslandBattleArena arena, SliceSnapshot read, int i, DemoReplay.Portrait portrait)
            {
                var entry = arena._playback.Replay.Entities[i];
                _spawn = Position(entry.X, entry.Y);
                _enemy = entry.Enemy;
                _root = Node((_enemy ? "Foe_" : "Dragon_") + i, arena._stage);
                _body = Node("Model", _root);
                _hover = _enemy && (entry.Ref == "ENM_003" || entry.Ref == "ENM_010" ||
                    entry.Ref == "ENM_015" || entry.Ref == "ENM_016");

                DragonModel rig = null;
                Color main = Tokens.Placeholder;
                string element = null;
                Dictionary<string, Color> accent = null;
                if (_enemy)
                {
                    rig = IslandBattleFoes.Build(entry.Ref);
                    element = IslandBattleFoes.Element(entry.Ref);
                    _scale = IslandBattleFoes.IsBoss(entry.Ref) ? .86f : .62f;
                }
                else
                {
                    int age;
                    string family;
                    if (portrait != null)
                    {
                        family = SpeciesCatalog.P1.Get(portrait.SpeciesId)?.FamilyId;
                        age = portrait.Age == AgeStage.Adult ? 2 : portrait.Age == AgeStage.Juvenile ? 1 : 0;
                        main = Tokens.Element(portrait.Element);
                        element = portrait.Element;
                    }
                    else
                    {
                        var dragon = read?.ActiveDragons?.FirstOrDefault(row => row?.Id == entry.Ref);
                        AuthoritativeIslandProjection.TryDragonPreview(read, dragon, out var appearance);
                        age = appearance?.Size == AgeSize.Small ? 0 : appearance?.Size == AgeSize.Large ? 2 : 1;
                        family = appearance?.FamilyId;
                        if (appearance != null) main = Tokens.Element(appearance.ElementId);
                        element = appearance?.ElementId;
                    }
                    _scale = age == 0 ? .53f : age == 1 ? .60f : .66f;
                    _visual = DragonVisual.Spawn(_body, family, main);
                    if (_visual == null)
                    {
                        rig = DragonShapes.Build(family, age, true);
                        if (portrait != null)
                        {
                            accent = new Dictionary<string, Color>();
                            main = new PortraitTraits(portrait.Traits).Apply(rig, age, main, accent);
                        }
                    }
                }
                CueTint = BattleVfx.Tint(element);
                _height = (_visual?.Height ?? rig.HeadTop.Y) * _scale;
                if (_visual == null)
                {
                    Color Tint(string key) => _enemy ? IslandBattleFoes.Tint(entry.Ref, key) :
                        accent != null && accent.TryGetValue(key, out var color) ? color : MeshKit.Dragon(key, main);
                    _part = arena.Part(_body, "Torso", rig.Body, Tint);
                    _head = arena.Part(_body, "Head", rig.Head, Tint, rig.HeadPivot);
                    _jaw = arena.Part(_head ?? _body, "Jaw", rig.Jaw, Tint, rig.JawPivot);
                    _tail = arena.Part(_body, "Tail", rig.Tail, Tint, rig.TailPivot);
                    _left = arena.Part(_body, "WingL", rig.WingL, Tint, rig.WingLPivot);
                    _right = arena.Part(_body, "WingR", rig.WingR, Tint, rig.WingRPivot);
                }

                BuildFlash(arena);

                Color team = _enemy ? Tokens.DangerText : Tokens.SuccessText;
                var mark = new ProcMesh();
                mark.Cylinder("shadow", V3.Zero, .66f * _scale, .008f, 24);
                Ring(mark, "team", .76f * _scale, .032f, .012f, _enemy ? 8 : 32, _enemy ? .83f : 1);
                arena.Part(_root, "Marker", mark, k => k == "team" ? team :
                    Color.Lerp(Tokens.Element("dark"), MeshKit.Nature("rock"), .25f));

                var sparks = new ProcMesh();
                for (int j = 0; j < 7; j++)
                {
                    float a = j * 2 * Mathf.PI / 7;
                    var dir = P(Mathf.Cos(a), Mathf.Sin(a), -.15f);
                    sparks.Cone(j % 2 == 0 ? "white" : "gold", dir * .24f, .067f, .32f, 4, dir);
                }
                _burst = arena.Part(_root, "Impact", sparks, k => Unlit(k == "white" ? Color.white : Tokens.Warning));
                var pulse = new ProcMesh();
                Ring(pulse, "windup", .63f, .055f, .022f, 24, .79f);
                _charge = arena.Part(_root, "Windup", pulse, k => Unlit(team));

                // A short tapered trace is visible only on a ranged contact.
                var ray = new ProcMesh();
                ray.Segment("ray", V3.Zero, P(0, 0, .65f), .015f, .05f, 5);
                ray.Segment("core", P(0, 0, .65f), P(0, 0, 1), .05f, .008f, 5);
                // The marker and health bar already show the side, so projectiles show the element.
                var trail = Color.Lerp(arena.CueColor(CueTint), Color.white, .2f);
                _ray = arena.Part(_root, "Contact", ray, k => Unlit(k == "ray" ? trail : Color.white));
                if (arena._demo)
                {
                    var bolt = new ProcMesh();
                    bolt.Ellipsoid("body", V3.Zero, P(.115f, .115f, .21f), 8, 5);
                    bolt.Cone("tail", P(0, 0, -.11f), .098f, .42f, 6, P(0, 0, -1));
                    bolt.Ellipsoid("glint", P(0, .08f, .035f), P(.061f, .051f, .125f), 6, 4);
                    _orb = arena.Part(_root, "Bolt", bolt, k => Unlit(k == "glint" ? Color.white :
                        k == "tail" ? trail : Color.Lerp(trail, Color.white, .55f)));
                    _orb.gameObject.SetActive(false);
                }

                _badge = Ui.Node("Vitals_" + i, arena._image.transform);
                var bar = Ui.Image(_badge, "Backing", Tokens.BgPanelOpaque, 4);
                Ui.Stretch(bar.rectTransform);
                _hp = Ui.Bar(_badge, "HP", team, 6);
                Ui.Stretch((RectTransform)_hp.transform, 2, 2, 2, 2);
                _shield = Ui.Image(_badge, "Shield", Tokens.Info).rectTransform;
                var badge = Ui.Image(_badge, "Side", team, _enemy ? 0 : 5);
                Ui.Place(badge.rectTransform, Ui.MiddleLeft, new Vector2(-4, 0), new Vector2(8, 8));
                if (_enemy) badge.transform.localRotation = Quaternion.Euler(0, 0, 45);
                _number = Ui.Text(_badge, "ImpactAmount", "", Tokens.TypeNumber, Color.white,
                    TextAnchor.MiddleCenter, false, FontStyle.Bold);
                _number.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1.5f, -1.5f);
                Ui.Place(_number.rectTransform, Ui.Center, Vector2.zero, new Vector2(100, 32));
                Reset();
            }

            static Color Unlit(Color c) { c.a = 0; return c; }

            public void Reset()
            {
                _wind = _strike = _hit = _impact = -100;
                _aim = -1;
                _contact = -100;
                _flashTick = -100;
                CastSkill = 0;
                _yaw = _enemy ? -105 : 105;
                _move = 0;
                FallTick = -100;
                _number.text = "";
            }

            // 1 tile = 1 unit, centred on the board. The engine emits intermediate
            // movement samples every 10 ticks, plus a final stop sample. Do not
            // stretch a one-second walk across an intervening long idle period.
            static Vector3 Position(long x, long y) => new Vector3(x * .001f - 6, 0, y * .001f - 4);

            public Vector3 Sample(BattleReplayPlayback.Unit unit, float clock, bool still)
            {
                var at = Position(unit.X, unit.Y);
                while (_move < Moves.Count && Moves[_move].Tick <= clock) _move++;
                _moving = false;
                if (!still && !unit.Defeated && _move < Moves.Count)
                {
                    var next = Moves[_move];
                    int start = Mathf.Max(_move == 0 ? 0 : Moves[_move - 1].Tick, next.Tick - 10);
                    if (clock >= start)
                    {
                        var from = _move == 0 ? _spawn : at;
                        var to = Position(next.X, next.Y);
                        var dir = to - from;
                        _moving = dir.sqrMagnitude > .0001f;
                        if (_moving) { Face(dir); _aim = -1; }
                        at = Vector3.Lerp(from, to, (clock - start) / (next.Tick - start));
                    }
                }
                return _root.localPosition = at;
            }

            void Face(Vector3 dir)
            {
                if (dir.sqrMagnitude > .0001f)
                    _yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }

            public void WindUp(BattleReplayV1.Event ev) { _wind = ev.Tick; _aim = ev.Target; }
            public void Strike(BattleReplayV1.Event ev)
            {
                _strike = ev.Tick;
                _aim = ev.Entity;
                _criticalStrike = (ev.Flags & BattleReplayV1.HitCrit) != 0;
            }

            public void Anticipate(BattleReplayV1.Event ev, float clock)
            {
                if (_contact > clock || clock - _strike < 1) return;
                _aim = ev.Entity;
                _contact = ev.Tick;
                _wind = _contact - Travel;
            }

            /// <param name="amount">Số hiện trên thanh máu; null khi màn phát lại tự vẽ số nổi.</param>
            public void Impact(BattleReplayV1.Event ev, string amount)
            {
                _impact = ev.Tick;
                bool heal = ev.Kind == BattleReplayV1.Kind.Heal;
                bool miss = (ev.Flags & BattleReplayV1.HitMiss) != 0;
                _critical = (ev.Flags & BattleReplayV1.HitCrit) != 0;
                bool shield = ev.Shield || (ev.Flags & BattleReplayV1.HitShielded) != 0;
                if (!miss && !heal && !(_orb != null && shield && ev.Amount == 0)) _hit = ev.Tick;
                if (amount == null) return;
                _number.color = miss ? Tokens.TextOnScene : shield ? Tokens.Info :
                    heal ? Tokens.SuccessText : _critical ? Tokens.Warning : Color.white;
                _number.text = amount;
            }

            public void Pose(IslandBattleArena arena, BattleReplayPlayback.Unit unit, int i, Vector2 size)
            {
                bool still = arena._still;
                float t = arena._clock;
                float phase = still ? 0 : t * (_moving ? 1.42f : .45f) + i;
                float walk = _moving ? Mathf.Abs(Mathf.Sin(phase)) : 0;
                float wind = !still && _wind > _strike
                    ? Mathf.Clamp01((t - _wind) * .40f) * Mathf.Clamp01((_wind + 10 - t) * .4f) : 0;
                float strike = still ? 0 : Mathf.Clamp01(1 - (t - _strike) / 3.7f);
                float hit = still ? 0 : Mathf.Clamp01(1 - (t - _hit) / 3.2f);
                float down = !unit.Defeated ? 0 : still ? 1 : Mathf.SmoothStep(0, 1, (t - FallTick) / 4);
                if (unit.Defeated) { phase = wind = strike = walk = 0; }
                // Sample the replay clock, including pause and rewind. No animation event changes HP or timing.
                if (_visual != null)
                {
                    if (unit.Defeated) _visual.Sample(DragonPose.Defeat, down);
                    else if (hit > 0) _visual.Sample(DragonPose.Hit, 1 - hit);
                    else if (strike > 0) _visual.Sample(DragonPose.Attack, 1 - strike);
                    else if (wind > 0) _visual.Sample(DragonPose.Windup, (t - _wind) / Travel);
                    else _visual.Sample(_moving ? DragonPose.Walk : DragonPose.Idle, t * .1f, loop: true);
                }
                if (_aim >= 0) Face(arena._actors[_aim]._root.localPosition - _root.localPosition);
                _root.localRotation = Quaternion.Euler(0, _yaw, 0);
                float rise = .09f * walk + .07f * strike + .08f * hit;
                if (_hover && !still) rise += .065f * (1 + Mathf.Sin(phase));
                _body.localScale = _scale * new Vector3(1, 1 + .025f * Mathf.Sin(phase) - .22f * down, 1);
                _body.localPosition = new Vector3(0, rise * (1 - down), .17f * strike - .07f * wind - .10f * hit);
                // Fan hovering wings out toward the camera at rest. Align the
                // body with its target while winding up and striking.
                float bank = _hover && !_moving ? -44 * (1 - Mathf.Max(wind, strike)) : 0;
                _body.localRotation = Quaternion.Euler(-9 * wind + 8 * strike - 11 * hit + 7 * down, bank,
                    4 * walk * Mathf.Sin(phase) + 22 * down);
                if (_head != null) _head.localRotation = Quaternion.Euler(-12 * wind + 11 * strike - 11 * hit + 24 * down,
                    4 * Mathf.Sin(phase) - bank * .4f, 0);
                if (_jaw != null) _jaw.localRotation = Quaternion.Euler(15 * wind + 31 * strike, 0, 0);
                if (_tail != null) _tail.localRotation = Quaternion.Euler(8 * wind, 19 * Mathf.Sin(phase), 0);
                float flap = (still ? 0 : 16 * Mathf.Sin(phase * 2)) + 26 * wind - 18 * strike - 28 * down;
                if (_left != null) _left.localRotation = Quaternion.Euler(0, 18 * strike, -flap);
                if (_right != null) _right.localRotation = Quaternion.Euler(0, -18 * strike, flap);
                _charge.gameObject.SetActive(wind > 0);
                _charge.localScale = Vector3.one * (.42f + .60f * wind);
                // Star shards mark a critical hit only; ordinary hits use the element cue.
                _burst.gameObject.SetActive(hit > 0 && _critical);
                _burst.localPosition = new Vector3(0, _height * .5f, _scale * .46f);
                _burst.rotation = arena._camera.transform.rotation;
                _burst.localScale = Vector3.one * ((1 - hit) * 1.3f + .38f);
                float distance = _aim >= 0 ? (arena._actors[_aim]._root.localPosition - _root.localPosition).magnitude : 0;
                if (_orb != null)
                {
                    bool flying = !still && !unit.Defeated && _contact > t && distance > 1;
                    _orb.gameObject.SetActive(flying);
                    if (flying)
                    {
                        float f = Mathf.Clamp01(1 - (_contact - t) / (Travel - 1));
                        float y = Mathf.Lerp(_height * .76f, arena._actors[_aim]._height * .56f, f);
                        _orb.localPosition = new Vector3(0, y + .43f * Mathf.Sin(f * Mathf.PI),
                            Mathf.Lerp(.61f, distance, f));
                        _orb.localScale = Vector3.one * (.54f + .64f * Mathf.Sin(f * Mathf.PI));
                    }
                }
                bool ranged = strike > 0 && distance > 1.95f && (_orb == null || _criticalStrike);
                _ray.gameObject.SetActive(ranged);
                if (ranged)
                {
                    _ray.localPosition = new Vector3(0, .49f, .48f);
                    _ray.localScale = new Vector3(strike, strike, distance - .48f);
                }
                PoseFlash(arena);
                Vitals(arena, unit, i, size);
            }

            void Vitals(IslandBattleArena arena, BattleReplayPlayback.Unit unit, int index, Vector2 size)
            {
                var v = arena._camera.WorldToViewportPoint(_root.position + Vector3.up * (_height + .28f));
                float width = Mathf.Min(Mathf.Clamp(size.x * .092f, 32, 75), Mathf.Max(2, size.x - 24));
                float edge = Mathf.Min(width * .5f + 12, size.x * .5f);
                var p = new Vector2(Mathf.Clamp((v.x - .5f) * size.x, edge - size.x * .5f, size.x * .5f - edge),
                    Mathf.Min(size.y * .5f - 12, (v.y - .5f) * size.y + 6));
                for (int j = 0; j < index; j++)
                {
                    var q = arena._actors[j]._badge.anchoredPosition;
                    if (Mathf.Abs(q.x - p.x) < width + 10 && Mathf.Abs(q.y - p.y) < 12)
                        p.y = q.y + 14 <= size.y * .5f - 8 ? q.y + 14 : q.y - 14;
                }
                Ui.Place(_badge, Ui.Center, p, new Vector2(width, 10));
                _hp.Set(unit.Hp01);
                _shield.gameObject.SetActive(unit.Shield > 0);
                if (unit.Shield > 0)
                    Ui.Place(_shield, Ui.BottomLeft, new Vector2(1, 1),
                        new Vector2((width - 2) * Mathf.Clamp01(unit.Shield / (float)unit.MaxHp), 3));
                float life = (arena._clock - _impact) / 8;
                _number.enabled = !arena._demo && life < 1 && !arena._still;
                if (!_number.enabled) return;
                _number.rectTransform.localScale = Vector3.one * (_critical ? 1.25f : 1);
                _number.rectTransform.anchoredPosition = new Vector2(0,
                    Mathf.Min(19 + 18 * life, size.y * .5f - p.y - _number.fontSize * .6f));
            }
        }
    }
}
#endif

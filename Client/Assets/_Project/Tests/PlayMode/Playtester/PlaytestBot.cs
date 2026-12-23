#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Dravio.Core.Navigation;
using Dravio.Core.Text;
using Dravio.Domain.Fixtures;
using Dravio.Domain.Presenters;
using Dravio.Domain.State;
using Dravio.UI.Kit;
using Dravio.UI.Navigation;
using Dravio.UI.World;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dravio.Tests.Playtester
{
    /// <summary>
    /// Bot tự chơi trong PlayMode. Chạy từ menu Dravio → Kiểm thử, không qua Test Runner.
    /// Lượt đi: tạo thủ lĩnh, 11 bước hướng dẫn, rồi mọi màn chính. Mỗi màn được đo bố cục, chụp ảnh và bấm thử,
    /// ở 16:9 và 20:9, tiếng Việt, tiếng Anh và chữ dài +40%. Cùng một lượt còn chạy bot Backend, kiểm tra dữ liệu và
    /// cổng hiệu năng. Kết quả nằm trong Client/Temp/PlaytestShots.
    /// </summary>
    public sealed class PlaytestBot
    {
        const int MaxTaps = 14;
        const float SettleSeconds = 0.6f;

        /// <summary>Không bấm: mở trình duyệt, đụng hồ sơ trên máy, hoặc chỉ đóng màn đang thử.</summary>
        static readonly Regex Untouched = new Regex(@"legal|delete|report_bug|account|campaign|quit|exit|\.top\.(back|close)$", RegexOptions.CultureInvariant);

        sealed class Pass
        {
            public string Aspect, Tag;
            public int Width, Height;
            public Lang Lang;
            public bool Long;
            public string Key => Aspect + "_" + Tag;
        }

        sealed class Shot
        {
            public string File, Title;
            public Func<IEnumerator> Open;
            public int Taps;
            public bool FreshProfile;
        }

        static readonly Pass[] Passes =
        {
            new Pass { Aspect = "16x9", Tag = "vi", Width = 1920, Height = 1080, Lang = Lang.Vi },
            new Pass { Aspect = "20x9", Tag = "vi", Width = 2400, Height = 1080, Lang = Lang.Vi },
            new Pass { Aspect = "16x9", Tag = "en", Width = 1920, Height = 1080, Lang = Lang.En },
            new Pass { Aspect = "20x9", Tag = "en", Width = 2400, Height = 1080, Lang = Lang.En },
            new Pass { Aspect = "16x9", Tag = "vi_long", Width = 1920, Height = 1080, Lang = Lang.Vi, Long = true },
            new Pass { Aspect = "20x9", Tag = "vi_long", Width = 2400, Height = 1080, Lang = Lang.Vi, Long = true },
        };

        readonly List<string> _order = new List<string>();
        readonly Dictionary<string, string> _titles = new Dictionary<string, string>();
        readonly Dictionary<string, List<string>> _results = new Dictionary<string, List<string>>();
        PlaytestStage _stage;
        Pass _pass;

        /// <summary>Menu gọi khi Unity vừa vào Play. Xong thì tự thoát Play.</summary>
        public static void Begin()
        {
            Finished = false;
            var host = new GameObject("Playtest").AddComponent<Host>();
            host.StartCoroutine(new PlaytestBot().Run());
        }

        IEnumerator Run()
        {
            yield return PlaytestStage.Safe(Everything(), e => Debug.LogError("[Playtest] Bot dừng giữa chừng: " + e));
            UnityEditor.EditorApplication.isPlaying = false;
        }

        /// <summary>
        /// Mỗi phần chạy trong coroutine riêng, để một phần hỏng không kéo theo các phần sau.
        /// </summary>
        sealed class Host : MonoBehaviour { }

        /// <summary>Phần Backend không có gì để vẽ. Màn đen dễ bị tưởng là treo nên phải hiện tiến độ.</summary>
        sealed class Banner : MonoBehaviour
        {
            float _start;
            GUIStyle _style;

            void Awake()
            {
                _start = Time.realtimeSinceStartup;
                var view = gameObject.AddComponent<Camera>();
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color(0.08f, 0.13f, 0.17f);
                view.cullingMask = 0;
            }

            void OnGUI()
            {
                if (_style == null) _style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
                _style.fontSize = Mathf.Max(14, Screen.height / 24);
                GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "Bước 1/3: bot Backend đang tua 30 ngày chơi (" +
                    PerfGate.N(Mathf.Floor(Time.realtimeSinceStartup - _start)) + " giây)\n\nLần đầu có thể mất vài phút vì phải biên dịch máy chủ.\n" +
                    "Đừng bấm nút Play. Bot tự chuyển sang duyệt màn hình và tự thoát khi xong.", _style);
            }
        }

        /// <summary>false khi Play bị dừng trước lúc có bảng tổng kết.</summary>
        public static bool Finished { get; private set; }

        static IEnumerator Drive(IEnumerator body, Action<string> crashed)
        {
            var host = new GameObject("PlaytestHost").AddComponent<Host>();
            bool done = false;
            IEnumerator Run()
            {
                yield return PlaytestStage.Safe(body, crashed);
                done = true;
            }
            host.StartCoroutine(Run());
            while (!done) yield return null;
            Object.Destroy(host.gameObject);
        }

        // ── Lượt duyệt màn hình ───────────────────────────────────────────────────

        IEnumerator Everything()
        {
            Directory.CreateDirectory(PlaytestFlags.Shots);
            var parts = new List<PlaytestPart>();
            // Một phần hỏng không chặn các phần sau. Hiệu năng chạy cuối, khi các tiến trình ngoài đã xong.
            Debug.Log("[Playtest] Bước 1/3: bot Backend và kiểm tra dữ liệu.");
            var banner = new GameObject("PlaytestBanner", typeof(Banner));
            yield return Part("Bot Backend và kiểm tra dữ liệu", parts, PlaytestBackend.Run(parts.Add));
            Object.Destroy(banner);
            Debug.Log("[Playtest] Bước 2/3: hướng dẫn và mọi màn hình, 6 lượt. Phần này lâu nhất.");
            yield return Part("Màn hình và hướng dẫn", parts, RunScreens(parts.Add));
            Debug.Log("[Playtest] Bước 3/3: cổng hiệu năng, khoảng 2 phút.");
            yield return Part("Cổng hiệu năng", parts, RunPerformance(parts.Add));

            var worst = parts.Max(p => p.Verdict);
            string summary = PlaytestPart.Summary(parts);
            string file = Path.Combine(PlaytestFlags.Shots, "TONG-KET.md");
            File.WriteAllText(file, summary + "\n" + string.Join("\n", parts.Select(p => "## " + p.Name + "\n\n" + p.Detail + "\n")));
            string message = "[Playtest] TỔNG KẾT " + worst.ToString().ToUpperInvariant() + " · " + file + "\n" + summary;
            if (worst == Verdict.Pass) Debug.Log(message); else Debug.LogWarning(message);
            Finished = true;
            UnityEditor.EditorUtility.RevealInFinder(file);
        }

        static IEnumerator Part(string name, List<PlaytestPart> parts, IEnumerator body)
        {
            string crash = null;
            yield return Drive(body, e => crash = e);
            if (crash != null) parts.Add(new PlaytestPart { Name = name, Verdict = Verdict.Fail, Note = "bot dừng giữa chừng: " + crash, Detail = crash });
        }

        IEnumerator RunScreens(Action<PlaytestPart> finished)
        {
            foreach (string old in Directory.GetFiles(PlaytestFlags.Shots, "*.png")) File.Delete(old);

            _stage = new PlaytestStage();
            foreach (var pass in Passes)
            {
                _pass = pass;
                yield return PlaytestStage.Safe(RunPass(), e => Problem("00_setup", "Chuẩn bị", e));
            }
            yield return _stage.Close();
            _stage = null;

            int failed = _order.Count(id => Passes.Any(p => Issues(id, p)?.Count > 0));
            string screenReport = Report();
            File.WriteAllText(Path.Combine(PlaytestFlags.Shots, "report.md"), screenReport);
            finished(new PlaytestPart
            {
                Name = "Màn hình và hướng dẫn", Verdict = failed == 0 ? Verdict.Pass : Verdict.Fail,
                Note = (_order.Count - failed) + "/" + _order.Count + " màn đạt", Detail = screenReport,
            });
        }

        IEnumerator RunPass()
        {
            yield return _stage.Resize(_pass.Width, _pass.Height, e => Problem("00_setup", "Chuẩn bị", e));
            ResetSettings();
            yield return Tutorial();
            foreach (var shot in MainScreens())
            {
                yield return _stage.Build(FakeIsland.Create(PlaytestStage.Start));
                yield return Visit(shot);
            }
        }

        void ResetSettings() => _stage.Apply(new SettingsValues
        {
            Lang = _pass.Lang == Lang.En ? "en" : "vi", MuteAll = true, ReplaySpeed = 1,
        }, _pass.Lang, _pass.Long);

        IEnumerable<Shot> MainScreens()
        {
            UiRoot Root() => _stage.Root;
            Shot Link(string file, string title, string link, int taps = MaxTaps) =>
                new Shot { File = file, Title = title, Taps = taps, Open = () => Go(link) };
            IEnumerator Go(string link)
            {
                if (link != null) Root().Open(link);
                yield return PlaytestStage.Wait(SettleSeconds);
                if (link == null) yield break;
                string id = DeepLink.Parse(link).ScreenId;
                bool open = Root().OpenPanelId == id || Root().StackDepth > 0 && Root().Stack[Root().StackDepth - 1].ScreenId == id;
                if (!open) throw new PlaytestException("Màn " + id + " không mở");
            }
            Shot Tab(string file, string title, string link, string tab) =>
                new Shot { File = file, Title = title, Taps = MaxTaps, FreshProfile = link.StartsWith("dragon_profile?", StringComparison.Ordinal), Open = () => Tabbed(link, tab) };
            IEnumerator Tabbed(string link, string tab)
            {
                yield return Go(link);
                yield return Press(tab);
            }

            yield return Link("01_island", "Đảo", null);
            yield return Link("02_todo", "Việc cần làm", "todo");
            yield return Tab("03_quest_main", "Nhiệm vụ chính", "quest", "quest.tab.main");
            yield return Tab("04_quest_daily", "Nhiệm vụ ngày", "quest", "quest.tab.daily");
            yield return Tab("05_quest_weekly", "Nhiệm vụ tuần", "quest", "quest.tab.weekly");
            yield return Tab("06_quest_story", "Cốt truyện", "quest", "quest.tab.story");
            yield return Link("07_bag", "Túi đồ", "bag");
            yield return Link("08_codex", "Sách rồng", "codex");
            yield return Link("09_dragon_list", "Đàn rồng", "dragon_list");
            yield return Link("10_build_catalog", "Xây", "build_catalog");
            yield return Link("11_placement", "Đặt công trình", "placement?type=BLD_005");
            yield return Tab("12_dragon_overview", "Hồ sơ rồng: tổng quan", "dragon_profile?id=DRG_A2", "dprof.tab.overview");
            yield return Tab("13_dragon_genes", "Hồ sơ rồng: gen", "dragon_profile?id=DRG_A2", "dprof.tab.genes");
            yield return Tab("14_dragon_skills", "Hồ sơ rồng: kỹ năng", "dragon_profile?id=DRG_A2", "dprof.tab.skills");
            yield return Tab("15_dragon_gear", "Hồ sơ rồng: trang bị", "dragon_profile?id=DRG_A2", "dprof.tab.gear");
            yield return Link("16_pve_map", "Bản đồ PvE", "pve");
            yield return Tab("17_pve_prep", "Chuẩn bị đội hình", "pve", "pve.prepare");
            yield return new Shot { File = "18_pve_battle", Title = "Trận đấu PvE", Taps = 4, Open = Battle };
            yield return new Shot { File = "19_pve_result", Title = "Kết quả trận", Taps = 4, Open = Result };
            yield return Link("20_settings", "Cài đặt", "settings");
            yield return Link("21_building", "Bảng công trình", "building?id=B_FARM");
            yield return Link("22_hatch", "Ấp trứng", "hatch");
            yield return Link("23_breed", "Lai tạo", "breed");
            yield return Link("24_mail", "Thư", "mail");
        }

        IEnumerator Battle()
        {
            if (_stage.Ctx.LastBattle == null)
            {
                _stage.Root.Open("pve");
                yield return PlaytestStage.Wait(SettleSeconds);
                yield return Press("pve.prepare");
                yield return Press("prep.fight");
            }
            else _stage.Root.Open("battle_replay");
            yield return PlaytestStage.Until(() => _stage.Shown("replay.arena"), 6f, "sân đấu (replay.arena)");
            yield return PlaytestStage.Wait(1.5f); // Để hiệu ứng ra đòn kịp lên ảnh.
            if (!_stage.Shown("replay.arena")) throw new PlaytestException("Trận tự kết thúc trước khi kịp chụp");
        }

        IEnumerator Result()
        {
            yield return Battle();
            yield return Press("replay.skip");
            yield return PlaytestStage.Until(() => _stage.Shown("pve_result"), 3f, "popup kết quả (pve_result)");
            yield return PlaytestStage.Wait(1.5f); // Phần thưởng hiện lần lượt.
        }

        /// <summary>Mở, đo, chụp, rồi bấm thử từng loại nút; mỗi lần bấm bắt đầu lại từ màn vừa mở.</summary>
        IEnumerator Visit(Shot shot)
        {
            Record(shot.File, shot.Title);
            _stage.TakeErrors();
            bool opened = true;
            yield return PlaytestStage.Safe(shot.Open(), e => { opened = false; Problem(shot.File, shot.Title, e); });
            foreach (string issue in PlaytestAudit.Run(_stage.Root)) Problem(shot.File, shot.Title, issue);
            Console(shot, null);
            yield return Capture(shot.File, shot.Title);
            // Bấm thử không phụ thuộc ngôn ngữ, nên chỉ làm ở lượt tiếng Việt thường.
            if (!opened || _pass.Lang != Lang.Vi || _pass.Long) yield break;

            var top = _stage.Root.LayerRoot(PlaytestAudit.Top(_stage.Root));
            var targets = top.GetComponentsInChildren<UiButton>(false).Where(b => b.Interactable)
                .Select(b => b.GetComponent<UxId>()).Where(u => u != null && !Untouched.IsMatch(u.Value ?? "legal"))
                .GroupBy(u => Regex.Replace(u.Value, @"[\[:.]?[A-Z]{1,4}_?[A-Z]?\d+\]?|\[?\d+\]?", "#"))
                .Select(g => g.First().Value)
                .OrderByDescending(id => shot.FreshProfile && id == "dprof.ov.feed")
                .Take(shot.Taps).ToArray();
            foreach (string id in targets)
            {
                // A previous tap may have preserved this dragon or switched profile mode.
                // Reopen the same active dragon for each action, including feed.
                if (shot.FreshProfile) yield return _stage.Build(FakeIsland.Create(PlaytestStage.Start));
                ResetSettings();
                _stage.Root.HideSystem();
                for (int i = 0; i < 8 && _stage.Root.CurrentDialog != null; i++) _stage.Root.CloseDialog();
                _stage.Root.CloseAllScreens();
                _stage.Root.ClosePanel();
                bool ready = true;
                yield return PlaytestStage.Safe(shot.Open(), e => { ready = false; Problem(shot.File, shot.Title, "Mở lại trước khi bấm " + id + ": " + e); });
                if (!ready) yield break;
                var button = _stage.Find(id);
                if (button == null)
                {
                    if (shot.FreshProfile) Problem(shot.File, shot.Title, "Thiếu nút khi mở lại hồ sơ: " + id);
                    continue;
                }
                PlaytestAudit.Tap(button, force: true); // Nút trong vùng cuộn vẫn bấm; che khuất đã đo ở PlaytestAudit.Run.
                yield return PlaytestStage.Wait(0.4f);
                Console(shot, id);
            }
        }

        IEnumerator Press(string id)
        {
            yield return PlaytestStage.Until(() => _stage.Shown(id), 3f, "nút " + id);
            var button = _stage.Find(id);
            var ui = button.GetComponent<UiButton>();
            if (ui != null && !ui.Interactable) throw new PlaytestException("Nút " + id + " bị khóa: " + ui.DisabledReason);
            string blocked = PlaytestAudit.Tap(button);
            if (blocked != null) throw new PlaytestException("Không bấm được " + id + ": " + blocked);
            yield return PlaytestStage.Wait(SettleSeconds);
        }

        void Console(Shot shot, string tapped)
        {
            foreach (string error in _stage.TakeErrors())
                Problem(shot.File, shot.Title, (tapped == null ? "Console: " : "Console sau khi bấm " + tapped + ": ") + error);
        }

        // ── Tạo thủ lĩnh và 11 bước hướng dẫn ─────────────────────────────────────

        IEnumerator Tutorial()
        {
            yield return _stage.Build(FakeIsland.CreateNew(PlaytestStage.Start));
            bool stuck = false;
            foreach (var step in TutorialSteps())
            {
                Record(step.File, step.Title);
                if (stuck) { Problem(step.File, step.Title, "Không tới được vì bước trước bị kẹt"); continue; }
                _stage.TakeErrors();
                yield return PlaytestStage.Safe(step.Open(), e => { stuck = true; Problem(step.File, step.Title, e); });
                Console(step, null);
                if (stuck) yield return Capture(step.File + "_stuck", step.Title);
            }
        }

        bool Has(string flag) => _stage.Ctx.State.Account.TutorialFlags.Contains(flag);

        IEnumerable<Shot> TutorialSteps()
        {
            Shot Step(string file, string title, Func<string, string, IEnumerator> run) =>
                new Shot { File = file, Title = title, Open = () => run(file, title) };
            Shot Hole(string file, string title, string flag) => Step(file, title, (f, t) => TapHole(f, t, () => Has(flag), flag));

            yield return Step("t01_region", "Hướng dẫn 1: vào đảo", (f, t) => Region(f, t));
            yield return Step("t02_intro", "Hướng dẫn 2: cập đảo", (f, t) => Intro(f, t));
            yield return Step("t03_leader", "Hướng dẫn 3: tạo thủ lĩnh", (f, t) => Leader(f, t));
            yield return Hole("t04_find_egg", "Hướng dẫn 4: tìm trứng", "egg_found");
            yield return Hole("t05_place_egg", "Hướng dẫn 5: đặt trứng", "egg_placed");
            yield return Step("t06_hatch", "Hướng dẫn 6: chờ nở", (f, t) => Hatch(f, t));
            yield return Hole("t07_dragon", "Hướng dẫn 7: gặp rồng", "dragon_1_id");
            yield return Hole("t08_build_farm", "Hướng dẫn 8: dựng nông trại", "farm_1_built");
            yield return Hole("t09_harvest", "Hướng dẫn 9: thu hoạch", "first_harvest");
            yield return Hole("t10_feed", "Hướng dẫn 10: cho ăn", "first_feed");
            yield return Step("t11_free", "Hướng dẫn 11: tự do", (f, t) => TapHole(f, t, () => _stage.Ctx.State.Account.TutorialDone, "tutorial_done"));
        }

        IEnumerator Region(string file, string title)
        {
            yield return PlaytestStage.Until(() => Has("region_ok"), 3f, "region_ok");
            yield return Snap(file, title);
        }

        IEnumerator Intro(string file, string title)
        {
            yield return PlaytestStage.Until(() => _stage.Shown("tut.skip_intro"), 8f, "nút Bỏ qua sau 3 giây");
            yield return Snap(file, title);
            yield return Press("tut.skip_intro");
            yield return PlaytestStage.Until(() => Has("intro_seen"), 3f, "intro_seen");
        }

        IEnumerator Leader(string file, string title)
        {
            yield return PlaytestStage.Until(() => _stage.Shown("leader.confirm"), 4f, "màn tạo thủ lĩnh");
            yield return PlaytestStage.Wait(SettleSeconds);
            // Bấm Xác nhận khi chưa chọn gì: phải bị chặn, không được tạo thủ lĩnh.
            PlaytestAudit.Tap(_stage.Find("leader.confirm"), force: true);
            yield return PlaytestStage.Wait(0.3f);
            if (Has("leader_created")) throw new PlaytestException("Tạo được thủ lĩnh khi chưa chọn mẫu và chưa đặt tên");
            yield return Press("leader.model_a");
            _stage.Find("leader.name").GetComponent<InputField>().text = "Bảo An";
            yield return PlaytestStage.Wait(SettleSeconds);
            yield return Snap(file, title);
            yield return Press("leader.confirm");
            yield return PlaytestStage.Until(() => Has("leader_created"), 3f, "leader_created");
            yield return PlaytestStage.Until(() => _stage.Root.StackDepth == 0, 3f, "màn tạo thủ lĩnh tự đóng");
        }

        IEnumerator Hatch(string file, string title)
        {
            yield return PlaytestStage.Until(() => _stage.Shown("tut.hole"), 6f, "vùng sáng chờ nở");
            yield return PlaytestStage.Wait(SettleSeconds);
            yield return Snap(file, title);
            _stage.Advance(TutorialPresenter.HatchSeconds);
            yield return PlaytestStage.Until(() => Has("egg_hatched"), 5f, "egg_hatched");
        }

        IEnumerator WaitForEggFocus()
        {
            float deadline = Time.realtimeSinceStartup + 8f;
            var focus = new TutorialFocus();
            var camera = _stage.Root.World.Camera;
            bool visible = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                var hole = _stage.Find("tut.hole");
                var rect = hole != null ? hole.transform as RectTransform : null;
                var point = rect != null ? RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) : Vector2.zero;
                visible = rect != null && rect.rect.width > 0 && rect.rect.height > 0 &&
                    point.x >= 0 && point.x < Screen.width && point.y >= 0 && point.y < Screen.height;
                if (focus.Ready(Time.realtimeSinceStartup, visible, camera.IsAnimating,
                    point.x, point.y, camera.Focus.x, camera.Focus.z, camera.Distance)) yield break;
                yield return null;
            }
            throw new PlaytestException(visible ? "Camera hoặc vùng sáng tìm trứng chưa ổn định sau 8 giây"
                : "Không thấy tâm vùng sáng tìm trứng trong màn hình sau 8 giây");
        }

        IEnumerator TapHole(string file, string title, Func<bool> done, string what)
        {
            if (file == "t04_find_egg") yield return WaitForEggFocus();
            else yield return PlaytestStage.Until(() => _stage.Shown("tut.hole") && !_stage.Root.World.Camera.IsAnimating, 8f, "vùng sáng của bước");
            yield return PlaytestStage.Wait(1.1f); // Lớp phủ không gửi dồn trong 1 giây.
            yield return Snap(file, title);
            // Rồng đi lại nên vùng sáng di chuyển: chạm hụt thì chạm lại như người chơi.
            string blocked = null;
            for (int i = 0; i < 3 && !done(); i++)
            {
                var hole = _stage.Find("tut.hole");
                blocked = hole == null ? "vùng sáng biến mất" : PlaytestAudit.Tap(hole);
                yield return PlaytestStage.Wait(1.2f);
            }
            if (!done()) throw new PlaytestException("Chạm vùng sáng không hoàn thành " + what + (blocked == null ? "" : " (" + blocked + ")"));
        }

        IEnumerator Snap(string file, string title)
        {
            foreach (string issue in PlaytestAudit.Run(_stage.Root)) Problem(file, title, issue);
            yield return Capture(file, title);
        }

        // ── Ảnh và báo cáo ────────────────────────────────────────────────────────

        IEnumerator Capture(string file, string title)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (image.width != _pass.Width || image.height != _pass.Height)
                    Problem(file, title, "Ảnh " + image.width + "x" + image.height + " sai cỡ, cần " + _pass.Width + "x" + _pass.Height);
                var first = image.GetPixel(0, 0);
                bool blank = true;
                for (int x = 0; x < 16 && blank; x++)
                    for (int y = 0; y < 16 && blank; y++)
                        blank = image.GetPixel(image.width * x / 16, image.height * y / 16) == first;
                if (blank) Problem(file, title, "Ảnh một màu: không vẽ được màn");
                File.WriteAllBytes(Path.Combine(PlaytestFlags.Shots, file + "_" + _pass.Key + ".png"), image.EncodeToPNG());
            }
            finally { Object.Destroy(image); }
        }

        List<string> Issues(string file, Pass pass) => _results.TryGetValue(file + "|" + pass.Key, out var list) ? list : null;

        List<string> Record(string file, string title)
        {
            if (!_titles.ContainsKey(file)) { _titles[file] = title; _order.Add(file); }
            string key = file + "|" + _pass.Key;
            if (!_results.TryGetValue(key, out var list)) _results[key] = list = new List<string>();
            return list;
        }

        void Problem(string file, string title, string issue)
        {
            var list = Record(file, title);
            if (!list.Contains(issue)) list.Add(issue);
        }

        string Report()
        {
            var sb = new StringBuilder();
            sb.Append("| Màn | Tên |");
            foreach (var p in Passes) sb.Append(' ').Append(p.Key).Append(" |");
            sb.Append("\n|---|---|").Append(string.Concat(Passes.Select(_ => "---|"))).Append('\n');
            foreach (string id in _order.OrderBy(o => o, StringComparer.Ordinal))
            {
                sb.Append("| ").Append(id).Append(" | ").Append(_titles[id]).Append(" |");
                foreach (var p in Passes)
                {
                    var list = Issues(id, p);
                    sb.Append(list == null ? " – |" : list.Count == 0 ? " PASS |" : " FAIL (" + list.Count + ") |");
                }
                sb.Append('\n');
            }
            foreach (string id in _order.OrderBy(o => o, StringComparer.Ordinal))
            {
                // Cùng một lỗi ở nhiều lượt thì ghi một dòng kèm danh sách lượt.
                var byIssue = Passes.SelectMany(p => (Issues(id, p) ?? new List<string>()).Select(i => (issue: i, pass: p.Key))).GroupBy(x => x.issue).ToArray();
                if (byIssue.Length == 0) continue;
                sb.Append("\n### ").Append(id).Append(" · ").Append(_titles[id]).Append('\n');
                foreach (var g in byIssue) sb.Append("- ").Append(g.Key).Append(" (").Append(string.Join(", ", g.Select(x => x.pass))).Append(")\n");
            }
            return sb.ToString();
        }

        // ── Cổng hiệu năng ────────────────────────────────────────────────────────

        const float IslandSeconds = 15f, BattleSeconds = 20f;

        IEnumerator RunPerformance(Action<PlaytestPart> finished)
        {
            var before = File.Exists(PlaytestFlags.PerfBaseline) ? PerfGate.Parse(File.ReadAllText(PlaytestFlags.PerfBaseline)) : new Dictionary<string, PerfRow>();
            var rows = new List<PerfRow>();
            var allocations = new StringBuilder("\nTổng byte cấp phát trên luồng chính trong từng hàm khi đo, chưa trừ nền Editor.\n");
            var problems = new List<string>();
            bool focused = true;
            _pass = Passes[1]; // 20:9 là khung rộng nhất, thấy nhiều vật thể nhất.
            _stage = new PlaytestStage();
            yield return PlaytestStage.Safe(_stage.Resize(_pass.Width, _pass.Height, problems.Add), problems.Add);
            using (var meter = new Meter())
            {
                // Cảnh trống: phần Editor tự vẽ và tự cấp phát, sẽ trừ khỏi số đo.
                var idle = new PerfSample(4096);
                Uncap();
                yield return PlaytestStage.Wait(1f);
                yield return meter.Record(idle, 2f, null);

                foreach (string tier in new[] { "low", "medium" })
                {
                    PerfRow Judge(string scene, PerfSample s) =>
                        PerfGate.Judge(scene, tier, s, idle, before.TryGetValue(scene + "/" + tier, out var old) ? old : null);
                    var island = new PerfSample(40000);
                    yield return PlaytestStage.Safe(MeasureIsland(meter, tier, island), e => problems.Add("Đảo/" + tier + ": " + e));
                    WorldAllocationSample.Stop();
                    allocations.Append("- island_zoom/").Append(tier)
                        .Append(" BuildingSync=").Append(WorldAllocationSample.Total(WorldAllocationSample.Part.BuildingSync))
                        .Append(" DragonSync=").Append(WorldAllocationSample.Total(WorldAllocationSample.Part.DragonSync))
                        .Append(" DragonUpdate=").Append(WorldAllocationSample.Total(WorldAllocationSample.Part.DragonUpdate))
                        .Append(" IslandLate=").Append(WorldAllocationSample.Total(WorldAllocationSample.Part.IslandLate)).AppendLine();
                    rows.Add(Judge("island_zoom", island));
                    focused &= island.Unfocused == 0;
                    var battle = new PerfSample(40000);
                    yield return PlaytestStage.Safe(MeasureBattle(meter, tier, battle), e => problems.Add("Trận/" + tier + ": " + e));
                    WorldAllocationSample.Stop();
                    allocations.Append("- pve_battle_4x/").Append(tier)
                        .Append(" BattleRender=").Append(WorldAllocationSample.Total(WorldAllocationSample.Part.BattleRender)).AppendLine();
                    rows.Add(Judge("pve_battle_4x", battle));
                    focused &= battle.Unfocused == 0;
                }
            }
            if (rows.Any(row => row.GcFramesPct > PerfGate.GcFramesPct))
            {
                allocations.AppendLine("\nĐo riêng sau khi chốt kết quả, không trừ nền Editor. Các mục là nhãn Profiler gần nơi cấp phát.");
                void NoTrace(string error) => allocations.AppendLine("Không đọc được mẫu CPU của Editor.");
                yield return PlaytestStage.Safe(MeasureIsland(null, "medium", null, allocations), NoTrace);
                yield return PlaytestStage.Safe(MeasureBattle(null, "medium", null, allocations), NoTrace);
            }
            problems.AddRange(_stage.TakeErrors().Select(e => "Console: " + e));
            yield return _stage.Close();
            _stage = null;

            string csv = PerfGate.CsvHeader + "\n" + string.Join("\n", rows.Select(PerfGate.Csv)) + "\n";
            File.WriteAllText(Path.Combine(PlaytestFlags.Shots, "performance.csv"), csv);
            string compared = "Có so với mốc đã lưu.";
            if (before.Count == 0)
            {
                // Lượt đo sạch đầu tiên trên máy này tự thành mốc cho các lượt sau.
                bool clean = problems.Count == 0 && focused && rows.All(r => r.Frames >= 60);
                compared = clean ? "Đã lưu lượt này làm mốc so sánh." : "Chưa lưu mốc vì lượt đo này không sạch.";
                if (clean)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(PlaytestFlags.PerfBaseline));
                    File.WriteAllText(PlaytestFlags.PerfBaseline, csv);
                }
            }
            var worst = problems.Count > 0 ? Verdict.Fail : rows.Max(r => r.Verdict);
            var perf = new PlaytestPart
            {
                Name = "Cổng hiệu năng", Verdict = worst,
                Note = "FPS thấp nhất (1% low) " + PerfGate.N(rows.Min(r => r.Low1Fps)) + ", draw call cao nhất " + rows.Max(r => r.DrawMax) + ". " + compared,
                Detail = PerfGate.Table(rows) + allocations.ToString() + string.Concat(problems.Select(p => "- FAIL: " + p + "\n")) +
                    "\nMáy đo: " + SystemInfo.graphicsDeviceName + ", " + SystemInfo.processorType + ". " + compared +
                    " Số đo trong Editor trên PC chỉ để chặn thụt lùi, không thay cho đo trên điện thoại.\n",
            };
            File.WriteAllText(Path.Combine(PlaytestFlags.Shots, "performance.md"), perf.Detail);
            finished(perf);
        }

        /// <summary>Bỏ trần khung hình, nếu không mọi máy đều báo đúng 30 FPS.</summary>
        static void Uncap()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        void PerfSettings(string tier)
        {
            _stage.Apply(new SettingsValues { Lang = "vi", MuteAll = true, Quality = tier, Fps = 60, AutoPerformance = false, ReplaySpeed = 4 }, Lang.Vi, false);
            Uncap();
        }

        /// <summary>Đảo mẫu có 7 công trình; thêm 5 để đạt 12, ở ô trống của vùng đã mở.</summary>
        static IslandState BusyIsland()
        {
            var s = FakeIsland.Create(PlaytestStage.Start);
            var spots = new[] { ("BLD_004", 21, 30), ("BLD_005", 38, 30), ("BLD_010", 25, 43), ("BLD_007", 44, 37), ("BLD_011", 44, 31) };
            for (int i = 0; i < spots.Length; i++)
            {
                var (type, x, y) = spots[i];
                var level = P1Rules.Default.Buildings.Get(type).Level(4);
                s.Buildings.Add(new BuildingState
                {
                    Id = "B_QA_" + (char)('A' + i), TypeId = type, Level = 4, X = x, Y = y,
                    RatePerHourMilli = (long)Math.Round(level.RatePerHour * 1000), BufferCap = level.Capacity, LastSettledAt = PlaytestStage.Start - 3600,
                });
            }
            return s;
        }

        // Separate short pass: enabling the CPU profiler and inspecting samples
        // must not contribute to FPS, allocation counters or the saved baseline.
        static IEnumerator TraceGc(string scene, StringBuilder output, Action drive, Func<bool> stop)
        {
            bool previous = UnityEngine.Profiling.Profiler.enabled;
            int first, last;
            try
            {
                if (!previous) UnityEngine.Profiling.Profiler.enabled = true;
                for (int i = 0; i < 6; i++) yield return null;
                first = UnityEditorInternal.ProfilerDriver.lastFrameIndex + 1;
                for (int i = 0; i < 64 && (stop == null || !stop()); i++)
                {
                    drive?.Invoke();
                    yield return null;
                }
                last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
            }
            finally
            {
                if (!previous) UnityEngine.Profiling.Profiler.enabled = false;
            }
            var totals = new Dictionary<string, long>();
            int frames = 0;
            var parents = new Stack<(int end, int index)>();
            for (int f = Math.Max(first, last - 63); f <= last; f++)
            {
                using var data = UnityEditorInternal.ProfilerDriver.GetRawFrameDataView(f, 0);
                if (!data.valid) continue;
                frames++;
                int alloc = data.GetMarkerId("GC.Alloc");
                if (alloc < 0) continue;
                parents.Clear();
                int count = data.sampleCount;
                for (int i = 0; i < count; i++)
                {
                    while (parents.Count > 0 && parents.Peek().end <= i) parents.Pop();
                    if (data.GetSampleMarkerId(i) == alloc && data.GetSampleMetadataCount(i) > 0)
                    {
                        long bytes = data.GetSampleMetadataAsLong(i, 0);
                        // Only CPU marker names, no stacks, file paths or player data.
                        string key = "";
                        int depth = 0;
                        foreach (var parent in parents)
                        {
                            string name = data.GetSampleName(parent.index);
                            if (string.IsNullOrEmpty(name) || name.Length > 128 || name.IndexOfAny(UnsafeMarker) >= 0) continue;
                            key = depth == 0 ? name : name + " > " + key;
                            if (++depth == 3) break;
                        }
                        if (depth == 0) key = "(unknown)";
                        totals.TryGetValue(key, out long current);
                        totals[key] = current + bytes;
                    }
                    int children = data.GetSampleChildrenCountRecursive(i);
                    if (children > 0) parents.Push((i + children + 1, i));
                }
            }
            output.Append("\n### GC.Alloc · ").Append(scene).Append(" · ").Append(frames).AppendLine(" khung, luồng chính");
            if (totals.Count == 0) output.AppendLine("Không có mẫu GC.Alloc đọc được. Không suy ra GC bằng 0.");
            foreach (var pair in totals.OrderByDescending(p => p.Value).Take(10))
                output.Append("- ").Append(pair.Key).Append(" · ").Append(pair.Value).AppendLine(" B");
        }

        static readonly char[] UnsafeMarker = { '/', '\\', '\n', '\r', '@' };

        IEnumerator MeasureIsland(Meter meter, string tier, PerfSample sample, StringBuilder trace = null)
        {
            PerfSettings(tier);
            yield return _stage.Build(BusyIsland());
            yield return PlaytestStage.Wait(3f); // Bỏ phần nạp model và dựng shader.
            Uncap();
            var camera = _stage.Root.World.Camera;
            var centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
            float zoom = 1;
            Action drive = () =>
            {
                // Vào sát rồng rồi ra gần toàn đảo, một vòng khoảng 5 giây; dừng trước ngưỡng mở bản đồ quần đảo.
                if (camera.Distance <= 32f) zoom = 1; else if (camera.Distance >= 205f) zoom = -1;
                camera.ZoomAt(centre, Mathf.Exp(zoom * 0.8f * Mathf.Min(0.05f, Time.unscaledDeltaTime)));
            };
            if (trace != null) yield return TraceGc("island_zoom/medium", trace, drive, null);
            else yield return meter.Record(sample, IslandSeconds, drive);
        }

        IEnumerator MeasureBattle(Meter meter, string tier, PerfSample sample, StringBuilder trace = null)
        {
            PerfSettings(tier);
            yield return _stage.Build(FakeIsland.Create(PlaytestStage.Start));
            // Mỗi trận 4x chỉ dài vài giây: phát lại tới khi đủ thời gian đo.
            float end = Time.realtimeSinceStartup + 120f;
            float measured = 0;
            while (measured < BattleSeconds && Time.realtimeSinceStartup < end)
            {
                _stage.Root.CloseAllScreens();
                for (int i = 0; i < 8 && _stage.Root.CurrentDialog != null; i++) _stage.Root.CloseDialog();
                if (_stage.Ctx.LastBattle == null)
                {
                    _stage.Root.Open("pve");
                    yield return PlaytestStage.Wait(SettleSeconds);
                    yield return Press("pve.prepare");
                    PlaytestAudit.Tap(_stage.Find("prep.fight"), force: true);
                }
                else _stage.Root.Open("battle_replay");
                yield return PlaytestStage.Until(() => _stage.Shown("replay.arena"), 6f, "sân đấu (replay.arena)");
                PlaytestAudit.Tap(_stage.Find("replay.speed.4"), force: true);
                yield return PlaytestStage.Wait(0.5f);
                Uncap();
                float start = Time.realtimeSinceStartup;
                var arena = _stage.Find("replay.arena");
                // Dừng ngay khi trận xong để không đo nhầm popup kết quả.
                bool Stopped() => arena == null || !arena.isActiveAndEnabled || _stage.Root.CurrentDialog != null;
                if (trace != null)
                {
                    yield return TraceGc("pve_battle_4x/medium", trace, null, Stopped);
                    yield break;
                }
                yield return meter.Record(sample, BattleSeconds - measured, null, Stopped);
                measured += Time.realtimeSinceStartup - start;
            }
            if (measured < 5f) throw new PlaytestException("Chỉ đo được " + PerfGate.N(measured) + " giây trận đấu");
        }

        /// <summary>Bộ đếm của Unity theo M-11 và M-12. Vòng ghi không cấp phát.</summary>
        sealed class Meter : IDisposable
        {
            ProfilerRecorder _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            ProfilerRecorder _draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            ProfilerRecorder _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            ProfilerRecorder _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            ProfilerRecorder _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");

            static long Read(ProfilerRecorder r) => r.Valid ? r.LastValue : 0;

            public IEnumerator Record(PerfSample s, float seconds, Action drive, Func<bool> stop = null)
            {
                GC.Collect();
                yield return null; yield return null; yield return null; // Khung chứa GC.Collect không được tính.
                if (drive != null || stop != null)
                {
                    if (s.Count == 0) WorldAllocationSample.Begin();
                    else WorldAllocationSample.Resume();
                }
                float end = Time.realtimeSinceStartup + seconds;
                while (Time.realtimeSinceStartup < end && !s.Full && (stop == null || !stop()))
                {
                    drive?.Invoke();
                    yield return null;
                    int i = s.Count++;
                    s.Ms[i] = Time.unscaledDeltaTime * 1000.0;
                    s.Gc[i] = Read(_gc);
                    s.Draw[i] = Read(_draw);
                    s.Batches[i] = Read(_batches);
                    s.SetPass[i] = Read(_setPass);
                    s.Triangles[i] = Read(_triangles);
                    if (!Application.isFocused) s.Unfocused++;
                }
                WorldAllocationSample.Stop();
            }

            public void Dispose()
            {
                WorldAllocationSample.Stop();
                _gc.Dispose(); _draw.Dispose(); _batches.Dispose(); _setPass.Dispose(); _triangles.Dispose();
            }
        }
    }
}
#endif

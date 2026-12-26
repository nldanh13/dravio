using System;
using WingsToLight.Core.Text;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;

namespace WingsToLight.Domain.Presenters
{
    /// <summary>
    /// Cài đặt (S55, H06 §8, UX08 E6): 8 tab dọc, dòng 72 dp, đổi có hiệu lực ngay, không nút Lưu.
    /// Chỉ dựng view-model; lưu và áp (âm lượng, khung hình, cỡ chữ, ngôn ngữ) ở lớp UI.
    /// </summary>
    public static class SettingsPresenter
    {
        public const string ReportEndpoint = "UI_settings_report_bug";
        public const int ReportMinChars = 10;
        public const int SliderStep = 10;

        public static readonly string[] Tabs = { "audio", "display", "access", "notify", "lang", "account", "support", "legal" };
        public static readonly int[] TextScales = { 100, 125, 150, 200 };
        /// <summary>Cỡ giao diện; nút nhỏ nhất ở 75% vẫn ~36 dp, chữ vẫn phóng riêng ở Trợ năng.</summary>
        public static readonly int[] UiScales = { 75, 85, 100 };

        public static SettingsScreenVM Screen(SettingsValues v, string tab, IslandState s, string uid, string appVersion,
            string dataVersion, bool lowEndDevice, Lang lang)
        {
            if (Array.IndexOf(Tabs, tab) < 0) tab = Tabs[0];
            var vm = new SettingsScreenVM
            {
                Tab = tab,
                FooterText = Loc.Format("ui.set.footer", lang, ("app", appVersion), ("data", dataVersion)),
                UpdateText = s.RecommendedUpdate ? Loc.Get("ui.set.update", lang) : null,
            };
            foreach (var t in Tabs)
                vm.Tabs.Add(new TabVM { Id = t, LabelText = Loc.Get("ui.set.tab." + t, lang), Selected = t == tab });

            var rows = vm.Rows;
            switch (tab)
            {
                case "audio":
                    rows.Add(Slider("settings.audio.music", "music", "ui.set.music", v.Music, !v.MuteAll, lang));
                    rows.Add(Slider("settings.audio.sfx", "sfx", "ui.set.sfx", v.Sfx, !v.MuteAll, lang));
                    rows.Add(Slider("settings.audio.voice", "voice", "ui.set.voice", v.Voice, !v.MuteAll, lang));
                    // Rung là bật/tắt: Android phát theo hằng số hệ thống, không có mức mạnh nhẹ để kéo.
                    rows.Add(Toggle("settings.audio.vibration", "vibration", "ui.set.vibration", v.Vibration, lang));
                    rows.Add(Toggle("settings.audio.mute_all", "mute_all", "ui.set.mute_all", v.MuteAll, lang));
                    break;
                case "display":
                {
                    var q = Choice("settings.display.quality", "quality", "ui.set.quality", lang,
                        new[] { "auto", "low", "medium", "high" }, v.Quality, "ui.set.quality.");
                    if (v.Quality == "high" && lowEndDevice) q.WarningText = Loc.Get("ui.set.quality.warn", lang);
                    rows.Add(q);
                    int uiPct = Array.IndexOf(UiScales, v.UiScalePct) >= 0 ? v.UiScalePct : SettingsDefaults.UiScalePct;
                    var ui = Choice("settings.display.ui_scale", "ui_scale", "ui.set.ui_scale", lang,
                        Array.ConvertAll(UiScales, x => x.ToString()), uiPct.ToString(), null);
                    foreach (var o in ui.Options) o.LabelText += "%";
                    ui.DescText = Loc.Get("ui.set.ui_scale.desc", lang);
                    rows.Add(ui);
                    var fps = Choice("settings.display.fps", "fps", "ui.set.fps", lang, new[] { "30", "60" }, v.Fps.ToString(), null);
                    if (v.BatterySaver)
                    {
                        fps.Enabled = false;
                        fps.DisabledReasonText = Loc.Get("ui.set.fps.battery", lang);
                    }
                    rows.Add(fps);
                    var bat = Toggle("settings.display.battery_saver", "battery_saver", "ui.set.battery", v.BatterySaver, lang);
                    bat.DescText = Loc.Get("ui.set.battery.desc", lang);
                    rows.Add(bat);
                    var auto = Toggle("settings.display.auto_performance", "auto_performance", "ui.set.auto_perf", v.AutoPerformance, lang);
                    auto.DescText = Loc.Get("ui.set.auto_perf.desc", lang);
                    rows.Add(auto);
                    break;
                }
                case "access":
                {
                    var ts = Choice("settings.access.text_scale", "text_scale", "ui.set.text_scale", lang,
                        Array.ConvertAll(TextScales, x => x.ToString()), v.TextScalePct.ToString(), null);
                    foreach (var o in ts.Options) o.LabelText += "%";
                    ts.DescText = Loc.Get("ui.set.text_scale.sample", lang);
                    rows.Add(ts);
                    rows.Add(Toggle("settings.access.high_contrast", "high_contrast", "ui.set.high_contrast", v.HighContrast, lang));
                    rows.Add(Toggle("settings.access.reduce_motion", "reduce_motion", "ui.set.reduce_motion", v.ReduceMotion, lang));
                    var cb = Toggle("settings.access.colorblind", "colorblind", "ui.set.colorblind", v.Colorblind, lang);
                    cb.DescText = Loc.Get("ui.set.colorblind.desc", lang);
                    rows.Add(cb);
                    rows.Add(Toggle("settings.access.vibration", "vibration", "ui.set.vibration", v.Vibration, lang));
                    break;
                }
                case "notify":
                    rows.Add(Toggle("settings.notify.push_master", "push_master", "ui.set.push_master", v.PushMaster, lang));
                    foreach (var (key, on) in new[]
                             {
                                 ("economy", v.PushEconomy), ("hatch", v.PushHatch), ("evolve", v.PushEvolve), ("quest", v.PushQuest),
                                 ("research", v.PushResearch), ("event", v.PushEvent),
                             })
                    {
                        var r = Toggle("settings.notify.push." + key, "push." + key, "ui.set.push." + key, on, lang);
                        if (!v.PushMaster)
                        {
                            r.Enabled = false;
                            r.DisabledReasonText = Loc.Get("ui.set.push.master_off", lang);
                        }
                        rows.Add(r);
                    }
                    foreach (var (key, on) in new[] { ("attack", v.PushAttack), ("rally", v.PushRally) })
                    {
                        var r = Toggle("settings.notify.push." + key, "push." + key, "ui.set.push." + key, on, lang);
                        r.DescText = Loc.Get("ui.set.push.critical.desc", lang);
                        if (!v.PushMaster)
                        {
                            r.Enabled = false;
                            r.DisabledReasonText = Loc.Get("ui.set.push.master_off", lang);
                        }
                        rows.Add(r);
                    }
                    rows.Add(new SettingRowVM { UxId = "settings.notify.quiet", Key = "quiet", Kind = SettingKind.Note, LabelText = Loc.Get("ui.set.push.quiet", lang) });
                    break;
                case "lang":
                {
                    string cur = string.IsNullOrEmpty(v.Lang) ? (lang == Lang.Vi ? "vi" : "en") : v.Lang;
                    rows.Add(Choice("settings.lang.lang", "lang", "ui.set.lang", lang, new[] { "vi", "en" }, cur, "ui.set.lang."));
                    break;
                }
                case "account":
                    rows.Add(new SettingRowVM
                    {
                        UxId = "settings.account", Key = "account", Kind = SettingKind.Link, LabelText = Loc.Get("ui.set.account", lang),
                        DescText = Loc.Get("ui.set.account.desc", lang), Target = "account_view",
                    });
                    rows.Add(DeleteAccount("settings.account.delete", lang));
                    break;
                case "support":
                    rows.Add(new SettingRowVM
                    {
                        UxId = "settings.support.player_id", Key = "player_id", Kind = SettingKind.Info, LabelText = Loc.Get("ui.set.player_id", lang),
                        ValueText = LeaderPresenter.ShortUid(uid), CopyText = uid, ButtonText = Loc.Get("ui.set.copy", lang),
                    });
                    rows.Add(new SettingRowVM
                    {
                        UxId = "settings.support.report_bug", Key = "report_bug", Kind = SettingKind.Button, LabelText = Loc.Get("ui.set.report", lang),
                        DescText = Loc.Get("ui.set.report.desc", lang), ButtonText = Loc.Get("ui.set.report.open", lang),
                        Enabled = s.Online, DisabledReasonText = s.Online ? null : Loc.Get("ui.reason.offline", lang),
                    });
                    rows.Add(DeleteAccount("settings.support.delete_account", lang));
                    rows.Add(Unavailable("settings.support.faq", "faq", "ui.set.faq", lang));
                    rows.Add(Unavailable("settings.support.community", "community", "ui.set.community", lang));
                    break;
                default:
                    rows.Add(Link("settings.legal.tos", "tos", "ui.set.tos", "legal?doc=terms", lang));
                    rows.Add(Link("settings.legal.privacy", "privacy", "ui.set.privacy", "legal?doc=privacy", lang));
                    rows.Add(Unavailable("settings.legal.licenses", "licenses", "ui.set.licenses", lang));
                    break;
            }
            return vm;
        }

        static SettingRowVM Slider(string ux, string key, string labelKey, int value, bool enabled, Lang lang) => new SettingRowVM
        {
            UxId = ux, Key = key, Kind = SettingKind.Slider, LabelText = Loc.Get(labelKey, lang), Value = value,
            ValueText = value.ToString(), Enabled = enabled,
            DisabledReasonText = enabled ? null : Loc.Get("ui.set.muted", lang),
        };

        static SettingRowVM Toggle(string ux, string key, string labelKey, bool on, Lang lang) => new SettingRowVM
        {
            UxId = ux, Key = key, Kind = SettingKind.Toggle, LabelText = Loc.Get(labelKey, lang), On = on,
            StateText = Loc.Get(on ? "ui.set.on" : "ui.set.off", lang),
        };

        static SettingRowVM Choice(string ux, string key, string labelKey, Lang lang, string[] ids, string selected, string optionKeyPrefix)
        {
            var r = new SettingRowVM { UxId = ux, Key = key, Kind = SettingKind.Choice, LabelText = Loc.Get(labelKey, lang) };
            foreach (var id in ids)
                r.Options.Add(new SettingOptionVM
                {
                    Id = id, LabelText = optionKeyPrefix != null ? Loc.Get(optionKeyPrefix + id, lang) : id, Selected = id == selected,
                });
            return r;
        }

        static SettingRowVM Link(string ux, string key, string labelKey, string target, Lang lang) => new SettingRowVM
        {
            UxId = ux, Key = key, Kind = SettingKind.Link, LabelText = Loc.Get(labelKey, lang), Target = target,
        };

        /// <summary>Google Play yêu cầu có đường xóa tài khoản trong game; hiện cả khi tab Tài khoản bị ẩn.</summary>
        static SettingRowVM DeleteAccount(string ux, Lang lang)
        {
            var row = Link(ux, "delete_account", "ui.del.title", "account_delete", lang);
            row.DescText = Loc.Get("ui.del.desc", lang);
            return row;
        }

        /// <summary>Dòng chưa có đích (FAQ, cộng đồng, giấy phép mã nguồn): khóa kèm lý do.</summary>
        static SettingRowVM Unavailable(string ux, string key, string labelKey, Lang lang) => new SettingRowVM
        {
            UxId = ux, Key = key, Kind = SettingKind.Link, LabelText = Loc.Get(labelKey, lang), Enabled = false,
            DisabledReasonText = Loc.Get("ui.set.no_content", lang),
        };

        /// <summary>Đổi một cài đặt theo khóa dòng; trả bản mới (giá trị cũ không đổi).</summary>
        public static SettingsValues Apply(SettingsValues v, string key, string option = null, int delta = 0)
        {
            var n = v.Clone();
            int Clamp(int x) => Math.Max(0, Math.Min(100, x));
            // Kéo thanh âm lượng gửi giá trị tuyệt đối (option = "0".."100"); nút −/+ gửi delta.
            int Level(int current) => option != null && int.TryParse(option, out var abs) ? Clamp(abs) : Clamp(current + delta);
            switch (key)
            {
                case "music": n.Music = Level(n.Music); break;
                case "sfx": n.Sfx = Level(n.Sfx); break;
                case "voice": n.Voice = Level(n.Voice); break;
                case "mute_all": n.MuteAll = !n.MuteAll; break;
                case "quality": n.Quality = option; break;
                case "fps": n.Fps = option == "60" ? 60 : 30; break;
                case "battery_saver": n.BatterySaver = !n.BatterySaver; break;
                case "auto_performance": n.AutoPerformance = !n.AutoPerformance; break;
                case "text_scale": n.TextScalePct = int.TryParse(option, out var p) && Array.IndexOf(TextScales, p) >= 0 ? p : 100; break;
                case "ui_scale": n.UiScalePct = int.TryParse(option, out var u) && Array.IndexOf(UiScales, u) >= 0 ? u : SettingsDefaults.UiScalePct; break;
                case "high_contrast": n.HighContrast = !n.HighContrast; break;
                case "reduce_motion": n.ReduceMotion = !n.ReduceMotion; break;
                case "colorblind": n.Colorblind = !n.Colorblind; break;
                case "vibration": n.Vibration = !n.Vibration; break;
                case "push_master": n.PushMaster = !n.PushMaster; break;
                case "push.economy": n.PushEconomy = !n.PushEconomy; break;
                case "push.hatch": n.PushHatch = !n.PushHatch; break;
                case "push.evolve": n.PushEvolve = !n.PushEvolve; break;
                case "push.quest": n.PushQuest = !n.PushQuest; break;
                case "push.research": n.PushResearch = !n.PushResearch; break;
                case "push.event": n.PushEvent = !n.PushEvent; break;
                case "push.attack": n.PushAttack = !n.PushAttack; break;
                case "push.rally": n.PushRally = !n.PushRally; break;
                case "lang": n.Lang = option == "en" ? "en" : "vi"; break;
            }
            return n;
        }

        /// <summary>Khung hình thực: tiết kiệm pin khóa 30 FPS (S55 §2).</summary>
        public static int TargetFps(SettingsValues v) => v.BatterySaver || v.Fps != 60 ? 30 : 60;
    }
}

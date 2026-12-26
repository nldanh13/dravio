using System.Linq;
using WingsToLight.Core.Text;
using WingsToLight.Domain.Fixtures;
using WingsToLight.Domain.Presenters;
using WingsToLight.Domain.State;
using WingsToLight.Domain.ViewModels;
using NUnit.Framework;

namespace WingsToLight.Tests
{
    public class SettingsTests
    {
        const long Now = 1_800_000_000;

        static SettingsScreenVM Screen(SettingsValues v, string tab, bool lowEnd = false) =>
            SettingsPresenter.Screen(v, tab, FakeIsland.Create(Now), "uid-123", "0.1.0", "GCD-1.0", lowEnd, Lang.Vi);

        [Test]
        public void Defaults_follow_s55()
        {
            var v = new SettingsValues();
            Assert.AreEqual(70, v.Music);
            Assert.AreEqual(80, v.Sfx);
            Assert.AreEqual(30, v.Fps);
            Assert.IsFalse(v.PushResearch, "nghiên cứu mặc định tắt");
            Assert.IsTrue(v.PushEvent);
            var vm = Screen(v, "nope");
            Assert.AreEqual("audio", vm.Tab);
            Assert.AreEqual(8, vm.Tabs.Count);
            Assert.AreEqual("Phiên bản 0.1.0 · dữ liệu GCD-1.0", vm.FooterText);
        }

        [Test]
        public void Mute_all_dims_sliders_with_reason_and_steps_clamp()
        {
            var v = SettingsPresenter.Apply(new SettingsValues(), "music", delta: 40);
            Assert.AreEqual(100, v.Music, "kẹp 0–100");
            Assert.AreEqual(35, SettingsPresenter.Apply(v, "sfx", "35").Sfx, "kéo thanh gửi giá trị tuyệt đối");
            Assert.AreEqual(100, SettingsPresenter.Apply(v, "voice", "140").Voice);
            v = SettingsPresenter.Apply(v, "mute_all");
            var rows = Screen(v, "audio").Rows;
            Assert.IsTrue(rows.Where(r => r.Kind == SettingKind.Slider).All(r => !r.Enabled && r.DisabledReasonText != null));
            Assert.AreEqual(100, rows[0].Value, "giữ giá trị khi tắt hết");
            Assert.AreEqual("Bật ✓", rows.Single(r => r.Key == "mute_all").StateText);
        }

        [Test]
        public void Battery_saver_locks_30_fps_and_high_quality_warns_on_low_end()
        {
            var v = SettingsPresenter.Apply(new SettingsValues(), "fps", "60");
            Assert.AreEqual(60, SettingsPresenter.TargetFps(v));
            Assert.AreEqual(30, SettingsPresenter.TargetFps(new SettingsValues { Fps = -1 }));
            Assert.AreEqual(30, SettingsPresenter.TargetFps(new SettingsValues()));
            v = SettingsPresenter.Apply(v, "battery_saver");
            Assert.AreEqual(30, SettingsPresenter.TargetFps(v));
            Assert.IsFalse(Screen(v, "display").Rows.Single(r => r.Key == "fps").Enabled);
            v = SettingsPresenter.Apply(v, "quality", "high");
            Assert.AreEqual("Có thể giật", Screen(v, "display", lowEnd: true).Rows.Single(r => r.Key == "quality").WarningText);
            Assert.IsNull(Screen(v, "display").Rows.Single(r => r.Key == "quality").WarningText);
        }

        [Test]
        public void Push_children_lock_when_master_off_and_text_scale_only_allows_steps()
        {
            var v = SettingsPresenter.Apply(new SettingsValues(), "push_master");
            var rows = Screen(v, "notify").Rows;
            Assert.IsTrue(rows.Where(r => r.Key.StartsWith("push.")).All(r => !r.Enabled));
            Assert.AreEqual(125, SettingsPresenter.Apply(v, "text_scale", "125").TextScalePct);
            Assert.AreEqual(100, SettingsPresenter.Apply(v, "text_scale", "175").TextScalePct);
            Assert.AreEqual(100, new SettingsValues().UiScalePct, "mặc định 100%: khung tham chiếu H01, nút gần 48 dp thật (đợt rủi ro 7)");
            Assert.AreEqual(75, SettingsPresenter.Apply(v, "ui_scale", "75").UiScalePct);
            Assert.AreEqual(100, SettingsPresenter.Apply(v, "ui_scale", "60").UiScalePct, "giá trị lạ về mặc định");
            var old = new SettingsValues { UiScalePct = 85 };
            Assert.IsTrue(SettingsDefaults.Migrate(old, "{\"UiScalePct\":85}"), "bản lưu trước đợt 7 lên 100% một lần");
            Assert.AreEqual(100, old.UiScalePct);
            var chosen = new SettingsValues { UiScalePct = 75 };
            Assert.IsFalse(SettingsDefaults.Migrate(chosen, "{\"UiScalePct\":75}"));
            Assert.AreEqual(75, chosen.UiScalePct);
            var kept = new SettingsValues { UiScalePct = 85 };
            Assert.IsFalse(SettingsDefaults.Migrate(kept, "{\"UiScalePct\":85,\"UiScaleDefaults\":2}"), "chọn lại 85% sau đợt 7 được giữ");
            var ui = Screen(v, "display").Rows.Single(r => r.Key == "ui_scale");
            Assert.AreEqual(new[] { "75%", "85%", "100%" }, ui.Options.Select(o => o.LabelText).ToArray());
            var legal = Screen(v, "legal").Rows;
            Assert.AreEqual("legal?doc=terms", legal.Single(r => r.Key == "tos").Target);
            Assert.AreEqual("legal?doc=privacy", legal.Single(r => r.Key == "privacy").Target);
            Assert.IsTrue(legal.Where(r => r.Key != "licenses").All(r => r.Enabled));
            var licenses = legal.Single(r => r.Key == "licenses");
            Assert.IsTrue(!licenses.Enabled && licenses.DisabledReasonText != null, "chưa có trang thì khóa có lý do");
            const string uid = "7f3a9c21-0000-4000-8000-00000a1b1f08";
            var support = SettingsPresenter.Screen(v, "support", FakeIsland.Create(Now), uid, "0.1.0", "GCD-1.0", false, Lang.Vi).Rows;
            var id = support.Single(r => r.Key == "player_id");
            Assert.AreEqual("7f3a9c21…1f08", id.ValueText, "hiện rút gọn");
            Assert.AreEqual(uid, id.CopyText, "sao chép đủ mã");
            Assert.AreEqual("account_delete", support.Single(r => r.Key == "delete_account").Target);
        }

        [Test]
        public void Report_bug_needs_ten_characters()
        {
            var s = FakeIsland.Create(Now);
            var server = new FakeServer(s, P1Rules.Default, () => Now);
            Assert.IsFalse(server.Resolve("a", SettingsPresenter.ReportEndpoint, null, "description=ngan").Accepted);
            var r = server.Resolve("abcdef123", SettingsPresenter.ReportEndpoint, null, "description=" + System.Uri.EscapeDataString("Rồng không ăn được"));
            Assert.IsTrue(r.Accepted);
            Assert.AreEqual("T-ABCDEF", r.TicketId);
        }
    }
}

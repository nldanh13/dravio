#if UNITY_EDITOR
using Dravio.Core.Text;
using NUnit.Framework;

namespace Dravio.Tests
{
    [NonParallelizable]
    public sealed class EditorPseudoLocaleTests
    {
        [Test]
        public void Expands_each_line_without_changing_tags_tokens_or_numbers()
        {
            var preview = EditorPseudoLocale.Expand("<b>Harvest</b> {name}\r\n123.456\n\nOpen  \n{n}");
            Assert.AreEqual("<b>Harvest</b> {name} mm\r\n123.456\n\nOpen m  \n{n}", preview);
            Assert.AreEqual("", EditorPseudoLocale.Expand(""));
            Assert.AreEqual("123", EditorPseudoLocale.Expand("123"));
            Assert.AreEqual("Đảo m", EditorPseudoLocale.Expand("Đảo"));
        }

        [Test]
        public void Loc_preview_preserves_language_missing_keys_and_interpolated_values()
        {
            bool previous = EditorPseudoLocale.Enabled;
            try
            {
                var lang = Loc.Current;
                EditorPseudoLocale.Enabled = false;
                string original = Loc.Get("ui.todo.title", Lang.Vi);
                string en = Loc.Get("ui.todo.title", Lang.En);
                string normal = Loc.Format("ui.result.time", Lang.Vi, ("t", "01:23"));
                EditorPseudoLocale.Enabled = true;
                Assert.Greater(Loc.Get("ui.todo.title", Lang.Vi).Length, original.Length);
                Assert.Greater(Loc.Get("ui.todo.title", Lang.En).Length, en.Length);
                StringAssert.StartsWith(normal, Loc.Format("ui.result.time", Lang.Vi, ("t", "01:23")));
                Assert.AreEqual("unknown.preview.key", Loc.Get("unknown.preview.key"));
                Assert.AreEqual(lang, Loc.Current);
                EditorPseudoLocale.Enabled = false;
                Assert.AreEqual(original, Loc.Get("ui.todo.title", Lang.Vi));
            }
            finally { EditorPseudoLocale.Enabled = previous; }
        }
    }
}
#endif

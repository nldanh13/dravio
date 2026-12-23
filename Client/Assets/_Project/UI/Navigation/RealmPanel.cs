using UnityEngine;
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
using System;
using Dravio.Core.Text;
using Dravio.UI.Kit;
using Dravio.UI.Theme;
using UnityEngine.UI;
#endif

namespace Dravio.UI.Navigation
{
    /// <summary>Overlay owned by the active world map. No socket on a solo island.</summary>
    public sealed partial class RealmPanel : MonoBehaviour
    {
#if UNITY_EDITOR || UNITY_STANDALONE || (UNITY_ANDROID && DRAVIO_ANDROID_STAGING)
        static RealmPanel _current;
        public static bool IsOpen => _current != null;
        public static bool Available(GameContext ctx) => ctx?.Bus != null && ctx.Bus.TryRealmSocial(out _, out _);

        public static void Open(RectTransform parent, GameContext ctx)
        {
            if (!Available(ctx) || parent == null || _current != null) return;
            var cover = Ui.Image(parent, "Realm", Tokens.BgPanelOpaque, raycast: true);
            Ui.Stretch(cover.rectTransform);
            UxId.Tag(cover.gameObject, "realm");
            _current = cover.gameObject.AddComponent<RealmPanel>();
            _current._ctx = ctx;
            // Opening the realm view is a scene transition: a verified config
            // bundle downloaded in the background takes effect here.
            ConfigTransition();
            _current.Build();
            _current.Connect();
        }

        public static void OpenSupport(RectTransform parent, GameContext ctx)
        {
            Open(parent, ctx);
            if (_current != null) _current.SelectPage(Page.Support);
        }

        public static bool DismissInput()
        {
            if (_current == null || _current._field == null) return false;
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events == null || events.currentSelectedGameObject != _current._field.gameObject) return false;
            events.SetSelectedGameObject(null);
            return true;
        }

        public static bool TryClose()
        {
            if (_current == null) return false;
            var go = _current.gameObject;
            go.SetActive(false);
            Destroy(go);
            return true;
        }

        enum Page { Sea, Duel, Guild, Chat, Rally, Support }
        readonly UiButton[] _tabs = new UiButton[6];
        GameContext _ctx;
        RealmSocket _wire;
        Frame _frame;
        Page _page;
        ActionRequest _pending;
        float _lastSync, _nextTry, _noticeUntil, _nextMessage, _pendingAt, _nextRead;
        int _retries;
        string _signature, _lastGuild;
        RectTransform _area, _list, _footer;
        ScrollRect _scroll;
        Text _status, _notice;
        bool _confirmLeave, _updateRequired;
        string _newGuild = "", _draft = "";
        double Now => _frame.now + (double)(Time.unscaledTime - _lastSync);

        static string T(string vi, string en) => Loc.Current == Lang.Vi ? vi : en;

        void Build()
        {
            var safe = Ui.Stretch(Ui.Node("RealmSafe", transform));
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var shell = Ui.Stretch(Ui.Node("Shell", safe), 16, 16, 6, 6);
            var header = Ui.Node("Header", shell);
            Band(header, 0, 48);
            var title = Ui.Text(header, "Title", T("Vương quốc", "Kingdom"), Tokens.TypeHeading,
                Tokens.On(Tokens.BgPanelOpaque, Tokens.BrandPrimary), style: FontStyle.Bold);
            Ui.Place(title.rectTransform, Ui.MiddleLeft, Vector2.zero, new Vector2(155, 48));
            Fit(title);
            _status = Ui.Text(header, "Presence", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleRight);
            Ui.Stretch(_status.rectTransform, 156, 66);
            Fit(_status);
            var close = Button(header, T("Đóng", "Close"), "close", () => TryClose(), false);
            Ui.Place((RectTransform)close.transform, Ui.MiddleRight, Vector2.zero, new Vector2(60, 48));
            var nav = Ui.Node("Sections", shell);
            Band(nav, 50, 48);
            string[] labels = { T("Vùng biển", "Waters"), T("Giao hữu", "Duels"),
                T("Liên minh", "Alliance"), T("Trò chuyện", "Chat"), T("Tập kết", "Rally"), Loc.Get("ui.realm.cs.title") };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = _tabs[i] = Button(nav, labels[i], "tab." + i, () => SelectPage((Page)index), false);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2((float)i / labels.Length, 0);
                rt.anchorMax = new Vector2((float)(i + 1) / labels.Length, 1);
                rt.offsetMin = new Vector2(3, 0);
                rt.offsetMax = new Vector2(-3, 0);
            }

            _area = Ui.Stretch(Ui.Node("Page", shell), 0, 0, 106, 26);
            _list = Ui.ScrollV(_area, Tokens.Space2, out _scroll);
            _scroll.scrollSensitivity = 30;
            _footer = Ui.Node("Compose", shell);
            Band(_footer, 26, 48, true);
            _footer.gameObject.SetActive(false);
            _notice = Ui.Text(shell, "Feedback", "", Tokens.TypeBody, Tokens.TextSecondary, TextAnchor.MiddleCenter);
            Band(_notice.rectTransform, 0, 24, true);
            Fit(_notice);
            UxId.Tag(_notice.gameObject, "realm.notice");
            SelectPage(Page.Sea);
        }

        static void Band(RectTransform r, float inset, float height, bool bottom = false)
        {
            r.anchorMin = new Vector2(0, bottom ? 0 : 1);
            r.anchorMax = new Vector2(1, bottom ? 0 : 1);
            r.offsetMin = new Vector2(0, bottom ? inset : -inset - height);
            r.offsetMax = new Vector2(0, bottom ? inset + height : -inset);
        }

        void SelectPage(Page page)
        {
            _confirmLeave = false;
            _page = page;
            _signature = null;
            _scroll.StopMovement();
            _list.anchoredPosition = Vector2.zero;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].SetSelected(i == (int)page);
            Refresh();
        }

        void Connect()
        {
            _nextTry = 0;
            _updateRequired = false;
            _wire?.Dispose();
            if (_ctx?.Bus == null || !_ctx.Bus.TryRealmSocial(out var uri, out var token)) { TryClose(); return; }
            _lastSync = Time.unscaledTime;
            _wire = new RealmSocket(uri, token);
            _status.text = T("Đang kết nối…", "Connecting…");
        }

        void Update()
        {
            // A rejected island session may no longer open/reopen its social
            // socket. Closing the overlay also ends its subscriptions.
            if (!Available(_ctx)) { TryClose(); return; }
            float time = Time.unscaledTime;
            if (_noticeUntil > 0 && time >= _noticeUntil) { _noticeUntil = 0; _notice.text = ""; }
            if (_wire == null)
            {
                if (_nextTry > 0 && time >= _nextTry) Connect();
                return;
            }
            while (_wire.Read(out string json)) Receive(json);
            PumpConfig();
            if (_wire.Closed || time - _lastSync > 20f || (_pending != null && time - _pendingAt > 15f))
            {
                _wire.Dispose();
                _wire = null;
                _pending = null;
                _frame = null;
                _status.text = T("Đã mất kết nối", "Disconnected");
                if (++_retries <= 3) _nextTry = time + (1 << (_retries - 1));
                Refresh();
                return;
            }
            if (_frame == null) return;
            if (_page == Page.Duel) AnimateDuel();
            if (_page == Page.Sea) Fly();
            if (_page == Page.Rally) Countdown();
        }

        void OnDisable()
        {
            _wire?.Dispose();
            _wire = null;
            if (_current == this)
            {
                _current = null;
                if (gameObject.activeSelf) Destroy(gameObject);
            }
        }

        void Notice(string message, bool error = false)
        {
            _notice.text = message ?? "";
            _notice.color = Tokens.On(Tokens.BgPanelOpaque, error ? Tokens.DangerText : Tokens.SuccessText);
            _noticeUntil = Time.unscaledTime + 5;
        }

        void Send(string op, string id = null) =>
            Send(id == null ? new ActionRequest { op = op } : new TargetRequest { op = op, id = id });

        bool Send(ActionRequest request)
        {
            if (request.op == "chat" && Time.unscaledTime < _nextMessage)
            {
                int seconds = Mathf.CeilToInt(_nextMessage - Time.unscaledTime);
                Notice(T("Vui lòng đợi ", "Please wait ") + seconds + T(" giây", "s"));
                return false;
            }
            if (_wire == null || _frame == null || _pending != null || !_wire.TrySend(JsonUtility.ToJson(request)))
            {
                Notice(T("Đang chờ máy chủ", "Waiting for server"));
                return false;
            }
            _pendingAt = Time.unscaledTime;
            _pending = request;
            return true;
        }

        // Preserve text focus, scroll position and replay time on heartbeats.
        // Only rebuild visible content when its projection changes.
        void Refresh()
        {
            if (_frame != null)
            {
                _status.text = T("Nhà chính ", "HQ ") + _frame.hq + "   •   " + _frame.players.Length +
                    T(" trực tuyến", " online");
                _tabs[(int)Page.Duel].SetLabel(T("Giao hữu", "Duels") + (HasInvite ? " •" : ""));
                _tabs[(int)Page.Rally].SetLabel(T("Tập kết", "Rally") + (_frame.rally?.finished == false ? " •" : ""));
                _tabs[(int)Page.Chat].SetLabel(T("Trò chuyện", "Chat") + UnreadBadge(_page == Page.Chat ? 0 : _frame.unread));
                MarkChatRead();
                string key = ContentKey();
                if (key == _signature) return;
                _signature = key;
            }
            else _signature = null;

            bool atBottom = _scroll.verticalNormalizedPosition <= .04f || _list.rect.height <= _area.rect.height ||
                            (_page == Page.Chat && _composer == null);
            Clear(_list);
            Compose();
            if (_frame == null)
            {
                if (_updateRequired)
                    Line(_list, Loc.Get("ui.realm.update_required"), true);
                else if (_retries > 3)
                {
                    Line(_list, T("Không thể kết nối. Kiểm tra kết nối vương quốc rồi thử lại.",
                                  "Realm unavailable. Check the connection and try again."));
                    Button(_list, T("Thử lại", "Retry"), "retry", () => { _retries = 0; Connect(); Refresh(); });
                }
                else Line(_list, _retries == 0 ? T("Đang vào vương quốc…", "Joining the kingdom…")
                    : T("Đang kết nối lại…", "Reconnecting…"));
                return;
            }
            switch (_page)
            {
                case Page.Sea: SeaView(); break;
                case Page.Duel: Duels(); break;
                case Page.Guild: GuildView(); break;
                case Page.Chat: ChatView(); break;
                case Page.Rally: RallyView(); break;
                case Page.Support: SupportView(); break;
            }
            if (_page == Page.Chat && atBottom && _frame.chat.Length > 0)
            {
                Canvas.ForceUpdateCanvases();
                _scroll.verticalNormalizedPosition = 0;
            }
        }

        // Server counts unread from the player's own read mark (no per-member
        // counter per message). Viewing the chat moves the mark to the newest
        // visible message, at most once every 10 seconds.
        internal static string UnreadBadge(int unread) =>
            unread <= 0 ? "" : unread >= 99 ? " (99+)" : " (" + unread + ")";

        void MarkChatRead()
        {
            if (_page != Page.Chat || _frame.unread <= 0 || _frame.chat == null || _frame.chat.Length == 0 ||
                _pending != null || Time.unscaledTime < _nextRead) return;
            string newest = _frame.chat[_frame.chat.Length - 1].id;
            if (string.IsNullOrEmpty(newest)) return;
            _nextRead = Time.unscaledTime + 10f;
            Send(new TargetRequest { op = "read", id = newest });
        }

        static void Clear(RectTransform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        static void Fit(Text label)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = Mathf.Min(Tokens.TypeCaption, label.fontSize);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        static UiButton Button(RectTransform parent, string label, string id, Action click, bool primary = true)
        {
            var b = Ui.Button(parent, primary ? ButtonKind.Primary : ButtonKind.Secondary, label,
                "realm." + id, new Vector2(120, 48));
            Fit(b.Label);
            b.Clicked += click;
            return b;
        }

        static Text Line(RectTransform root, string text, bool heading = false)
        {
            var t = Ui.Text(root, heading ? "Heading" : "Description", text,
                heading ? Tokens.TypeLabel : Tokens.TypeBody, heading ? Tokens.TextPrimary : Tokens.TextSecondary,
                TextAnchor.MiddleLeft, true, heading ? FontStyle.Bold : FontStyle.Normal);
            Ui.Size(t, width: 0, height: heading ? 26 : 22, flexW: 1);
            return t;
        }

        static RectTransform Card(RectTransform parent, bool horizontal = true)
        {
            var row = Ui.Image(parent, "Card", Tokens.BgRaised, Tokens.RadiusM).rectTransform;
            LayoutGroup layout = horizontal ? Ui.Row(row, 8) : Ui.Column(row, 4);
            layout.padding = new RectOffset(12, 12, 6, 6);
            return row;
        }
#else
        public static bool IsOpen => false;
        public static bool DismissInput() => false;
        public static bool Available(GameContext ctx) => false;
        public static void Open(RectTransform parent, GameContext ctx) { }
        public static void OpenSupport(RectTransform parent, GameContext ctx) { }
        public static bool TryClose() => false;
#endif
    }
}

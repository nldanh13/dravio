using System;
using System.Collections.Generic;

namespace Dravio.Core.Navigation
{
    public enum BackTarget { Blocked, Dialog, Screen, Panel, ExitConfirm }

    public static class BackPolicy
    {
        public static BackTarget Decide(bool system, bool dialog, bool closable, int screenDepth, bool panel)
        {
            if (system || (dialog && !closable)) return BackTarget.Blocked;
            if (dialog) return BackTarget.Dialog;
            if (screenDepth > 0) return BackTarget.Screen;
            if (panel) return BackTarget.Panel;
            return BackTarget.ExitConfirm;
        }
    }

    public enum AuthoritativeSurface { SessionChallenge, Boot, Modal, Focus, Island, Diagnostics }

    // One decision controls both the visible surface and scene input. A ready
    // snapshot alone never bypasses boot, a receipt dialog, or session recovery.
    public static class AuthoritativeSurfacePolicy
    {
        public static AuthoritativeSurface Select(bool bootCompleted, bool sessionChallenge,
            bool modal, bool focus, bool diagnostics, bool islandPrepared)
        {
            if (sessionChallenge) return AuthoritativeSurface.SessionChallenge;
            if (!bootCompleted) return AuthoritativeSurface.Boot;
            if (modal) return AuthoritativeSurface.Modal;
            if (focus) return AuthoritativeSurface.Focus;
            return !diagnostics && islandPrepared ? AuthoritativeSurface.Island : AuthoritativeSurface.Diagnostics;
        }
    }

    public enum StackOp
    {
        /// <summary>Đẩy màn mới lên trên.</summary>
        Push,
        /// <summary>Ngăn xếp đã đủ 2 màn: thay màn trên cùng (UX01 §2.1 NAV_SHALLOW_V1).</summary>
        ReplaceTop,
        /// <summary>Màn cùng screen_id đã có: pop về màn đó và áp tham số mới (H01 §6 luật 2).</summary>
        PopTo,
    }

    public readonly struct StackChange
    {
        public readonly StackOp Op;
        /// <summary>Các màn bị gỡ khỏi ngăn xếp, theo thứ tự từ trên xuống.</summary>
        public readonly IReadOnlyList<DeepLink> Removed;
        public readonly DeepLink Top;

        public StackChange(StackOp op, IReadOnlyList<DeepLink> removed, DeepLink top)
        {
            Op = op;
            Removed = removed;
            Top = top;
        }
    }

    /// <summary>
    /// Ngăn xếp màn L3. Luật đã chốt: tối đa 2 lớp chồng; màn thứ ba thay màn trên cùng;
    /// mở lại một screen_id đang có thì pop về nó, không đẩy bản sao.
    /// Logic thuần, không phụ thuộc Unity để test được bằng EditMode và dotnet.
    /// </summary>
    public sealed class ScreenStack
    {
        public const int MaxDepth = 2;

        readonly List<DeepLink> _items = new List<DeepLink>(MaxDepth);

        public int Count => _items.Count;
        public DeepLink Top => _items.Count == 0 ? null : _items[_items.Count - 1];
        public IReadOnlyList<DeepLink> Items => _items;

        public StackChange Open(DeepLink link)
        {
            if (link == null) throw new ArgumentNullException(nameof(link));
            int existing = _items.FindIndex(x => x.ScreenId == link.ScreenId);
            var removed = new List<DeepLink>();
            if (existing >= 0)
            {
                for (int i = _items.Count - 1; i > existing; i--)
                {
                    removed.Add(_items[i]);
                    _items.RemoveAt(i);
                }
                removed.Add(_items[existing]);
                _items[existing] = link;
                return new StackChange(StackOp.PopTo, removed, link);
            }
            if (_items.Count >= MaxDepth)
            {
                removed.Add(_items[_items.Count - 1]);
                _items[_items.Count - 1] = link;
                return new StackChange(StackOp.ReplaceTop, removed, link);
            }
            _items.Add(link);
            return new StackChange(StackOp.Push, removed, link);
        }

        /// <summary>Back: pop một màn. Trả về màn bị gỡ, hoặc null khi đã về đảo.</summary>
        public DeepLink Pop()
        {
            if (_items.Count == 0) return null;
            var top = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            return top;
        }

        /// <summary>Về thẳng đảo (đóng mọi màn L3).</summary>
        public IReadOnlyList<DeepLink> Clear()
        {
            var removed = new List<DeepLink>(_items);
            removed.Reverse();
            _items.Clear();
            return removed;
        }
    }
}

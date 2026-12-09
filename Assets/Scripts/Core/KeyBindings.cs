// ---------------------------------------------------------------------------
//  KeyBindings.cs - one place that owns "which key does what", so the player
//  can rebind everything from the menu instead of the keys being baked into
//  each script.  Saved to PlayerPrefs as a compact string.
// ---------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public enum GameAction
    {
        Left = 0,
        Right = 1,
        Jump = 2,
        Crouch = 3,
        Interact = 4,
        Meow = 5,
        Flip = 6,
        Hint = 7,
        Coords = 8,
        Restart = 9,
        Pause = 10
    }

    public static class KeyBindings
    {
        const string PrefKey = "kz_bindings_v1";

        static readonly GameAction[] All =
        {
            GameAction.Left, GameAction.Right, GameAction.Jump, GameAction.Crouch,
            GameAction.Interact, GameAction.Meow, GameAction.Flip, GameAction.Hint,
            GameAction.Coords, GameAction.Restart, GameAction.Pause
        };

        static Dictionary<GameAction, KeyCode> _map;

        /// <summary>Default layout: the one the game shipped with.</summary>
        public static KeyCode DefaultOf(GameAction action)
        {
            switch (action)
            {
                case GameAction.Left: return KeyCode.A;
                case GameAction.Right: return KeyCode.D;
                case GameAction.Jump: return KeyCode.Space;
                case GameAction.Crouch: return KeyCode.S;
                case GameAction.Interact: return KeyCode.E;
                case GameAction.Meow: return KeyCode.Q;
                case GameAction.Flip: return KeyCode.F;
                case GameAction.Hint: return KeyCode.H;
                case GameAction.Coords: return KeyCode.C;
                case GameAction.Restart: return KeyCode.R;
                case GameAction.Pause: return KeyCode.Escape;
            }
            return KeyCode.None;
        }

        /// <summary>Chinese label for the settings list.</summary>
        public static string LabelOf(GameAction action)
        {
            switch (action)
            {
                case GameAction.Left: return "向左走";
                case GameAction.Right: return "向右走";
                case GameAction.Jump: return "跳跃";
                case GameAction.Crouch: return "蹲下 · 钻管道";
                case GameAction.Interact: return "互动（推石块 · 按圆盘 · 拉杆）";
                case GameAction.Meow: return "喵叫";
                case GameAction.Flip: return "翻转世界";
                case GameAction.Hint: return "要提示";
                case GameAction.Coords: return "坐标显示";
                case GameAction.Restart: return "重来本关";
                case GameAction.Pause: return "暂停";
            }
            return action.ToString();
        }

        /// <summary>Short label, for the two-column settings page where a long
        /// line would wrap and push the rows apart.</summary>
        public static string ShortLabelOf(GameAction action)
        {
            switch (action)
            {
                case GameAction.Left: return "向左走";
                case GameAction.Right: return "向右走";
                case GameAction.Jump: return "跳跃";
                case GameAction.Crouch: return "蹲下";
                case GameAction.Interact: return "互动";
                case GameAction.Meow: return "喵叫";
                case GameAction.Flip: return "翻转世界";
                case GameAction.Hint: return "要提示";
                case GameAction.Coords: return "坐标";
                case GameAction.Restart: return "重来本关";
                case GameAction.Pause: return "暂停";
            }
            return action.ToString();
        }

        /// <summary>Readable key name, small enough to sit in a HUD line.</summary>
        public static string NameOf(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None: return "—";
                case KeyCode.Space: return "空格";
                case KeyCode.Escape: return "Esc";
                case KeyCode.Return: return "回车";
                case KeyCode.Backspace: return "退格";
                case KeyCode.Tab: return "Tab";
                case KeyCode.LeftShift: return "左Shift";
                case KeyCode.RightShift: return "右Shift";
                case KeyCode.LeftControl: return "左Ctrl";
                case KeyCode.RightControl: return "右Ctrl";
                case KeyCode.LeftAlt: return "左Alt";
                case KeyCode.RightAlt: return "右Alt";
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Comma: return ",";
                case KeyCode.Period: return ".";
                case KeyCode.Slash: return "/";
                case KeyCode.Semicolon: return ";";
                case KeyCode.Quote: return "'";
                case KeyCode.LeftBracket: return "[";
                case KeyCode.RightBracket: return "]";
                case KeyCode.Backslash: return "\\";
                case KeyCode.Minus: return "-";
                case KeyCode.Equals: return "=";
                case KeyCode.BackQuote: return "`";
            }

            string s = key.ToString();
            if (s.StartsWith("Alpha")) return s.Substring(5);
            if (s.StartsWith("Keypad")) return "小键盘" + s.Substring(6);
            if (s.StartsWith("Mouse")) return "鼠标" + s.Substring(5);
            return s;
        }

        // -------------------------------------------------------------------
        static void Ensure()
        {
            if (_map != null) return;
            _map = new Dictionary<GameAction, KeyCode>();
            for (int i = 0; i < All.Length; i++) _map[All[i]] = DefaultOf(All[i]);
            Load();
        }

        public static KeyCode Get(GameAction action)
        {
            Ensure();
            KeyCode k;
            return _map.TryGetValue(action, out k) ? k : DefaultOf(action);
        }

        public static bool Held(GameAction action)
        {
            KeyCode k = Get(action);
            return k != KeyCode.None && Input.GetKey(k);
        }

        public static bool Down(GameAction action)
        {
            KeyCode k = Get(action);
            return k != KeyCode.None && Input.GetKeyDown(k);
        }

        public static bool Up(GameAction action)
        {
            KeyCode k = Get(action);
            return k != KeyCode.None && Input.GetKeyUp(k);
        }

        /// <summary>Assign a key. If another action already uses it, the two swap,
        /// so no action is ever left without a key.</summary>
        public static void Set(GameAction action, KeyCode key)
        {
            Ensure();
            if (key == KeyCode.None) return;

            KeyCode previous = Get(action);
            GameAction clash = GameAction.Left;
            bool found = false;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] == action) continue;
                if (_map[All[i]] == key) { clash = All[i]; found = true; break; }
            }
            _map[action] = key;
            if (found) _map[clash] = previous;
            Save();
        }

        public static bool IsDefaultLayout()
        {
            Ensure();
            for (int i = 0; i < All.Length; i++)
            {
                if (_map[All[i]] != DefaultOf(All[i])) return false;
            }
            return true;
        }

        public static void ResetAll()
        {
            Ensure();
            for (int i = 0; i < All.Length; i++) _map[All[i]] = DefaultOf(All[i]);
            Save();
        }

        // -------------------------------------------------------------------
        static void Load()
        {
            string raw = PlayerPrefs.GetString(PrefKey, "");
            if (string.IsNullOrEmpty(raw)) return;

            string[] parts = raw.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0) continue;
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;

                string name = part.Substring(0, eq);
                string val = part.Substring(eq + 1);

                GameAction action;
                if (!TryParseAction(name, out action)) continue;

                int code;
                if (!int.TryParse(val, out code)) continue;
                if (!Enum.IsDefined(typeof(KeyCode), code)) continue;
                _map[action] = (KeyCode)code;
            }
        }

        static void Save()
        {
            Ensure();
            string raw = "";
            for (int i = 0; i < All.Length; i++)
            {
                if (raw.Length > 0) raw += ";";
                raw += All[i].ToString() + "=" + (int)_map[All[i]];
            }
            PlayerPrefs.SetString(PrefKey, raw);
            PlayerPrefs.Save();
        }

        static bool TryParseAction(string name, out GameAction action)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].ToString() == name) { action = All[i]; return true; }
            }
            action = GameAction.Left;
            return false;
        }

        // -------------------------------------------------------------------
        /// <summary>The controls strip under the HUD, rebuilt from the live bindings.</summary>
        public static string ControlsLineOne()
        {
            return "移动 " + NameOf(Get(GameAction.Left)) + " / " + NameOf(Get(GameAction.Right)) +
                   "　·　跳跃 " + NameOf(Get(GameAction.Jump)) +
                   "　·　互动 " + NameOf(Get(GameAction.Interact)) + "（推石块 · 按圆盘 · 拉杆）" +
                   "　·　喵叫 " + NameOf(Get(GameAction.Meow)) +
                   "　·　翻世界 " + NameOf(Get(GameAction.Flip));
        }

        public static string ControlsLineTwo()
        {
            return "蹲下钻管道 " + NameOf(Get(GameAction.Crouch)) +
                   "　·　提示 " + NameOf(Get(GameAction.Hint)) +
                   "　·　坐标 " + NameOf(Get(GameAction.Coords)) +
                   "　·　重来 " + NameOf(Get(GameAction.Restart)) +
                   "　·　暂停 " + NameOf(Get(GameAction.Pause));
        }
    }
}

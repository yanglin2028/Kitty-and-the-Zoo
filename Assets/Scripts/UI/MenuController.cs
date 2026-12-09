// ---------------------------------------------------------------------------
//  MenuController.cs - the title screen, the exhibit picker, pause, level
//  complete and the ending.  All built in code, like the HUD.
// ---------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KittyZoo
{
    public class MenuController : MonoBehaviour
    {
        public Canvas Canvas;

        GameObject _main;
        GameObject _select;
        GameObject _pause;
        GameObject _complete;
        GameObject _win;
        GameObject _help;
        GameObject _keys;

        Text _completeTitle;
        Text _completeBody;
        Text _winBody;
        Text _helpBody;
        readonly List<Button> _levelButtons = new List<Button>();
        readonly List<Text> _levelLabels = new List<Text>();
        readonly List<Button> _keyButtons = new List<Button>();
        readonly List<GameAction> _keyActions = new List<GameAction>();
        GameAction? _listening;
        Text _progressLine;

        public void Build(Transform parent)
        {
            Canvas = UiKit.CreateCanvas("Menus", 120);
            Transform root = Canvas.transform;

            // ---------------- main menu ----------------
            RectTransform card;
            _main = Overlay(root, "MainMenu", 940f, 880f, out card);
            {
                Text logo = UiKit.Label(card, "Logo", "KITTY AND THE ZOO", 74, TextAnchor.MiddleCenter,
                    GameConfig.Ink, FontStyle.Bold);
                UiKit.Anchor(logo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(860f, 92f));
                Text sub = UiKit.Label(card, "Sub", "小猫拯救大连森林动物园", 32, TextAnchor.MiddleCenter,
                    new Color(0.35f, 0.28f, 0.42f, 1f));
                UiKit.Anchor(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(860f, 44f));

                Image rule = UiKit.Divider(card, "Rule", 560f);
                UiKit.Anchor(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(560f, 16f));

                _progressLine = UiKit.Label(card, "Progress", "", 26, TextAnchor.MiddleCenter,
                    new Color(0.44f, 0.36f, 0.24f, 1f));
                UiKit.Anchor(_progressLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(820f, 40f));
            }

            MakeButton(card, "Play", "开始游戏", -302f, delegate { GameManager.Instance.StartNewGame(); });
            MakeButton(card, "Select", "选择关卡", -384f, delegate { ShowLevelSelect(); });
            MakeButton(card, "Help", "操作说明", -466f, delegate { ShowHelp(); });
            MakeButton(card, "Keys", "按键设置", -548f, delegate { ShowKeySettings(); });
            MakeButton(card, "Story", "重看前情", -630f, delegate { GameManager.Instance.PlayPrologue(); });
            MakeButton(card, "Reset", "重置进度", -712f, delegate { GameManager.Instance.ResetProgress(); });
            MakeButton(card, "Quit", "退出游戏", -794f, delegate { GameManager.Instance.QuitGame(); });

            // ---------------- level select ----------------
            _select = Overlay(root, "LevelSelect", 1240f, 580f, out card);
            Title(card, "选择展馆");

            int levelCount = LevelLibrary.Count;
            int cols = levelCount <= 1 ? 1 : 2;
            for (int i = 0; i < levelCount; i++)
            {
                int index = i;
                int col = cols == 1 ? 0 : i % 2;
                int row = cols == 1 ? i : i / 2;
                Button b = UiKit.ThumbButton(card, "Level" + i, ThumbFor(i), "", 28,
                    delegate { GameManager.Instance.LoadLevel(index); });
                RectTransform rt = (RectTransform)b.transform;
                UiKit.Anchor(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(cols == 1 ? 0f : (col == 0 ? -300f : 300f), -180f - row * 168f),
                    new Vector2(cols == 1 ? 760f : 560f, 140f));
                _levelButtons.Add(b);
                _levelLabels.Add(b.GetComponentInChildren<Text>());
            }

            MakeSecondary(card, "Back", "返回", -466f, delegate { ShowMainMenu(); });

            // ---------------- pause ----------------
            _pause = Overlay(root, "Pause", 800f, 640f, out card);
            Title(card, "暂停");
            MakeButton(card, "Resume", "继续游戏", -206f, delegate { GameManager.Instance.Resume(); });
            MakeButton(card, "Retry", "重玩本关", -282f, delegate { GameManager.Instance.RestartLevel(); });
            MakeButton(card, "Help", "操作说明", -358f, delegate { ShowHelp(); });
            MakeButton(card, "Keys", "按键设置", -434f, delegate { ShowKeySettings(); });
            MakeSecondary(card, "Menu", "返回主菜单", -524f, delegate { GameManager.Instance.GoToMainMenu(); });

            // ---------------- level complete ----------------
            _complete = Overlay(root, "Complete", 940f, 640f, out card);
            Image medal = UiKit.PictureIfExists(card, "Medal", "medal_bell");
            if (medal != null)
            {
                UiKit.Anchor(medal.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(-318f, -44f), new Vector2(96f, 96f));
            }
            _completeTitle = UiKit.Label(card, "CT", "救回来了！", 56, TextAnchor.MiddleCenter,
                GameConfig.Ink, FontStyle.Bold);
            UiKit.Anchor(_completeTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(820f, 70f));
            Image ruleC = UiKit.Divider(card, "Rule", 460f);
            UiKit.Anchor(ruleC.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(460f, 16f));
            _completeBody = UiKit.Label(card, "CB", "", 30, TextAnchor.UpperCenter,
                new Color(0.34f, 0.28f, 0.42f, 1f));
            UiKit.Anchor(_completeBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -164f), new Vector2(800f, 170f));
            MakeButton(card, "Next", "下一关", -356f, delegate { GameManager.Instance.NextLevel(); });
            MakeButton(card, "Retry", "重玩本关", -440f, delegate { GameManager.Instance.RestartLevel(); });
            MakeSecondary(card, "Menu", "返回主菜单", -534f, delegate { GameManager.Instance.GoToMainMenu(); });

            // ---------------- ending ----------------
            _win = Overlay(root, "Win", 1020f, 680f, out card);
            Title(card, "飞云回家了");
            Text body = UiKit.Label(card, "WinBody",
                "熊猫幼崽回到了熊猫馆的竹林里。\n" +
                "地平线恢复了原样，异世界再也不会有人掉进去。\n\n" +
                "—— 小猫拯救动物园 · 核心关卡 完 ——",
                32, TextAnchor.UpperCenter, new Color(0.34f, 0.28f, 0.42f, 1f));
            _winBody = body;
            UiKit.Anchor(body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -164f), new Vector2(880f, 240f));
            MakeSecondary(card, "Menu", "返回主菜单", -424f, delegate { GameManager.Instance.GoToMainMenu(); });

            // ---------------- help ----------------
            _help = Overlay(root, "Help", 1040f, 720f, out card);
            Title(card, "操作说明");
            Text help = UiKit.Label(card, "HelpBody", HelpText(),
                27, TextAnchor.UpperLeft, new Color(0.24f, 0.2f, 0.32f, 1f));
            _helpBody = help;
            UiKit.Anchor(help.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(880f, 300f));
            Text note = UiKit.Label(card, "HelpNote",
                "一个展馆一道谜题：找痕迹、拨数字、推石块、排队形、拉机关、关掉通道。\n" +
                "下半个屏幕是正常世界，上半个屏幕是倒过来的异世界——站在哪一个里，只有翻转键说了算。",
                24, TextAnchor.UpperLeft, new Color(0.44f, 0.38f, 0.54f, 1f));
            UiKit.Anchor(note.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -492f), new Vector2(880f, 100f));
            MakeSecondary(card, "Back", "返回", -628f, delegate { GameManager.Instance.CloseHelp(); });

            // ---------------- key bindings ----------------
            _keys = Overlay(root, "Keys", 1080f, 700f, out card);
            {
                Text t = UiKit.Label(card, "Title", "按键设置", 54, TextAnchor.MiddleCenter,
                    GameConfig.Ink, FontStyle.Bold);
                UiKit.Anchor(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(760f, 72f));
                Image r = UiKit.Divider(card, "TitleRule", 420f);
                UiKit.Anchor(r.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(420f, 16f));
            }
            Text hint = UiKit.Label(card, "KeysHint",
                "点一下键位按钮，再按下你想用的那个键。Esc 取消。",
                24, TextAnchor.MiddleCenter, new Color(0.44f, 0.38f, 0.54f, 1f));
            UiKit.Anchor(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(940f, 34f));

            GameAction[] actions =
            {
                GameAction.Left, GameAction.Right, GameAction.Jump, GameAction.Crouch,
                GameAction.Interact, GameAction.Meow, GameAction.Flip, GameAction.Hint,
                GameAction.Coords, GameAction.Restart, GameAction.Pause
            };
            for (int i = 0; i < actions.Length; i++)
            {
                GameAction action = actions[i];
                bool right = i >= 6;
                int row = right ? i - 6 : i;
                float labelX = right ? 30f : -500f;
                float buttonX = right ? 350f : -180f;
                float rowY = -206f - row * 54f;

                Text label = UiKit.Label(card, "KeyLabel" + i, KeyBindings.ShortLabelOf(action), 26,
                    TextAnchor.MiddleLeft, new Color(0.24f, 0.2f, 0.32f, 1f));
                UiKit.Anchor(label.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, 1f), new Vector2(labelX, rowY), new Vector2(310f, 40f));

                int captured = i;
                Button b = UiKit.TextButton(card, "KeyButton" + i, "", 26,
                    delegate { BeginCapture(captured); });
                UiKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, 1f), new Vector2(buttonX, rowY + 2f), new Vector2(158f, 44f));
                _keyButtons.Add(b);
                _keyActions.Add(action);
            }

            MakeButton(card, "Defaults", "恢复默认键位", -540f, delegate { ResetKeyDefaults(); });
            MakeSecondary(card, "Back", "返回", -622f, delegate { CloseKeySettings(); });

            HideAll();
        }

        // -------------------------------------------------------------------
        //  helpers
        // -------------------------------------------------------------------
        GameObject Overlay(Transform parent, string name, float w, float h, out RectTransform card)
        {
            RectTransform root = UiKit.Node(parent, name);
            UiKit.Stretch(root);

            // the veil is a patterned sheet rather than a flat black wash, so the
            // menu still has texture where the zoo shows through
            UiKit.Backdrop(root, "Dim", "ui_veil", Color.white);

            // drop shadow, card, and the ornamental inner frame
            Image shadow = UiKit.Panel(root, "Shadow", new Color(0f, 0f, 0f, 0.34f), true);
            UiKit.Anchor(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(w + 6f, h + 6f));

            Image plate = UiKit.Panel(root, "Card", Color.white, true);
            card = plate.rectTransform;
            UiKit.Anchor(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));

            Image frame = UiKit.Sliced(card, "Frame", "ui_frame", 26f, new Color(1f, 1f, 1f, 0.95f));
            UiKit.Stretch(frame.rectTransform);
            frame.rectTransform.offsetMin = new Vector2(11f, 11f);
            frame.rectTransform.offsetMax = new Vector2(-11f, -11f);

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        void Title(RectTransform card, string text)
        {
            Text t = UiKit.Label(card, "Title", text, 54, TextAnchor.MiddleCenter, GameConfig.Ink,
                FontStyle.Bold);
            UiKit.Anchor(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(760f, 72f));

            Image rule = UiKit.Divider(card, "TitleRule", 420f);
            UiKit.Anchor(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(420f, 16f));
        }

        void MakeButton(RectTransform card, string name, string caption, float y, Action onClick)
        {
            Button b = UiKit.TextButton(card, name, caption, 31, onClick);
            UiKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(468f, 72f));
        }

        void MakeSecondary(RectTransform card, string name, string caption, float y, Action onClick)
        {
            Button b = UiKit.SecondaryButton(card, name, caption, 29, onClick);
            UiKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(360f, 66f));
        }

        /// <summary>Thumbnail art for the level picker, if that level has any.</summary>
        static string ThumbFor(int index)
        {
            switch (index)
            {
                case 0: return "thumb_panda";
                case 1: return "thumb_kangaroo";
                case 2: return "thumb_flamingo";
                case 3: return "thumb_cheetah";
                default: return "thumb_panda";
            }
        }

        public void HideAll()        {
            if (_main != null) _main.SetActive(false);
            if (_select != null) _select.SetActive(false);
            if (_pause != null) _pause.SetActive(false);
            if (_complete != null) _complete.SetActive(false);
            if (_win != null) _win.SetActive(false);
            if (_help != null) _help.SetActive(false);
            if (_keys != null) _keys.SetActive(false);
            _listening = null;
        }

        // -------------------------------------------------------------------
        public void ShowMainMenu()
        {
            HideAll();
            _main.SetActive(true);
            if (_progressLine != null)
            {
                int rescued = SaveSystem.RescuedCount();
                string s = "已救回 " + rescued + " / 4 只小动物";
                if (SaveSystem.RescuedMask != 0) s += "　·　熊猫馆已完成";
                _progressLine.text = s;
            }
        }

        public void ShowLevelSelect()
        {
            HideAll();
            _select.SetActive(true);
            int unlocked = SaveSystem.UnlockedLevel;
            for (int i = 0; i < _levelButtons.Count; i++)
            {
                if (_levelButtons[i] == null) continue;
                bool open = i <= unlocked;
                _levelButtons[i].interactable = open;
                if (_levelLabels[i] != null)
                {
                    LevelDef def = LevelLibrary.Get(i);
                    string name = def.Title + "\n<size=24>" + def.Spot + "</size>";
                    if (!open) name += "\n<size=20>（还没解锁）</size>";
                    _levelLabels[i].text = name;
                    _levelLabels[i].color = open ? GameConfig.Ink : new Color(0.55f, 0.55f, 0.6f, 1f);
                }
            }
        }

        public void ShowPause()
        {
            HideAll();
            _pause.SetActive(true);
        }

        public void ShowHelp()
        {
            HideAll();
            _help.SetActive(true);
            if (_helpBody != null) _helpBody.text = HelpText();
        }

        // -------------------------------------------------------------------
        //  key bindings
        // -------------------------------------------------------------------
        public bool CapturingKey
        {
            get { return _listening != null; }
        }

        public void ShowKeySettings()
        {
            HideAll();
            _keys.SetActive(true);
            RefreshKeyRows();
        }

        public void CloseKeySettings()
        {
            _listening = null;
            if (GameManager.Instance != null)
            {
                GameState st = GameManager.Instance.State;
                if (st == GameState.Paused) { HideAll(); ShowPause(); return; }
                if (st == GameState.MainMenu || st == GameState.LevelComplete || st == GameState.Win)
                {
                    ShowMainMenu();
                    return;
                }
            }
            HideAll();
        }

        void BeginCapture(int index)
        {
            _listening = _keyActions[index];
            for (int i = 0; i < _keyButtons.Count; i++)
            {
                Text t = _keyButtons[i].GetComponentInChildren<Text>();
                if (t != null) t.text = KeyBindings.NameOf(KeyBindings.Get(_keyActions[i]));
            }
            if (index >= 0 && index < _keyButtons.Count)
            {
                Text t = _keyButtons[index].GetComponentInChildren<Text>();
                if (t != null) t.text = "按键中…";
            }
        }

        void ResetKeyDefaults()
        {
            KeyBindings.ResetAll();
            _listening = null;
            RefreshKeyRows();
            if (GameManager.Instance != null && GameManager.Instance.Hud != null)
            {
                GameManager.Instance.Hud.RefreshControls();
            }
        }

        void RefreshKeyRows()
        {
            for (int i = 0; i < _keyButtons.Count; i++)
            {
                Text t = _keyButtons[i].GetComponentInChildren<Text>();
                if (t == null) continue;
                t.text = KeyBindings.NameOf(KeyBindings.Get(_keyActions[i]));
            }
        }

        /// <summary>Waits for one key press while a row is armed, and swallows Escape.</summary>
        void Update()
        {
            if (_listening == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _listening = null;
                RefreshKeyRows();
                return;
            }

            System.Array values = System.Enum.GetValues(typeof(KeyCode));
            for (int i = 0; i < values.Length; i++)
            {
                KeyCode key = (KeyCode)values.GetValue(i);
                if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6) continue;
                // modifiers stay modifiers: Shift means "turn the dial back", so
                // letting it be bound as an action key would make the two fight
                if (key == KeyCode.LeftShift || key == KeyCode.RightShift ||
                    key == KeyCode.LeftControl || key == KeyCode.RightControl ||
                    key == KeyCode.LeftAlt || key == KeyCode.RightAlt) continue;
                if (!Input.GetKeyDown(key)) continue;

                KeyBindings.Set(_listening.Value, key);
                _listening = null;
                RefreshKeyRows();
                if (GameManager.Instance != null && GameManager.Instance.Hud != null)
                {
                    GameManager.Instance.Hud.RefreshControls();
                }
                return;
            }
        }

        static string HelpText()
        {
            return
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Left)) + " / " +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Right)) + "　　左右走动\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Jump)) + "　　跳跃（猫跳不高，够不到就换个世界）\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Crouch)) + "　　蹲下，可以钻过排水管\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Interact)) + "　　挥爪互动：拨数字盘、拉拉杆、踩铁板\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Meow)) + "　　喵一声，藏起来的痕迹会显形\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Flip)) + "　　把世界翻过来（正常世界 ↔ 异世界）\n" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Hint)) + "　　要一条提示　　" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Coords)) + " 坐标　　" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Restart)) + " 重来　　" +
                KeyBindings.NameOf(KeyBindings.Get(GameAction.Pause)) + " 暂停";
        }

        public bool HelpVisible
        {
            get { return _help != null && _help.activeSelf; }
        }

        public void ShowLevelComplete(string title, string body)
        {
            HideAll();
            _complete.SetActive(true);
            _completeTitle.text = title;
            _completeBody.text = body;
        }

        public void ShowWin()
        {
            HideAll();
            _win.SetActive(true);
            Text body = _winBody;
            if (body != null)
            {
                string names = "";
                for (int i = 0; i < 4; i++)
                {
                    if (SaveSystem.IsRescued(i)) names += Animals.NameOf(i) + "、";
                }
                if (names.Length > 0) names = names.Substring(0, names.Length - 1);
                body.text = names + "都回到了自己的展馆。\n" +
                            "地平线恢复了原样，异世界再也不会有人掉进去。\n\n" +
                            "—— 小猫拯救动物园 · 完 ——";
            }
        }

        public bool AnyVisible
        {
            get
            {
                return (_main != null && _main.activeSelf) || (_select != null && _select.activeSelf) ||
                       (_pause != null && _pause.activeSelf) || (_complete != null && _complete.activeSelf) ||
                       (_win != null && _win.activeSelf) || (_help != null && _help.activeSelf) ||
                       (_keys != null && _keys.activeSelf);
            }
        }
    }
}

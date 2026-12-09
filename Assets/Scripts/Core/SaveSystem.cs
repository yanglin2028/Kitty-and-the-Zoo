// ---------------------------------------------------------------------------
//  SaveSystem.cs - tiny PlayerPrefs progress store.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public static class SaveSystem
    {
        const string KeyUnlocked = "kz_unlocked";
        const string KeyRescued = "kz_rescued";
        const string KeyHints = "kz_hints";
        const string KeyPrologue = "kz_prologue_v1";

        /// <summary>The cold open plays once on a fresh save; the menu can replay it.</summary>
        public static bool PrologueSeen
        {
            get { return PlayerPrefs.GetInt(KeyPrologue, 0) == 1; }
            set
            {
                PlayerPrefs.SetInt(KeyPrologue, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Highest level index the player may enter.</summary>
        public static int UnlockedLevel
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 0), 0, LevelLibrary.Count - 1); }
        }

        public static void UnlockLevel(int index)
        {
            if (index > UnlockedLevel)
            {
                PlayerPrefs.SetInt(KeyUnlocked, index);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Bit mask of the four baby animals that are already home.</summary>
        public static int RescuedMask
        {
            get { return PlayerPrefs.GetInt(KeyRescued, 0); }
        }

        public static bool IsRescued(int animalIndex)
        {
            return (RescuedMask & (1 << animalIndex)) != 0;
        }

        public static void MarkRescued(int animalIndex)
        {
            PlayerPrefs.SetInt(KeyRescued, RescuedMask | (1 << animalIndex));
            PlayerPrefs.Save();
        }

        public static int RescuedCount()
        {
            int mask = RescuedMask;
            int n = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        public static bool HintsEnabled
        {
            get { return PlayerPrefs.GetInt(KeyHints, 1) == 1; }
            set
            {
                PlayerPrefs.SetInt(KeyHints, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(KeyUnlocked);
            PlayerPrefs.DeleteKey(KeyRescued);
            PlayerPrefs.Save();
        }

        /// <summary>Used by the editor smoke test so it does not disturb real progress.</summary>
        public static void Snapshot(out int unlocked, out int mask)
        {
            unlocked = PlayerPrefs.GetInt(KeyUnlocked, 0);
            mask = PlayerPrefs.GetInt(KeyRescued, 0);
        }

        public static void Restore(int unlocked, int mask)
        {
            PlayerPrefs.SetInt(KeyUnlocked, unlocked);
            PlayerPrefs.SetInt(KeyRescued, mask);
            PlayerPrefs.Save();
        }
    }

    /// <summary>The four babies Kitty has to bring home.</summary>
    public static class Animals
    {
        public static readonly string[] Names = { "飞云", "袋鼠", "火烈鸟", "猎豹" };
        public static readonly string[] Species = { "大熊猫", "袋鼠", "火烈鸟", "猎豹" };
        public static readonly string[] Sprites =
        {
            "animal_panda", "animal_kangaroo", "animal_flamingo", "animal_cheetah"
        };
        public static readonly string[] Lines =
        {
            "唔……先给我一根竹子，我什么都告诉你。",
            "看好了——我能从这里一下跳到那儿！",
            "站歪一点点……它们会笑我的。",
            "想那么多干嘛？跟紧我！"
        };

        public static string NameOf(int i)
        {
            return (i >= 0 && i < Names.Length) ? Names[i] : "小动物";
        }

        public static string SpriteOf(int i)
        {
            return (i >= 0 && i < Sprites.Length) ? Sprites[i] : "icon_paw";
        }

        public static readonly string[] Portraits =
        {
            "animal_panda_portrait", "animal_kangaroo_portrait",
            "animal_flamingo_portrait", "animal_cheetah_portrait"
        };

        /// <summary>Portrait sprite for the HUD slot / dialogue box, falling back to
        /// the plain little standing sprite when the portrait art is absent.</summary>
        public static string PortraitOf(int i)
        {
            if (i < 0 || i >= Portraits.Length) return "icon_paw";
            return SpriteBank.Has(Portraits[i]) ? Portraits[i] : SpriteOf(i);
        }

        public static string LineOf(int i)
        {
            return (i >= 0 && i < Lines.Length) ? Lines[i] : "谢谢你。";
        }
    }
}

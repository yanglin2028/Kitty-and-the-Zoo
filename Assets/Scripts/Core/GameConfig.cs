// ---------------------------------------------------------------------------
//  Kitty and the Zoo  /  小猫拯救动物园
//  GameConfig.cs  -  global tuning constants, palette, small math helpers.
//  Every other script reads its numbers from here so the whole game can be
//  re-tuned from one place.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    /// <summary>Which reality an object belongs to.</summary>
    public enum WorldSide
    {
        Both = 0,       // exists in both worlds, position mirrors with the camera
        NormalOnly = 1, // only exists in 正常世界 (lower half of the screen)
        MirrorOnly = 2  // only exists in 异世界 (upper half of the screen)
    }

    /// <summary>Visual theme of an exhibit.</summary>
    public enum GameTheme
    {
        Plaza = 0,
        Panda = 1,
        Kangaroo = 2,
        Flamingo = 3,
        Cheetah = 4,
        Passage = 5
    }

    public static class GameConfig
    {
        // ---- rendering -----------------------------------------------------
        public const float PixelsPerUnit = 128f;
        public const float CameraSize = 5.6f;
        public const float CameraDamping = 7.5f;
        public const float UiReferenceWidth = 1920f;
        public const float UiReferenceHeight = 1080f;

        // ---- physics -------------------------------------------------------
        public const float Gravity = 32f;
        public const float MaxFallSpeed = 22f;

        // ---- the cat -------------------------------------------------------
        public const float MoveSpeed = 6.4f;
        public const float GroundAccel = 70f;
        public const float AirAccel = 45f;
        public const float JumpSpeed = 12.4f;    // ~2.4 units of jump height
        public const float CoyoteTime = 0.10f;
        public const float JumpBuffer = 0.12f;
        public const float PlayerWidth = 0.72f;
        public const float PlayerHeight = 0.92f;
        public const float CrouchHeight = 0.44f;
        public const float FlipCooldown = 0.30f;
        public const float InteractRadius = 1.6f;
        public const float MeowRadius = 5.0f;

        // ---- level rules ---------------------------------------------------
        public const float VoidLimit = 14f;      // fall past this and you respawn
        public const float RespawnDelay = 0.65f;
        public const float AnimalTouchRadius = 1.1f;

        // ---- hints (the three level hint system from the design doc) --------
        public const float HintLevel2Time = 35f; // L2 environmental clue
        public const float HintLevel3Time = 75f; // L3 pointing hint

        // ---- palette -------------------------------------------------------
        public static readonly Color Ink = new Color(0.165f, 0.133f, 0.200f, 1f);
        public static readonly Color Paper = new Color(0.984f, 0.965f, 0.925f, 1f);
        public static readonly Color NormalTint = new Color(1f, 1f, 1f, 1f);
        public static readonly Color MirrorTint = new Color(0.62f, 0.64f, 0.60f, 1f);
        public static readonly Color MirrorSky = new Color(0.18f, 0.13f, 0.32f, 1f);
        public static readonly Color UiGold = new Color(1f, 0.80f, 0.35f, 1f);
        public static readonly Color UiGreen = new Color(0.45f, 0.86f, 0.52f, 1f);
        public static readonly Color UiRed = new Color(0.95f, 0.42f, 0.42f, 1f);
        public static readonly Color UiPanel = new Color(0.10f, 0.08f, 0.16f, 0.82f);

        public static Color TileTint(GameTheme theme, bool mirror)
        {
            Color c;
            switch (theme)
            {
                case GameTheme.Panda: c = new Color(0.78f, 0.90f, 0.78f, 1f); break;
                case GameTheme.Kangaroo: c = new Color(0.98f, 0.90f, 0.72f, 1f); break;
                case GameTheme.Flamingo: c = new Color(0.80f, 0.95f, 0.95f, 1f); break;
                case GameTheme.Cheetah: c = new Color(1f, 0.90f, 0.76f, 1f); break;
                case GameTheme.Passage: c = new Color(0.82f, 0.78f, 1f, 1f); break;
                default: c = new Color(0.90f, 0.92f, 0.96f, 1f); break;
            }
            return mirror ? c * MirrorTint : c;
        }

        public static string TileName(GameTheme theme)
        {
            switch (theme)
            {
                case GameTheme.Panda: return "tile_panda";
                case GameTheme.Kangaroo: return "tile_kangaroo";
                case GameTheme.Flamingo: return "tile_flamingo";
                case GameTheme.Cheetah: return "tile_cheetah";
                default: return "tile_plaza";
            }
        }

        /// <summary>Lower-case key used by the art set (panda_top, sky_panda, ...).</summary>
        public static string ThemeKey(GameTheme theme)
        {
            switch (theme)
            {
                case GameTheme.Panda: return "panda";
                case GameTheme.Kangaroo: return "kangaroo";
                case GameTheme.Flamingo: return "flamingo";
                case GameTheme.Cheetah: return "cheetah";
                case GameTheme.Passage: return "mirror";
                default: return "plaza";
            }
        }

        public static string ThemeName(GameTheme theme)
        {
            switch (theme)
            {
                case GameTheme.Panda: return "熊猫馆";
                case GameTheme.Kangaroo: return "澳洲袋鼠区";
                case GameTheme.Flamingo: return "火烈鸟湖";
                case GameTheme.Cheetah: return "猎豹区";
                case GameTheme.Passage: return "异世界·通道核心";
                default: return "正门广场";
            }
        }
    }

    public static class MirrorMath
    {
        /// <summary>Vertical mirror of a Y coordinate across the horizon.</summary>
        public static float FlipY(float y, float horizon)
        {
            return 2f * horizon - y;
        }

        public static Vector2 Flip(Vector2 v, float horizon)
        {
            return new Vector2(v.x, 2f * horizon - v.y);
        }

        /// <summary>Mirror a rectangle across the horizon. Height stays positive.</summary>
        public static Rect FlipRect(Rect r, float horizon)
        {
            float top = r.yMax;
            float newBottom = 2f * horizon - top;
            return new Rect(r.x, newBottom, r.width, r.height);
        }

        /// <summary>The "up" direction for whatever way gravity currently pulls.</summary>
        public static float UpSign()
        {
            return Physics2D.gravity.y > 0f ? -1f : 1f;
        }
    }

    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float p = 1f - t;
            return 1f - p * p * p;
        }

        public static float InOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(t)) - 1f) * 0.5f;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            const float s = 1.70158f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }

        /// <summary>Frame-rate independent exponential approach.</summary>
        public static float Damp(float current, float target, float speed, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
        }
    }
}

// ---------------------------------------------------------------------------
//  LevelData.cs - the data model the level library and the level builder share.
//
//  Authoring rule (this is the whole mirror design in one sentence):
//    - everything is authored in 正常世界 coordinates
//    - WorldSide.Both       exists in both worlds; in 异世界 it appears mirrored
//                           across Horizon (position.y -> 2*Horizon - y)
//    - WorldSide.NormalOnly exists only in 正常世界, at the authored spot
//    - WorldSide.MirrorOnly exists only in 异世界, at the authored spot
//
//  Because the cat's whole body flips with gravity, an object placed in the
//  upper half (y between ~0.3 and ~2.4) can only ever be reached in 异世界,
//  and one placed in the lower half only in 正常世界.  That is the puzzle.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public enum EntityKind
    {
        Lever = 0,
        Plate = 1,
        Dial = 2,
        Cage = 3,
        HiddenSpot = 4,
        Block = 5,
        Spring = 6,
        Sign = 7,
        Portal = 8,
        Burrow = 9,
        Vex = 10,
        Animal = 11,
        Prop = 12,
        Gate = 13,
        BouncePad = 14
    }

    public enum PuzzleKind
    {
        HiddenObjects = 0,  // 观察找物
        NumberLock = 1,     // 数字 / 字母锁
        PushBlock = 2,      // 组合运用 (空间)
        Sequence = 3,       // 顺序排列
        TimedLevers = 4,    // 机关操作 (限时 · 时序)
        Finale = 5          // 终局 · 综合运用
    }

    public class SolidDef
    {
        public Rect Rect;
        public WorldSide Side = WorldSide.Both;
        public bool OneWay;
        public bool NoCollider;
        public string Sprite;          // null => the level theme tile
        public Color Tint = Color.white;
    }

    public class EntityDef
    {
        public EntityKind Kind = EntityKind.Prop;
        public string Id = "";
        public string Sprite = "";
        public Vector2 Pos;
        public float Scale = 1f;
        public Vector2 Size = new Vector2(1f, 1f);
        public WorldSide Side = WorldSide.Both;
        public string Text = "";
        public int Num;
        public float Power = 1f;
        public Color Tint = Color.white;
        public bool OrderMatters;
    }

    public class PuzzleDef
    {
        public string Id = "";
        public PuzzleKind Kind = PuzzleKind.HiddenObjects;
        public string Objective = "";
        public string Hint1 = "";
        public string Hint2 = "";
        public string Hint3 = "";
        public string Code = "";                    // NumberLock
        public int Count = 3;                       // HiddenObjects
        public float TimeLimit;                     // whole-puzzle timer, 0 = none
        public float StepTimeout;                   // per-step timer for Sequence
        public string[] Order = new string[0];      // part ids in the required order
        public string CageId = "";                  // cage opened when solved
        public string GateId = "";                  // gate opened when solved
    }

    public class LevelDef
    {
        public string Id = "L0";
        public string Title = "";
        public string Spot = "";
        public GameTheme Theme = GameTheme.Plaza;
        public float Horizon;
        public Rect CameraBounds = new Rect(-8f, -6f, 80f, 12f);
        public Vector2 Spawn = new Vector2(1f, -1.5f);
        public int AnimalIndex = -1;

        public string IntroSpeaker = "";
        public string IntroLine = "";
        public string OutroSpeaker = "";
        public string OutroLine = "";

        public readonly List<SolidDef> Solids = new List<SolidDef>();
        public readonly List<EntityDef> Entities = new List<EntityDef>();
        public readonly List<PuzzleDef> Puzzles = new List<PuzzleDef>();

        // ------------------------------------------------------------------
        //  fluent authoring helpers
        // ------------------------------------------------------------------
        public LevelDef Solid(float x, float y, float w, float h)
        {
            return Solid(x, y, w, h, WorldSide.Both, false);
        }

        public LevelDef Solid(float x, float y, float w, float h, WorldSide side)
        {
            return Solid(x, y, w, h, side, false);
        }

        public LevelDef Solid(float x, float y, float w, float h, WorldSide side, bool oneWay)
        {
            SolidDef s = new SolidDef();
            s.Rect = new Rect(x, y, w, h);
            s.Side = side;
            s.OneWay = oneWay;
            Solids.Add(s);
            return this;
        }

        /// <summary>A solid drawn with its own art instead of the level's floor tile.
        /// Used for the hanging canopies of 袋鼠区, which are branches, not ground.</summary>
        public LevelDef SolidArt(float x, float y, float w, float h, WorldSide side, string sprite)
        {
            SolidDef s = new SolidDef();
            s.Rect = new Rect(x, y, w, h);
            s.Side = side;
            s.Sprite = sprite;
            Solids.Add(s);
            return this;
        }

        public LevelDef Deco(string sprite, float x, float y, float scale)
        {
            return Deco(sprite, x, y, scale, WorldSide.Both, 0);
        }

        public LevelDef Deco(string sprite, float x, float y, float scale, WorldSide side)
        {
            return Deco(sprite, x, y, scale, side, 0);
        }

        public LevelDef Deco(string sprite, float x, float y, float scale, WorldSide side, int num)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Prop;
            e.Sprite = sprite;
            e.Pos = new Vector2(x, y);
            e.Scale = scale;
            e.Side = side;
            e.Num = num;
            Entities.Add(e);
            return this;
        }

        public LevelDef Sign(float x, float y, string text)
        {
            return Sign(x, y, text, WorldSide.Both);
        }

        public LevelDef Sign(float x, float y, string text, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Sign;
            e.Sprite = "sign";
            e.Pos = new Vector2(x, y);
            e.Text = text;
            e.Side = side;
            e.Scale = 1f;
            Entities.Add(e);
            return this;
        }

        public LevelDef Hidden(string id, float x, float y, string label, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.HiddenSpot;
            e.Id = id;
            e.Sprite = "hidden_spot";
            e.Pos = new Vector2(x, y);
            e.Text = label;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Lever(string id, float x, float y, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Lever;
            e.Id = id;
            e.Sprite = "lever_left";
            e.Pos = new Vector2(x, y);
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Plate(string id, float x, float y, int order, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Plate;
            e.Id = id;
            e.Sprite = "plate_up";
            e.Pos = new Vector2(x, y);
            e.Num = order;
            e.Side = side;
            e.Size = new Vector2(1.5f, 0.4f);
            Entities.Add(e);
            return this;
        }

        public LevelDef Dial(string id, float x, float y, int startDigit, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Dial;
            e.Id = id;
            e.Sprite = "dial";
            e.Pos = new Vector2(x, y);
            e.Num = startDigit;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Cage(string id, float x, float y, int animal, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Cage;
            e.Id = id;
            e.Sprite = "cage";
            e.Pos = new Vector2(x, y);
            e.Num = animal;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Block(string id, float x, float y, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Block;
            e.Id = id;
            e.Sprite = "block";
            e.Pos = new Vector2(x, y);
            e.Side = side;
            e.Size = new Vector2(1.6f, 1f);
            Entities.Add(e);
            return this;
        }

        public LevelDef Spring(string id, float x, float y, float power, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Spring;
            e.Id = id;
            e.Sprite = "spring";
            e.Pos = new Vector2(x, y);
            e.Power = power;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        /// <summary>弹跳蘑菇：踩上去就把猫弹开（方向跟重力走，见 BouncePad.cs）。</summary>
        public LevelDef Bounce(string id, float x, float y, float power, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.BouncePad;
            e.Id = id;
            e.Sprite = "bounce_pad";
            e.Pos = new Vector2(x, y);
            e.Power = power;
            e.Scale = 1.15f;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Portal(string id, float x, float y)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Portal;
            e.Id = id;
            e.Sprite = "portal";
            e.Pos = new Vector2(x, y);
            e.Scale = 1.4f;
            Entities.Add(e);
            return this;
        }

        public LevelDef Burrow(string id, float x, float y, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Burrow;
            e.Id = id;
            e.Sprite = "burrow";
            e.Pos = new Vector2(x, y);
            e.Scale = 1.1f;
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Gate(string id, float x, float y, float w, float h, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Gate;
            e.Id = id;
            e.Sprite = "gate";
            e.Pos = new Vector2(x, y);
            e.Size = new Vector2(w, h);
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Vex(float x, float y, WorldSide side)
        {
            EntityDef e = new EntityDef();
            e.Kind = EntityKind.Vex;
            e.Sprite = "cat_vex_idle";
            e.Pos = new Vector2(x, y);
            e.Side = side;
            Entities.Add(e);
            return this;
        }

        public LevelDef Puzzle(PuzzleDef p)
        {
            Puzzles.Add(p);
            return this;
        }
    }
}

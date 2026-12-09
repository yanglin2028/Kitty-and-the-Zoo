// ---------------------------------------------------------------------------
//  LevelBuilder.cs - turns a LevelDef into real GameObjects.
//
//  It always builds *both* worlds: the authored geometry goes into NormalRoot,
//  and (for WorldSide.Both pieces) a vertically mirrored copy goes into
//  MirrorRoot.  Nothing is created or destroyed while playing, so flipping is
//  just a matter of switching which root is solid.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public static class LevelBuilder
    {
        public static LevelInstance Build(LevelDef def, Transform parent)
        {
            LevelInstance level = new LevelInstance();
            level.Def = def;

            GameObject normalGo = new GameObject("NormalWorld");
            normalGo.transform.SetParent(parent, false);
            level.NormalRoot = normalGo.AddComponent<WorldRoot>();

            GameObject mirrorGo = new GameObject("MirrorWorld");
            mirrorGo.transform.SetParent(parent, false);
            level.MirrorRoot = mirrorGo.AddComponent<WorldRoot>();

            GameObject entityGo = new GameObject("Entities");
            entityGo.transform.SetParent(parent, false);
            level.EntityRoot = entityGo.transform;

            for (int i = 0; i < def.Solids.Count; i++)
            {
                SolidDef s = def.Solids[i];
                if (s.Side == WorldSide.Both)
                {
                    CreateSolid(level, s, level.NormalRoot, false);
                    CreateSolid(level, s, level.MirrorRoot, true);
                }
                else if (s.Side == WorldSide.NormalOnly)
                {
                    CreateSolid(level, s, level.NormalRoot, false);
                }
                else
                {
                    CreateSolid(level, s, level.MirrorRoot, false);
                }
            }

            for (int i = 0; i < def.Entities.Count; i++)
            {
                CreateEntity(level, def.Entities[i]);
            }

            level.NormalRoot.Cache();
            level.MirrorRoot.Cache();
            return level;
        }

        // -------------------------------------------------------------------
        static void CreateSolid(LevelInstance level, SolidDef def, WorldRoot root, bool mirrored)
        {
            Rect r = mirrored ? MirrorMath.FlipRect(def.Rect, level.Horizon) : def.Rect;

            GameObject go = new GameObject("solid");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(r.center.x, r.center.y, 0f);
            go.transform.localScale = Vector3.one;

            string spriteName = string.IsNullOrEmpty(def.Sprite)
                ? GameConfig.TileName(level.Def.Theme)
                : def.Sprite;
            string themeKey = GameConfig.ThemeKey(level.Def.Theme);
            // a proper surface tile on the top row, plain fill below it
            Sprite topTile = SpriteBank.GetFirst(themeKey + "_top", spriteName);
            Sprite fillTile = SpriteBank.GetFirst(themeKey + "_fill", spriteName);

            float unit = GameConfig.PixelsPerUnit;
            Sprite measure = topTile != null ? topTile : fillTile;
            float tileW = measure != null && measure.rect.width > 1f ? measure.rect.width / unit : 1f;
            float tileH = measure != null && measure.rect.height > 1f ? measure.rect.height / unit : 1f;
            if (tileW < 0.05f) tileW = 1f;
            if (tileH < 0.05f) tileH = 1f;

            Color tint = GameConfig.TileTint(level.Def.Theme, mirrored);
            if (def.Tint != Color.white) tint *= def.Tint;

            // Fill the rectangle with whole tile sprites instead of relying on the
            // sprite renderer's tiled draw mode, which needs the texture wrap mode
            // to be Repeat.  Explicit children always look right.
            int cols = Mathf.Max(1, Mathf.CeilToInt(r.width / tileW));
            int rows = Mathf.Max(1, Mathf.CeilToInt(r.height / tileH));
            for (int cy = 0; cy < rows; cy++)
            {
                Sprite tile = cy == rows - 1 ? topTile : fillTile;
                for (int cx = 0; cx < cols; cx++)
                {
                    float w = Mathf.Min(tileW, r.width - cx * tileW);
                    float h = Mathf.Min(tileH, r.height - cy * tileH);
                    if (w <= 0.01f || h <= 0.01f) continue;

                    GameObject t = new GameObject("tile");
                    t.transform.SetParent(go.transform, false);
                    t.transform.localPosition = new Vector3(
                        -r.width * 0.5f + cx * tileW + w * 0.5f,
                        -r.height * 0.5f + cy * tileH + h * 0.5f, 0f);
                    t.transform.localScale = new Vector3(w / tileW, h / tileH, 1f);

                    SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = tile;
                    sr.color = tint;
                    sr.sortingOrder = 0;
                    sr.flipY = mirrored;
                }
            }

            if (!def.NoCollider)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(r.width, r.height);
                box.offset = Vector2.zero;
            }
        }

        // -------------------------------------------------------------------
        //  adopting a level that was baked into the scene
        // -------------------------------------------------------------------
        /// <summary>Take over the GameObjects that already exist in the scene instead
        /// of building new ones.  Everything the editor saved is kept: move a
        /// platform, re-skin a sign, delete a decor sprite and the game follows.
        /// Only the private references (which Unity does not serialise) are relinked.</summary>
        public static LevelInstance Adopt(LevelDef def, BakedLevel baked)
        {
            LevelInstance level = new LevelInstance();
            level.Def = def;
            level.Adopted = true;
            level.NormalRoot = baked.NormalRoot;
            level.MirrorRoot = baked.MirrorRoot;
            level.EntityRoot = baked.EntityRoot != null ? baked.EntityRoot : baked.transform;

            WorldEntity[] entities = baked.GetComponentsInChildren<WorldEntity>(true);
            for (int i = 0; i < entities.Length; i++)
            {
                WorldEntity e = entities[i];
                if (e == null) continue;

                Vector3 lp = e.transform.localPosition;
                e.Home = new Vector2(lp.x, lp.y);
                e.Horizon = def.Horizon;
                if (e.Renderer == null) e.Renderer = e.GetComponent<SpriteRenderer>();
                e.Level = level;
                e.Rebind();

                Dial dial = e as Dial;
                if (dial != null) dial.CaptureInitialDigit();

                e.ResetToInitial();
                level.Register(e);
            }

            // the player usually lives in the scene too
            CatController cat = baked.GetComponentInChildren<CatController>(true);
            if (cat != null)
            {
                cat.Level = level;
                level.Player = cat;
            }

            if (level.NormalRoot != null) level.NormalRoot.Cache();
            if (level.MirrorRoot != null) level.MirrorRoot.Cache();
            return level;
        }

        // -------------------------------------------------------------------
        static void CreateEntity(LevelInstance level, EntityDef d)
        {
            switch (d.Kind)
            {
                case EntityKind.Prop: CreateProp(level, d); break;
                case EntityKind.Sign: CreateSign(level, d); break;
                case EntityKind.HiddenSpot: CreateHidden(level, d); break;
                case EntityKind.Lever: CreateLever(level, d); break;
                case EntityKind.Plate: CreatePlate(level, d); break;
                case EntityKind.Dial: CreateDial(level, d); break;
                case EntityKind.Cage: CreateCage(level, d); break;
                case EntityKind.Gate: CreateGate(level, d); break;
                case EntityKind.Block: CreateBlock(level, d); break;
                case EntityKind.Spring: CreateSpring(level, d); break;
                case EntityKind.BouncePad: CreateBouncePad(level, d); break;
                case EntityKind.Portal: CreatePortal(level, d); break;
                case EntityKind.Burrow: CreateBurrow(level, d); break;
                case EntityKind.Vex: CreateVex(level, d); break;
            }
        }

        static T NewEntity<T>(LevelInstance level, EntityDef d, string sprite, float scale, int order)
            where T : WorldEntity
        {
            GameObject go = new GameObject(d.Kind.ToString() + (string.IsNullOrEmpty(d.Id) ? "" : "_" + d.Id));
            go.transform.SetParent(level.EntityRoot, false);
            go.transform.localPosition = new Vector3(d.Pos.x, d.Pos.y, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteBank.Get(sprite);
            sr.sortingOrder = order;

            T comp = go.AddComponent<T>();
            comp.Id = d.Id;
            comp.Side = d.Side;
            comp.Home = d.Pos;
            comp.Horizon = level.Horizon;
            comp.Renderer = sr;
            comp.Level = level;
            level.Register(comp);
            return comp;
        }

        static void CreateProp(LevelInstance level, EntityDef d)
        {
            WorldEntity e = NewEntity<WorldEntity>(level, d, d.Sprite, d.Scale, 4);
            if (d.Num > 0)
            {
                GameObject label = new GameObject("num");
                label.transform.SetParent(e.transform, false);
                label.transform.localPosition = new Vector3(0f, 0.62f / Mathf.Max(0.01f, d.Scale), 0f);
                SpriteRenderer lr = label.AddComponent<SpriteRenderer>();
                lr.sprite = BitmapFont.Make(d.Num.ToString(), GameConfig.Ink, 5);
                lr.sortingOrder = 6;
                e.ExtraRenderers = new SpriteRenderer[] { lr };
            }
        }

        static void CreateSign(LevelInstance level, EntityDef d)
        {
            SignPost s = NewEntity<SignPost>(level, d, "sign", 1f, 4);
            s.Text = d.Text;
        }

        static void CreateHidden(LevelInstance level, EntityDef d)
        {
            HiddenSpot h = NewEntity<HiddenSpot>(level, d, "hidden_spot", 0.85f, 12);
            h.Label = d.Text;
        }

        static void CreateLever(LevelInstance level, EntityDef d)
        {
            NewEntity<Lever>(level, d, "lever_left", 1f, 12);
        }

        static void CreatePlate(LevelInstance level, EntityDef d)
        {
            PressurePlate p = NewEntity<PressurePlate>(level, d, "plate_up", 1f, 6);
            p.Order = d.Num;
            p.FlipSpriteInMirror = true;
        }

        static void CreateDial(LevelInstance level, EntityDef d)
        {
            Dial dial = NewEntity<Dial>(level, d, "dial", 0.9f, 12);
            dial.SetDigit(d.Num);
            dial.BuildDigit();
            dial.CaptureInitialDigit();
        }

        static void CreateCage(LevelInstance level, EntityDef d)
        {
            Cage cage = NewEntity<Cage>(level, d, "cage", 1f, 8);
            cage.Build(d.Num);
        }

        static void CreateGate(LevelInstance level, EntityDef d)
        {
            Gate gate = NewEntity<Gate>(level, d, "gate", 1f, 5);
            gate.Size = d.Size;
            BoxCollider2D box = gate.gameObject.AddComponent<BoxCollider2D>();
            box.size = d.Size;
            box.offset = Vector2.zero;
            gate.Build();
        }

        static void CreateBlock(LevelInstance level, EntityDef d)
        {
            PushableBlock block = NewEntity<PushableBlock>(level, d, "block", 1f, 9);
            // stretch the crate instead of tiling it - a 1.6 wide crate drawn as
            // 1.6 tiles shows an ugly seam down the middle
            block.Renderer.drawMode = SpriteDrawMode.Simple;
            Sprite art = block.Renderer.sprite;
            float artW = art != null && art.rect.width > 1f ? art.rect.width / GameConfig.PixelsPerUnit : 1f;
            float artH = art != null && art.rect.height > 1f ? art.rect.height / GameConfig.PixelsPerUnit : 1f;
            block.transform.localScale = new Vector3(d.Size.x / artW, d.Size.y / artH, 1f);

            Rigidbody2D body = block.gameObject.AddComponent<Rigidbody2D>();
            BoxCollider2D box = block.gameObject.AddComponent<BoxCollider2D>();
            // the collider lives on the scaled root, so keep its size in local units
            box.size = new Vector2(artW, artH);
            box.offset = Vector2.zero;
            block.Build();
            if (body != null) body.position = d.Pos;
        }

        static void CreateSpring(LevelInstance level, EntityDef d)
        {
            NewEntity<WorldEntity>(level, d, "spring", 1f, 8);
        }

        static void CreateBouncePad(LevelInstance level, EntityDef d)
        {
            BouncePad pad = NewEntity<BouncePad>(level, d, "bounce_pad", Mathf.Max(0.01f, d.Scale), 7);
            pad.Power = d.Power > 0f ? d.Power : 17f;
            pad.SetBaseScale(Mathf.Max(0.01f, d.Scale));
            pad.ResetToInitial();
        }

        static void CreatePortal(LevelInstance level, EntityDef d)
        {
            Portal p = NewEntity<Portal>(level, d, "portal", 1f, 10);
            p.SetBaseScale(d.Scale);
        }

        static void CreateBurrow(LevelInstance level, EntityDef d)
        {
            Burrow b = NewEntity<Burrow>(level, d, "burrow", 1f, 9);
            b.SetBaseScale(d.Scale);
        }

        static void CreateVex(LevelInstance level, EntityDef d)
        {
            VexActor v = NewEntity<VexActor>(level, d, "cat_vex_idle", 1f, 15);
            v.Line = "你以为你在救它？你只是在替我跑腿。";
        }
    }
}

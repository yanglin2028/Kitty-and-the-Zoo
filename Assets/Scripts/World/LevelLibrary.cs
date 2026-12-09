// ---------------------------------------------------------------------------
//  LevelLibrary.cs - the level data for the whole game.
//
//  第一关：熊猫馆 · 夜里的第一声哭喊（观察找物 + 数字锁）
//  第二关：袋鼠区 · 草坡、断崖与倒挂树冠（观察找物 + 组合运用 + 顺序排列 + 弹跳）
//
//  Geometry conventions (1 tile = 1 unit, the cat is 0.92 tall):
//    * the ground spine sits at y = -4 .. -3 (top face -3)
//    * the horizon is y = 0, so 异世界 mirrors that ground into a ceiling at +3
//    * 正常世界: standing on the ground her body covers y = -3.00 .. -2.08 and a
//      2.4 unit hop lifts her to about -0.6, so she can touch anything whose
//      centre is inside [-2.6, 0.0]
//    * 异世界: she stands with her head on the +3 ceiling and hops *down* to
//      about -0.3, so she can touch anything inside [0.0, 2.6] that only exists
//      over there.
//  That asymmetry is the whole puzzle: the trace, the third clue and the cage
//  all live in the upper half and can only be reached after pressing F.
//
//  A WorldSide.MirrorOnly *solid* is authored at its final position and is never
//  flipped; because gravity points at +y over there, the surface the cat walks
//  on is the rectangle's **lower** edge (its min-y face).  The hanging canopies
//  of 袋鼠区 are authored that way.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public static class LevelLibrary
    {
        static List<LevelDef> _levels;

        public static int Count
        {
            get { return Levels.Count; }
        }

        public static List<LevelDef> Levels
        {
            get
            {
                if (_levels == null) _levels = Build();
                return _levels;
            }
        }

        public static LevelDef Get(int index)
        {
            List<LevelDef> all = Levels;
            if (index < 0) index = 0;
            if (index >= all.Count) index = all.Count - 1;
            return all[index];
        }

        static List<LevelDef> Build()
        {
            List<LevelDef> list = new List<LevelDef>();
            list.Add(CoreLevel());
            list.Add(KangarooLevel());
            return list;
        }

        // ===================================================================
        //  第二关 · 袋鼠区  草坡、断崖与倒挂树冠
        //
        //  立项表给这一关写的是"组合运用（空间·弹跳）"：
        //  袋鼠被异世界的断崖隔在对岸，玩家要把正常世界推来的石块，与异世界
        //  倒挂的树冠接成一条弹跳路线。这一版把它拆成三个谜题 + 一段弹跳移动：
        //
        //    P1 观察找物   三处弹跳落点的痕迹（两界各藏一些）   → 升起闸门 1
        //    P2 组合运用   把石块推上"异世界天花板上的铁板"     → 升起闸门 2
        //    P3 顺序排列   两界的四块踏板，限时依次踩中         → 打开笼子
        //    P4 空间·弹跳  踩着弹跳蘑菇越过断崖，够到笼子        → 救回袋鼠
        //
        //  场地骨架：
        //    * 地面 A x∈[-6,26]，地面 B x∈[34,60]，中间 x∈[26,34] 是断崖
        //      （两个世界同时断开，所以正常世界也跳不过去）
        //    * 异世界只有"倒挂树冠"可以落脚：落点面是矩形的下沿
        //    * 弹跳蘑菇挂在异世界天花板的断崖边上，把猫"往上"（也就是世界坐标
        //      的 -y）弹出去，正好够到近岸树冠
        // ===================================================================
        static LevelDef KangarooLevel()
        {
            LevelDef l = new LevelDef();
            l.Id = "L2";
            l.Title = "第二章 · 袋鼠区的草坡与断崖";
            l.Spot = "大连森林动物园 · 澳洲袋鼠区";
            l.Theme = GameTheme.Kangaroo;
            l.Horizon = 0f;
            l.Spawn = new Vector2(0f, -1.6f);
            l.CameraBounds = new Rect(0f, 0f, 60f, 0f);
            l.AnimalIndex = 1;
            l.IntroSpeaker = "袋鼠";
            l.IntroLine = "看好了——我能从这里一下跳到那儿！";
            l.OutroSpeaker = "Vex";
            l.OutroLine = "跳得再高，也跳不出我给你留的坑。";

            // ---- 地面骨架：中间空出一道断崖 -------------------------------
            l.Solid(-6f, -4f, 32f, 1f);                            // A 区  x∈[-6,26]
            l.Solid(-6f, -5f, 32f, 1f);
            l.Solid(34f, -4f, 26f, 1f);                            // B 区  x∈[34,60]
            l.Solid(34f, -5f, 26f, 1f);

            // ---- 草坡：只属于正常世界，免得在异世界把天花板顶出一块 -------
            l.Solid(3f, -2.55f, 5f, 0.6f, WorldSide.NormalOnly);
            l.Solid(37f, -2.55f, 4f, 0.6f, WorldSide.NormalOnly);

            // ---- 异世界：倒挂的树冠（落点面 = 矩形的下沿）-----------------
            l.SolidArt(28.15f, -0.1f, 6.7f, 0.5f, WorldSide.MirrorOnly, "canopy"); // 近岸树冠
            l.SolidArt(33f, 1.0f, 4f, 0.5f, WorldSide.MirrorOnly, "canopy");       // 远岸树冠
            l.Solid(49f, 0.9f, 11f, 0.5f, WorldSide.MirrorOnly);                   // 吊笼子的棚子

            // ---- 弹跳蘑菇：挂在异世界天花板的断崖边上 ---------------------
            l.Bounce("bounce", 25.3f, 2.55f, 17f, WorldSide.MirrorOnly);

            // ---- P1 观察找物：三处弹跳落点的痕迹 ---------------------------
            l.Hidden("k1", 5f, -2.6f, "草叶上的一串落点", WorldSide.NormalOnly);
            l.Hidden("k2", 9f, -2.6f, "粗尾巴扫过的草痕", WorldSide.NormalOnly);
            l.Hidden("k3", 12f, 1.0f, "倒过来的落点", WorldSide.MirrorOnly);

            l.Gate("gate1", 14f, 0f, 1f, 7f, WorldSide.Both);

            // ---- P2 组合运用：石块被推上"异世界的铁板" ---------------------
            l.Block("crate", 17f, -2.4f, WorldSide.Both);            // 两界都有，翻过去它就在天花板上
            l.Plate("plate", 22.5f, 2.8f, 1, WorldSide.MirrorOnly);  // 铁板只在天花板上

            l.Gate("gate2", 24f, 0f, 1f, 7f, WorldSide.Both);

            // ---- P3 顺序排列：正常世界地面 2 块 + 异世界天花板 2 块 ----------
            l.Plate("n1", 36f, -2.85f, 1, WorldSide.NormalOnly);
            l.Plate("m1", 38.5f, 2.8f, 2, WorldSide.MirrorOnly);
            l.Plate("n2", 41f, -2.85f, 3, WorldSide.NormalOnly);
            l.Plate("m2", 43.5f, 2.8f, 4, WorldSide.MirrorOnly);

            // ---- P4 的终点：袋鼠的笼子吊在异世界的棚子下面 ------------------
            l.Cage("cage", 54f, 0.4f, 1, WorldSide.MirrorOnly);

            // ---- Vex：站在远岸树冠上等着看笑话 -----------------------------
            l.Vex(33f, 1.45f, WorldSide.MirrorOnly);

            // ---- 告示牌 ---------------------------------------------------
            l.Sign(3f, -2.6f, "A / D 移动　空格 跳跃　Q 喵叫　E 互动　F 把世界翻过来");
            l.Sign(11f, -2.6f, "草坡上有袋鼠的落点——按 Q 喵一声，它们才会显形");
            l.Sign(12f, 1.7f, "第三处落点在倒过来的这一边：翻过去，从天花板往下跳", WorldSide.MirrorOnly);
            l.Sign(18.5f, -2.6f, "石块能顶能推。铁板不在下面——它在异世界的天花板上（x ≈ 22.5）");
            l.Sign(22.5f, 1.6f, "把石块推到这块铁板上就行：按 F 翻过来，用头顶着它走", WorldSide.MirrorOnly);
            l.Sign(23.6f, -2.6f, "过了闸门就是断崖——两个世界都断了，先翻到异世界踩弹跳蘑菇");
            l.Sign(24.9f, 1.4f, "踩上弹跳蘑菇，把自己弹到对面树冠上", WorldSide.MirrorOnly);
            l.Sign(36.5f, -2.6f, "四块踏板要按顺序踩：正常 → 异世界 → 正常 → 异世界，每步只有 12 秒");
            l.Sign(47f, 2.2f, "笼子吊在棚子下面：在棚子前面往下跳，再荡进去", WorldSide.MirrorOnly);

            // ---- 场景点缀 -------------------------------------------------
            // y 都按「精灵底边正好落在地面顶面 y = -3」反推：
            //   grass_tuft 112x64 -> 0.50 高 -> -2.75 ；rock 112x72 -> 0.5625 -> -2.72
            //   fence 128x96 -> 0.75 高 -> -2.63 ；cliff 128x80 -> 0.625 -> -2.69
            //   icon_* 128x128 @ scale 0.5 -> 0.50 高 -> -2.75
            l.Deco("bamboo", 7.5f, -2.75f, 1f);
            l.Deco("block", 10.6f, -2.72f, 1f);
            l.Deco("icon_paw", 15.6f, -2.75f, 0.5f);
            l.Deco("bamboo", 20f, -2.75f, 1f);
            // 断崖两侧各压一块岩台，让「断」这件事看得出边
            l.Deco("block", 25.7f, -2.69f, 1f);
            l.Deco("block", 34.3f, -2.69f, 1f);
            l.Deco("block", 35.5f, -2.72f, 1f);
            l.Deco("bamboo", 39.5f, -2.75f, 1f);
            l.Deco("gate", 45f, -2.63f, 1f);
            l.Deco("icon_paw", 50f, -2.75f, 0.5f);
            l.Deco("icon_bell", 52f, -2.75f, 0.6f);
            l.Deco("bamboo", 56f, -2.75f, 1f);

            // ---- 谜题数据 -------------------------------------------------
            PuzzleDef p1 = new PuzzleDef();
            p1.Id = "P1";
            p1.Kind = PuzzleKind.HiddenObjects;
            p1.Count = 3;
            p1.Objective = "找齐 3 处弹跳痕迹，第一道闸门就会升起";
            p1.Hint1 = "先往右走几步，站在草地上按 Q 喵一声。藏在夜色里的痕迹会短暂显形，看到发光的印记就踩上去。";
            p1.Hint2 = "两处印记就在草坡上，一路往右喵过去就行。第三处不在这半边世界：按 F 翻到异世界，再从上方往下落。";
            p1.Hint3 = "翻到异世界后往右走到场地中间（坐标约 12），从上方落下就能踩到第三处。三处齐了，最右边的闸门会自动升起。";
            p1.Order = new string[] { "k1", "k2", "k3" };
            p1.GateId = "gate1";
            l.Puzzle(p1);

            PuzzleDef p2 = new PuzzleDef();
            p2.Id = "P2";
            p2.Kind = PuzzleKind.PushBlock;
            p2.Objective = "把石块推到异世界的铁板上，升起第二道闸门";
            p2.Hint1 = "石块挡路时不用跳过去：按住 A 或 D 直接朝它走，用身体顶，它就会一格一格往前挪。";
            p2.Hint2 = "铁板不在这半边：它贴在异世界的天花板上（坐标约 22.5）。按 F 翻过去，石块也会跟着翻到那边。";
            p2.Hint3 = "翻到异世界后，从左边顶住石块一路往右推到铁板上。石块压住铁板，右边的闸门就升起来了。";
            p2.Order = new string[] { "crate", "plate" };
            p2.GateId = "gate2";
            l.Puzzle(p2);

            PuzzleDef p3 = new PuzzleDef();
            p3.Id = "P3";
            p3.Kind = PuzzleKind.Sequence;
            p3.StepTimeout = 12f;
            p3.Objective = "按正确顺序踩完四块踏板，打开袋鼠的笼子";
            p3.Hint1 = "断崖对面有四块踏板。踩错顺序、或者间隔太久，都要从头再来——所以先看清规律再踩。";
            p3.Hint2 = "规律是「这边一块、那边一块」轮流踩：先在正常世界踩一块，再翻到异世界踩一块（它在天花板上）。";
            p3.Hint3 = "完整顺序是从左往右：正常世界 → 异世界 → 正常世界 → 异世界。每一步要在 12 秒内踩到，翻过去以后先落稳再踩下一块。";
            p3.Order = new string[] { "n1", "m1", "n2", "m2" };
            p3.CageId = "cage";
            l.Puzzle(p3);

            return l;
        }

        // ===================================================================
        static LevelDef CoreLevel()
        {
            LevelDef l = new LevelDef();
            l.Id = "CORE";
            l.Title = "熊猫馆 · 夜里的第一声哭喊";
            l.Spot = "大连森林动物园 · 熊猫馆";
            l.Theme = GameTheme.Panda;
            l.Horizon = 0f;
            l.Spawn = new Vector2(0f, -1.6f);
            l.CameraBounds = new Rect(0f, 0f, 42f, 0f);
            l.AnimalIndex = 0;
            l.IntroSpeaker = "Kitty";
            l.IntroLine = "这条路……只有我看得见。";
            l.OutroSpeaker = "飞云";
            l.OutroLine = "唔……先给我一根竹子，我什么都告诉你。";

            // ---- the spine, shared by both worlds --------------------------
            l.Solid(-6f, -4f, 56f, 1f);
            l.Solid(-6f, -5f, 56f, 1f);

            // ---- the drain pipe: 正常世界 only, and only a crouching cat fits
            l.Solid(12f, -2.30f, 3f, 4.1f, WorldSide.NormalOnly);

            // ---- 异世界: the shelf the cage hangs from ---------------------
            l.Solid(36f, 0.9f, 12f, 0.5f, WorldSide.MirrorOnly);

            // ---- notice boards ---------------------------------------------
            l.Sign(3f, -2.6f, "A / D 移动　空格 跳跃　Q 喵叫　E 互动　F 把世界翻过来");
            l.Sign(10.4f, -2.6f, "排水管太矮了——按住 S 蹲下来钻过去");
            l.Sign(17f, -2.1f, "石壁上的三道刻痕：按 E 或点左键加一格，Shift+E 或点右键退一格");
            l.Sign(23f, -2.6f, "第一道刻痕：门口的竹子，堆成了 3 捆");
            l.Sign(26.6f, -2.6f, "第二道刻痕：喂食牌上被啃出了 4 道印子");
            l.Sign(29f, 1.4f, "第三道刻痕（倒过来的）：只剩 1 根竹子没人要", WorldSide.MirrorOnly);

            // ---- scenery ---------------------------------------------------
            l.Deco("bamboo", 23.8f, -2.4f, 1f);
            l.Deco("bamboo", 24.9f, -2.4f, 1f);
            l.Deco("bamboo", 26f, -2.4f, 1f);
            l.Deco("bamboo", 44f, -2.4f, 1f);
            l.Deco("icon_paw", 5f, -2.5f, 0.5f);
            l.Deco("block", 34.5f, -2.5f, 0.8f);
            l.Deco("icon_bell", 45.2f, -2.5f, 0.6f);

            // ---- the three traces (观察找物) -------------------------------
            l.Hidden("h1", 7f, -2.6f, "湿脚印", WorldSide.NormalOnly);
            l.Hidden("h2", 9.5f, -2.6f, "一小撮熊猫毛", WorldSide.NormalOnly);
            l.Hidden("h3", 27f, 1.0f, "倒过来的爪印", WorldSide.MirrorOnly);

            // ---- the three dials (数字 / 字母锁) ---------------------------
            l.Dial("d1", 17f, -2.5f, 0, WorldSide.NormalOnly);
            l.Dial("d2", 19.2f, -2.5f, 0, WorldSide.NormalOnly);
            l.Dial("d3", 21.4f, -2.5f, 0, WorldSide.NormalOnly);

            // ---- the service gate: spans both worlds so it cannot be walked
            //      around, and rises when every trace has been found ----------
            l.Gate("gate", 32f, 0f, 1f, 7f, WorldSide.Both);

            // ---- 飞云's cage, hanging in 异世界 ----------------------------
            l.Cage("cage", 40f, 0.4f, 0, WorldSide.MirrorOnly);

            // ---- puzzles ---------------------------------------------------
            PuzzleDef p1 = new PuzzleDef();
            p1.Id = "P1";
            p1.Kind = PuzzleKind.HiddenObjects;
            p1.Count = 3;
            p1.Objective = "找齐 3 处痕迹，闸门就会升起";
            p1.Hint1 = "先往右走几步，对着地面按 Q 喵一声。夜色里的痕迹被喵到才会显形，显形后走过去踩住它。";
            p1.Hint2 = "两处痕迹就在起点右边不远处的地上。第三处在这一半世界找不到：按 F 翻过去，抬头看上面那半个世界。";
            p1.Hint3 = "翻到异世界后往右走到场地中间（坐标约 27），从上方往下落一下就能碰到第三处痕迹。三处齐了，闸门升起。";
            p1.Order = new string[] { "h1", "h2", "h3" };
            p1.GateId = "gate";
            l.Puzzle(p1);

            PuzzleDef p2 = new PuzzleDef();
            p2.Id = "P2";
            p2.Kind = PuzzleKind.NumberLock;
            p2.Code = "341";
            p2.Objective = "把三道刻痕拨成 3 → 4 → 1，打开笼子";
            p2.Hint1 = "三个圆盘就是三道刻痕。按 E 或点左键加一格，拨过头了按 Shift+E 或点右键退回来。";
            p2.Hint2 = "线索写在场地的木牌上：竹子 3 捆、喂食牌 4 道印子——所以前两位是 3 和 4，还差最后一位。";
            p2.Hint3 = "最后一位在异世界的牌子上：按 F 翻过去，走到场地中间（坐标约 29）看那块牌子，写着 1。按 3 → 4 → 1 拨好。";
            p2.Order = new string[] { "d1", "d2", "d3" };
            p2.CageId = "cage";
            l.Puzzle(p2);

            return l;
        }
    }
}

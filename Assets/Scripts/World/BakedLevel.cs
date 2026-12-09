// ---------------------------------------------------------------------------
//  BakedLevel.cs - marks a level that was *baked into the scene* by
//  KittyZoo → 生成可编辑关卡场景.
//
//  When this component is present the game does not build the level from
//  LevelLibrary at runtime: it adopts the GameObjects that are already sitting
//  in the scene, so anything you move, delete or re-skin in the editor is what
//  you actually play.  Without it (or in an empty scene) the game falls back to
//  building everything from LevelLibrary, which is what the headless smoke test
//  exercises.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public class BakedLevel : MonoBehaviour
    {
        [Tooltip("Which LevelDef in LevelLibrary this scene represents.")]
        public string LevelId = "CORE";

        [Tooltip("Geometry of 正常世界 (solid while the world is not flipped).")]
        public WorldRoot NormalRoot;

        [Tooltip("Geometry of 异世界, mirrored across Horizon.")]
        public WorldRoot MirrorRoot;

        [Tooltip("Parent of every interactable (levers, dials, cages, signs...).")]
        public Transform EntityRoot;
    }
}

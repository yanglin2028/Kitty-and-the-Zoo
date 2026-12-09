// ---------------------------------------------------------------------------
//  GameBootstrap.cs - the entry point.
//
//  There is no prefab and nothing to wire in the Inspector: as soon as the game
//  starts (in the editor or in a build) this creates the one object that owns
//  the GameManager, the HUD and the menus.  That also means pressing Play on a
//  completely empty scene still boots the whole game.
// ---------------------------------------------------------------------------
using UnityEngine;

namespace KittyZoo
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (Object.FindObjectOfType<GameManager>() != null) return;

            GameObject go = new GameObject("KittyZoo");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<GameManager>();

            GameManager gm = go.GetComponent<GameManager>();
            if (gm == null)
            {
                Debug.LogError("[KittyZoo] GameManager 没能挂上，游戏无法启动。");
                return;
            }
            gm.Boot();
            Debug.Log("[KittyZoo] 启动完成：小猫拯救动物园 · 熊猫馆核心关卡");
        }
    }
}

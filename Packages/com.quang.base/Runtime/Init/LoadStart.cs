using System;
using System.Collections;
using System.Collections.Generic;
using Quang.UI;
using Quang.DesignPattern;
using UnityEngine;
namespace Quang.Base.Init
{
    public class LoadStart : Singleton<LoadStart>
    {
        void Start()
        {
            // LoadStart auto-advances to GameScene. Loaded BY NAME, not build index: CryptoLoader
            // is a debug-only gate that can be unchecked in Build Settings for a release-style
            // run, which shifts every following scene's index down by one. A hardcoded index 2
            // then points past the end of the list ("Scene with build index: 2 couldn't be
            // loaded") or at the wrong scene. Name lookup is immune to index shifts either way.
            // With a LoadingScreen in the scene the bar runs for its Duration; without one, load at once.
            LoadingScreen loadingScreen = FindObjectOfType<LoadingScreen>();
            if (loadingScreen != null)
                Quang.Base.SceneGameManager.Ins.LoadingSceneAsync("GameScene", loadingScreen.Duration);
            else
                Quang.Base.SceneGameManager.Ins.LoadingSceneAsync("GameScene");
        }
    }
}
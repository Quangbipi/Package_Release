using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Quang.Base
{
    using Quang.DesignPattern;
    [DefaultExecutionOrder(-10)]
    public class SceneGameManager : Singleton<SceneGameManager>, IProgress
    {
        public Action<float> _OnLoadingProgress { get; set; }
        public event Action<int, float> OnLoadingScene;
        public event Action<int> OnSceneLoaded;

        private int _id = 0;

        public int Id => _id;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        public void LoadingSceneAsync(int id)
        {
            StartCoroutine(LoadSceneAsyncCoroutine(id));
        }
        public void LoadingSceneAsync(string sceneName)
        {
            StartCoroutine(LoadSceneAsyncCoroutine(sceneName));
        }

        /// <summary>
        /// Loads a scene but keeps the current one on screen for at least <paramref name="minSeconds"/>,
        /// reporting a smooth 0..1 progress. A load slower than that holds the bar until it is ready.
        /// While the loaded scene waits for activation Unity also holds back other async operations
        /// (Resources.LoadAsync, Addressables), so do not await one to finish during this window.
        /// </summary>
        public void LoadingSceneAsync(string sceneName, float minSeconds)
        {
            StartCoroutine(LoadSceneTimedCoroutine(sceneName, minSeconds));
        }

        /// <summary>The slower of elapsed time and real loading, 0..1.</summary>
        public static float TimedProgress(float elapsed, float minSeconds, float loadProgress)
        {
            float timed = minSeconds > 0f ? Mathf.Clamp01(elapsed / minSeconds) : 1f;
            return Mathf.Min(timed, Mathf.Clamp01(loadProgress / 0.9f));
        }

        private IEnumerator LoadSceneTimedCoroutine(string sceneName, float minSeconds)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            // Unity has already logged why (scene missing from Build Settings).
            if (asyncLoad == null) yield break;

            asyncLoad.allowSceneActivation = false;
            _id = SceneManager.GetSceneByName(sceneName).buildIndex;
            float elapsed = 0f;
            float progress = 0f;
            while (progress < 1f)
            {
                progress = TimedProgress(elapsed, minSeconds, asyncLoad.progress);
                OnLoadingScene?.Invoke(_id, progress);
                _OnLoadingProgress?.Invoke(progress);
                yield return null;
                // Unscaled: a paused timeScale must not freeze loading. Capped: a startup hitch
                // must not make the bar jump.
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            }

            asyncLoad.allowSceneActivation = true;
            while (!asyncLoad.isDone) yield return null;
            OnSceneLoaded?.Invoke(_id);
        }

        private IEnumerator LoadSceneAsyncCoroutine(int id)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(id);
            _id = id;
            while (!asyncLoad.isDone)
            {
                float loadingPercentage = Mathf.Clamp01(asyncLoad.progress / 0.9f);
                OnLoadingScene?.Invoke(_id, loadingPercentage);
                _OnLoadingProgress?.Invoke(loadingPercentage);
                // Update your loading UI with the percentage
                yield return null;
            }
            // Scene is fully loaded; hide loading UI
            OnSceneLoaded?.Invoke(_id);
        }

        private IEnumerator LoadSceneAsyncCoroutine(string sceneName)
        {
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            _id = SceneManager.GetSceneByName(sceneName).buildIndex;
            while (!asyncLoad.isDone)
            {
                float loadingPercentage = Mathf.Clamp01(asyncLoad.progress / 0.9f);
                OnLoadingScene?.Invoke(_id, loadingPercentage);
                _OnLoadingProgress?.Invoke(loadingPercentage);
                // Update your loading UI with the percentage
                yield return null;
            }
            // Scene is fully loaded; hide loading UI
            OnSceneLoaded?.Invoke(_id);
        }
    }
}
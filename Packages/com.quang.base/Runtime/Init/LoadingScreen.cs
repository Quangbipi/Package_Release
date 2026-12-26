using TMPro;
using UnityEngine;

namespace Quang.Base.Init
{
    /// <summary>
    /// Loading bar for the LoadStart scene. LoadStart reads <see cref="Duration"/> and drives the
    /// load; this component only displays the progress SceneGameManager reports.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        [SerializeField, Min(0f), Tooltip("Minimum seconds on screen before entering the game.")]
        float duration = 5f;
        [SerializeField, Tooltip("Bar fill over time. Must start at 0 and end at 1.")]
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.3f, 0.4f), new Keyframe(0.55f, 0.5f),
            new Keyframe(0.8f, 0.85f), new Keyframe(1f, 1f));
        [SerializeField, Tooltip("Its right anchor follows the progress, so sliced sprites keep their round ends.")]
        RectTransform fill;
        [SerializeField, Tooltip("Optional.")]
        TMP_Text percentText;
        SceneGameManager sceneManager;

        public float Duration => duration;

        void OnEnable()
        {
            SetProgress(0f);
            sceneManager = SceneGameManager.Ins;
            sceneManager._OnLoadingProgress += SetProgress;
        }

        void OnDisable()
        {
            // Cached: Ins would create a new manager if this runs while the app is quitting.
            if (sceneManager != null)
                sceneManager._OnLoadingProgress -= SetProgress;
        }

        void SetProgress(float progress)
        {
            float value = Mathf.Clamp01(curve.Evaluate(progress));
            if (fill != null)
                fill.anchorMax = new Vector2(value, fill.anchorMax.y);
            if (percentText != null)
                percentText.SetText("{0}%", Mathf.FloorToInt(value * 100f));
        }
    }
}

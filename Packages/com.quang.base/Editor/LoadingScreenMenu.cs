using Quang.Base.Init;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Quang.Base.Editor
{
    /// <summary>Builds a ready-to-skin LoadingScreen canvas in the open scene.</summary>
    public static class LoadingScreenMenu
    {
        [MenuItem("GameObject/UI/Quang Loading Screen")]
        public static void Create()
        {
            GameObject root = new GameObject("LoadingScreen", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform background = AddImage("Background", root.transform, new Color32(38, 50, 86, 255), false);
            Stretch(background, 0f);

            RectTransform bar = AddImage("Bar", root.transform, new Color32(20, 27, 48, 255), true);
            bar.anchorMin = new Vector2(0.12f, 0.14f);
            bar.anchorMax = new Vector2(0.88f, 0.14f);
            bar.sizeDelta = new Vector2(0f, 56f);

            RectTransform area = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(bar, false);
            Stretch(area, 8f);
            RectTransform fill = AddImage("Fill", area, new Color32(255, 196, 46, 255), true);
            Stretch(fill, 0f);

            GameObject label = new GameObject("Percent", typeof(RectTransform));
            label.transform.SetParent(bar, false);
            TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
            // Above the bar: white text is unreadable once the fill passes under it.
            text.rectTransform.anchorMin = new Vector2(0f, 1f);
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = new Vector2(0f, 60f);
            text.rectTransform.anchoredPosition = new Vector2(0f, 42f);
            text.text = "0%";
            text.fontSize = 44f;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;

            LoadingScreen screen = root.AddComponent<LoadingScreen>();
            SerializedObject serialized = new SerializedObject(screen);
            serialized.FindProperty("fill").objectReferenceValue = fill;
            serialized.FindProperty("percentText").objectReferenceValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Undo.RegisterCreatedObjectUndo(root, "Create Loading Screen");
            Selection.activeGameObject = root;
        }

        static RectTransform AddImage(string name, Transform parent, Color color, bool rounded)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (rounded)
            {
                image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                image.type = Image.Type.Sliced;
            }
            return image.rectTransform;
        }

        static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}

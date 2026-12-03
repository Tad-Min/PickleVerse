// Mục đích tệp: thành phần giao diện Style Bindings.
// Nhóm chức năng: lưu và áp dụng cài đặt trải nghiệm, đồ họa, âm thanh và điều khiển. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PickleVerse.Settings
{
    [ExecuteAlways, DefaultExecutionOrder(-200)]
    [AddComponentMenu("PickleVerse/UI/Style Bindings")]
    public sealed class UiStyleBindings : MonoBehaviour
    {
        [Serializable] struct TintGroup
        {
            public UiColorRole role;
            [UiStyleTargetPath]
            public Graphic[] targets;
        }
        [Serializable] struct MaterialGroup
        {
            public UiMaterialRole role;
            [UiStyleTargetPath]
            public UnityEngine.UI.Image[] targets;
        }
        [Serializable] struct FontGroup
        {
            public UiFontRole role;
            [UiStyleTargetPath]
            public TMP_Text[] targets;
        }
        [Serializable] struct TextSizeGroup
        {
            public UiTextRole role;
            [UiStyleTargetPath]
            public TMP_Text[] targets;
        }
        [Serializable] struct ButtonGroup
        {
            public UiButtonRole role;
            [UiStyleTargetPath]
            public UnityEngine.UI.Button[] targets;
        }

        [SerializeField] TintGroup[] colors = Array.Empty<TintGroup>();
        [SerializeField] MaterialGroup[] materials = Array.Empty<MaterialGroup>();
        [SerializeField] FontGroup[] fonts = Array.Empty<FontGroup>();
        [SerializeField] TextSizeGroup[] textSizes = Array.Empty<TextSizeGroup>();
        [SerializeField] ButtonGroup[] buttons = Array.Empty<ButtonGroup>();

        void OnEnable() => Apply();

        [ContextMenu("Apply Shared UI Style")]
        public void Apply()
        {
            var theme = ScreenUiTheme.Current;
            if (!theme)
                return;

            foreach (var group in colors)
            {
                var tint = theme.palette.Get(group.role);
                foreach (var target in group.targets ?? Array.Empty<Graphic>())
                {
                    if (!target)
                        continue;
                    var color = tint;
                    if (group.role != UiColorRole.Dim)
                        color.a = target.color.a;
                    if (target.color != color)
                        target.color = color;
                }
            }
            foreach (var group in materials)
            {
                var material = theme.MaterialFor(group.role);
                foreach (var target in group.targets ?? Array.Empty<UnityEngine.UI.Image>())
                    if (target && target.material != material)
                        target.material = material;
            }
            foreach (var group in fonts)
            {
                var font = theme.FontFor(group.role);
                if (!font)
                    continue;
                foreach (var target in group.targets ?? Array.Empty<TMP_Text>())
                    if (target && target.font != font)
                        target.font = font;
            }
            foreach (var group in textSizes)
            {
                float size = theme.typeScale.Get(group.role);
                foreach (var target in group.targets ?? Array.Empty<TMP_Text>())
                    if (target && !target.enableAutoSizing && !Mathf.Approximately(target.fontSize, size))
                        target.fontSize = size;
            }
            foreach (var group in buttons)
            {
                if (!theme.TryGetButtonColors(group.role, out var stateColors))
                    continue;
                foreach (var target in group.targets ?? Array.Empty<UnityEngine.UI.Button>())
                    if (target && target.transition == Selectable.Transition.ColorTint && !target.colors.Equals(stateColors))
                        target.colors = stateColors;
            }
        }

#if UNITY_EDITOR
        void OnValidate() => QueueEditorRefresh();

        static int editorRefreshPending;

        [UnityEditor.InitializeOnLoadMethod]
        static void InitializeEditorRefresh()
        {
            UnityEditor.EditorApplication.update += ApplyPendingEditorRefresh;
        }

        internal static void QueueEditorRefresh()
        {
            // OnValidate can run during asset loading. Apply Unity object changes on the editor thread.
            System.Threading.Interlocked.Exchange(ref editorRefreshPending, 1);
        }

        static void ApplyPendingEditorRefresh()
        {
            if (System.Threading.Interlocked.Exchange(ref editorRefreshPending, 0) == 0 ||
                UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                    continue;
                foreach (var root in scene.GetRootGameObjects())
                    ApplyBindings(root);
            }

            var prefab = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            if (prefab != null && prefab.prefabContentsRoot)
                ApplyBindings(prefab.prefabContentsRoot);
        }

        static void ApplyBindings(GameObject root)
        {
            foreach (var binding in root.GetComponentsInChildren<UiStyleBindings>(true))
                if (binding.enabled)
                    binding.Apply();
        }
#endif
    }

    [AttributeUsage(AttributeTargets.Field)]
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public sealed class UiStyleTargetPathAttribute : PropertyAttribute { }
}

namespace Mantega.RuneSystem.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Custom Inspector for <see cref="RuneType"/>.
    /// </summary>
    [CustomEditor(typeof(RuneType))]
    public class RuneTypeEditor : UnityEditor.Editor
    {
        /// <summary>
        /// The width and height, in pixels, used to preview icons.
        /// </summary>
        private const float ICON_PREVIEW_SIZE = 72f;

        /// <summary>
        /// Draws the custom Inspector UI for a <see cref="RuneType"/>.
        /// </summary>
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            RuneType runeType = (RuneType)target;
            if (changed)
            {
                string path = AssetDatabase.GetAssetPath(runeType);
                if (!string.IsNullOrEmpty(path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }

            if (runeType.Icon != null)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.LabelField("Icon Preview", EditorStyles.boldLabel);
                Rect rect = GUILayoutUtility.GetRect(ICON_PREVIEW_SIZE, ICON_PREVIEW_SIZE, GUILayout.ExpandWidth(false));
                EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f, 1f));
                Rect inner = new(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
                GUI.DrawTexture(inner, runeType.Icon, ScaleMode.ScaleToFit, alphaBlend: true);
            }
        }

        /// <summary>
        /// Renders the custom Project window thumbnail for this <see cref="RuneType"/>.
        /// </summary>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            Texture2D icon = RuneIconUtility.ResolveIcon(target as RuneType);
            if (icon == null) return null;

            return RuneIconUtility.CreateStaticPreview(icon, width, height);
        }
    }
}

namespace Mantega.RuneSystem.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Custom Inspector for <see cref="RuneRegistry"/>.
    /// </summary>
    [CustomEditor(typeof(RuneRegistry))]
    public class RuneRegistryEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the custom Inspector UI for a <see cref="RuneRegistry"/>.
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Open in Rune Creator", GUILayout.Height(28)))
            {
                RuneCreatorWindow.OpenForRegistry((RuneRegistry)target);
            }
        }

        /// <summary>
        /// Renders the default script icon as the Project window thumbnail for this <see cref="RuneRegistry"/>.
        /// </summary>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            Texture2D icon = RuneIconUtility.GetDefaultScriptIcon(target as RuneRegistry);
            if (icon == null) return null;

            return RuneIconUtility.CreateStaticPreview(icon, width, height);
        }
    }
}

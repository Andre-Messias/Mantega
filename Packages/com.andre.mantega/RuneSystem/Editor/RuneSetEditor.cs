namespace Mantega.RuneSystem.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Custom Inspector for <see cref="RuneSet"/>.
    /// </summary>
    [CustomEditor(typeof(RuneSet))]
    public class RuneSetEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Stores the serialized property for the rune type.
        /// </summary>
        private SerializedProperty _typeProp;

        /// <summary>
        /// Stores the serialized property for the collection of runes.
        /// </summary>
        private SerializedProperty _runesProp;

        /// <summary>
        /// Stores the serialized property for the editor-only icon.
        /// </summary>
        private SerializedProperty _iconProp;

        /// <summary>
        /// Caches the serialized properties for the rune type and runes.
        /// </summary>
        private void OnEnable()
        {
            _typeProp = serializedObject.FindProperty("_type");
            _runesProp = serializedObject.FindProperty("_runes");
            _iconProp = serializedObject.FindProperty("_icon");
        }

        /// <summary>
        /// Draws the custom Inspector UI for a RuneSet.
        /// </summary>
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(_typeProp);
            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                serializedObject.Update();
            }

            if (_iconProp != null)
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(_iconProp);
                if (EditorGUI.EndChangeCheck())
                {
                    serializedObject.ApplyModifiedProperties();
                    string path = AssetDatabase.GetAssetPath(target);
                    if (!string.IsNullOrEmpty(path))
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    }
                }
            }

            if (_typeProp.objectReferenceValue == null)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.HelpBox(
                    $"Select a {nameof(RuneType)} before adding runes to this {nameof(RuneSet)}.",
                    MessageType.Warning);
            }
            else
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(_runesProp, includeChildren: true);
            }

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Open in Rune Creator", GUILayout.Height(28)))
            {
                RuneCreatorWindow.OpenForRuneSet((RuneSet)target);
            }
        }

        /// <summary>
        /// Renders the custom Project window thumbnail for this <see cref="RuneSet"/>.
        /// </summary>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            RuneSet runeSet = target as RuneSet;
            Texture2D icon = RuneIconUtility.ResolveIcon(runeSet);
            if (icon == null) return null;

            return RuneIconUtility.CreateStaticPreview(icon, width, height);
        }
    }
}

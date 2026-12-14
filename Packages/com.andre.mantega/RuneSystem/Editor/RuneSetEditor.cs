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
        /// Caches the serialized properties for the rune type and runes.
        /// </summary>
        private void OnEnable()
        {
            _typeProp = serializedObject.FindProperty("_type");
            _runesProp = serializedObject.FindProperty("_runes");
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
        }
    }
}

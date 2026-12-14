namespace Mantega.RuneSystem.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Custom Inspector for <see cref="RuneGenerator"/> providing a quick action to bake the current drawing.
    /// </summary>
    [CustomEditor(typeof(RuneGenerator))]
    public class RuneGeneratorEditor : UnityEditor.Editor
    {
        /// <summary>
        /// Draws the RuneGenerator Inspector and provides controls for configuring and baking runes.
        /// </summary>
        /// <remarks>Displays a Bake Rune Now button that generates the rune using the current
        /// RuneGenerator settings.</remarks>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            RuneGenerator generator = (RuneGenerator)target;

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Bake Rune Now", GUILayout.Height(30)))
            {
                generator.BakeRune();
            }
        }
    }
}

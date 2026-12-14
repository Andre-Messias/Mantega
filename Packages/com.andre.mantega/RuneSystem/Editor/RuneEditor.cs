namespace Mantega.RuneSystem.Editor
{
    using System.Collections.Generic;
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Custom Inspector for <see cref="Rune"/> displaying validation status, $P point summary, and a texture preview.
    /// </summary>
    [CustomEditor(typeof(Rune))]
    public class RuneEditor : UnityEditor.Editor
    {
        /// <summary>
        /// The size, in pixels, used for rune previews.
        /// </summary>
        private const float PREVIEW_SIZE = 140f;

        /// <summary>
        /// The style used to render the status box.
        /// </summary>
        private GUIStyle _statusBoxStyle;

        /// <summary>
        /// Draws the Rune inspector.
        /// </summary>
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            Rune rune = (Rune)target;

            EditorGUILayout.Space(10);

            // Validation summary with larger, readable typography
            if (rune.IsValid)
            {
                string typeLabel = string.IsNullOrEmpty(rune.Type.Name)
                    ? rune.Type.name
                    : $"{rune.Type.Name} ({rune.Type.name})";

                DrawStatusBox(
                    $"Valid Rune: {typeLabel}",
                    MessageType.Info);
            }
            else
            {
                string missing = BuildMissingSummary(rune);
                DrawStatusBox($"Incomplete Rune\nMissing: {missing}", MessageType.Warning);
            }

            // Texture preview
            if (rune.Texture != null)
            {
                EditorGUILayout.Space(8);
                EditorGUILayout.LabelField($"Texture Preview ({rune.Texture.width}x{rune.Texture.height})", EditorStyles.boldLabel);

                Rect previewRect = GUILayoutUtility.GetRect(PREVIEW_SIZE, PREVIEW_SIZE, GUILayout.ExpandWidth(false));
                EditorGUI.DrawRect(previewRect, new Color(0.15f, 0.15f, 0.15f, 1f));
                Rect innerRect = new(previewRect.x + 2f, previewRect.y + 2f, previewRect.width - 4f, previewRect.height - 4f);
                GUI.DrawTexture(innerRect, rune.Texture, ScaleMode.ScaleToFit, alphaBlend: true);
            }

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Edit in Rune Creator", GUILayout.Height(28)))
            {
                RuneCreatorWindow.OpenForRune(rune);
            }
        }

        /// <summary>
        /// Renders the rune's texture as its Project window thumbnail.
        /// </summary>
        public override Texture2D RenderStaticPreview(string assetPath, Object[] subAssets, int width, int height)
        {
            Texture2D icon = RuneIconUtility.ResolveIcon(target as Rune);
            if (icon == null) return null;

            return RuneIconUtility.CreateStaticPreview(icon, width, height);
        }

        /// <summary>
        /// Draws a status message in the editor with an icon corresponding to the message type.
        /// </summary>
        /// <param name="message">The status message to display.</param>
        /// <param name="type">The type of status message.</param>
        private void DrawStatusBox(string message, MessageType type)
        {
            _statusBoxStyle ??= new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 11,
                wordWrap = true,
                richText = true,
                padding = new RectOffset(10, 10, 8, 8)
            };

            string iconName = type switch
            {
                MessageType.Info => "console.infoicon",
                MessageType.Warning => "console.warnicon",
                MessageType.Error => "console.erroricon",
                _ => null
            };

            GUIContent content = iconName != null
                ? new GUIContent(message, EditorGUIUtility.IconContent(iconName).image)
                : new GUIContent(message);

            EditorGUILayout.LabelField(GUIContent.none, content, _statusBoxStyle);
        }

        /// <summary>
        /// Builds a comma-separated summary of the required rune data that is missing.
        /// </summary>
        /// <param name="rune">The rune whose required data is evaluated.</param>
        /// <returns>A comma-separated summary of missing data.</returns>
        private static string BuildMissingSummary(Rune rune)
        {
            List<string> missing = new();
            if (rune.Type == null) missing.Add("RuneType");
            if (rune.Texture == null) missing.Add("Texture2D");
            if (rune.Points == null || rune.Points.Count <= 1) missing.Add("$P Points");
            return string.Join(", ", missing);
        }
    }
}

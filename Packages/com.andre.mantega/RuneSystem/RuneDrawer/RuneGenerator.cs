using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

using Mantega.Core.Diagnostics;
using Mantega.Drawer;
using Mantega.Geometry;

namespace Mantega.RuneSystem
{
    #if UNITY_EDITOR
    using UnityEditor;
    #endif

    public class RuneGenerator : MonoBehaviour
    {
        [Header("Inputs")]
        [SerializeField] private DrawingController _drawingController;

        [Header("Output Settings")]
        [SerializeField] private Vector2Int _resolution = new(105, 105);
        [SerializeField] private Vector2 _padding = new(10f, 10f);

        [Header("Style")]
        [SerializeField] private TextureDrawer _drawer = new();

        [Header("Preview (Optional)")]
        [SerializeField] private RawImage _previewImage;

        private Texture2D _generatedTexture;

        private void Awake()
        {
            Validations.ValidateNotNull(_drawingController, this);
        }

        private void OnDestroy()
        {
            ReleaseGeneratedTexture();
        }

        /// <summary>
        /// Processes the current drawing from <see cref="DrawingController"/> and rasterizes it into a normalized rune texture.
        /// </summary>
        /// <returns>A tuple containing the generated <see cref="Texture2D"/> (or <see langword="null"/> if no strokes exist)
        /// and the normalized strokes preserving stroke boundaries for <see cref="Mantega.AI.PDollar"/>.</returns>
        public (Texture2D Texture, List<List<LineSegment>> Strokes) BakeRune()
        {
            Validations.ValidateNotNull(_drawingController, this);

            // Processing
            List<List<LineSegment>> strokes = RuneProcessor.ProcessDraw(
                _drawingController.Lines,
                _resolution,
                _padding,
                _drawingController.DrawingCamera
            );

            if (strokes.Count == 0)
            {
                Log.Warning("No lines to draw the rune.", this);
                return (null, strokes);
            }

            // Release previous runtime-generated texture before creating a new one
            ReleaseGeneratedTexture();

            // Drawing
            _generatedTexture = TextureDrawer.CreateSolidTexture(_resolution.x, _resolution.y, Color.white);
            _drawer.Texture = _generatedTexture;
            _drawer.DrawStrokes(strokes);

            // Finalizing
            if (_previewImage != null)
            {
                UpdatePreview(_generatedTexture);
            }

            return (_generatedTexture, strokes);
        }

        private void UpdatePreview(Texture2D texture)
        {
            _previewImage.texture = texture;
        }

        private void ReleaseGeneratedTexture()
        {
            if (_generatedTexture == null) return;

            if (_previewImage != null && _previewImage.texture == _generatedTexture)
            {
                _previewImage.texture = null;
            }

            if (Application.isPlaying)
            {
                Destroy(_generatedTexture);
            }
            else
            {
                DestroyImmediate(_generatedTexture);
            }

            _generatedTexture = null;
        }
    }

#if UNITY_EDITOR
    [CustomEditor(typeof(RuneGenerator))]
    public class RuneGeneratorEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            // Desenha todas as variáveis padrão (Inputs, Settings, Style...)
            DrawDefaultInspector();

            RuneGenerator generator = (RuneGenerator)target;

            // Adiciona um espaço para o botão não ficar colado
            EditorGUILayout.Space(10);

            // Cria o botão com altura personalizada para destaque
            if (GUILayout.Button("Bake Rune Now", GUILayout.Height(30)))
            {
                generator.BakeRune();
            }
        }
    }
#endif
}

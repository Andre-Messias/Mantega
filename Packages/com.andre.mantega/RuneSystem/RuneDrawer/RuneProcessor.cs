using System.Collections.Generic;
using UnityEngine;

using Mantega.Core.Diagnostics;
using Mantega.Geometry;

namespace Mantega.RuneSystem
{
    /// <summary>
    /// Provides methods for extracting and normalizing drawn line renderers.
    /// </summary>
    /// <remarks>The <see cref="RuneProcessor"/> class extracts strokes from collections of <see cref="LineRenderer"/>
    /// objects and uniformly scales and centers them within a target pixel resolution and padding, preserving aspect
    /// ratio and stroke structure.</remarks>
    public static class RuneProcessor
    {
        /// <summary>
        /// Processes a collection of drawn line renderers, extracting and normalizing their strokes to fit within a
        /// specified resolution and padding.
        /// </summary>
        /// <param name="draw">A list of <see cref="LineRenderer"/> objects representing the drawn strokes to process.</param>
        /// <param name="targetResolution">The target resolution in pixels, specified as a <see cref="Vector2Int"/>.</param>
        /// <param name="padding">The padding in pixels to apply around the normalized strokes.</param>
        /// <param name="camera">An optional <see cref="Camera"/> used to project world positions to screen space. 
        /// If <see langword="null"/>, world positions are used directly.</param>
        /// <returns>A list of normalized strokes, where each stroke is a list of <see cref="LineSegment"/> objects.</returns>
        public static List<List<LineSegment>> ProcessDraw(List<LineRenderer> draw, Vector2Int targetResolution, Vector2 padding, Camera camera = null)
        {
            var extractedStrokes = ExtractStrokes(draw, camera);
            var normalizedStrokes = NormalizeStrokes(extractedStrokes, targetResolution, padding);
            return normalizedStrokes;
        }

        /// <inheritdoc cref="ProcessDraw(List{LineRenderer}, Vector2Int, Vector2, Camera)"/>
        public static List<List<LineSegment>> ProcessDraw(List<LineRenderer> draw, Vector2Int targetResolution, float padding, Camera camera = null)
        {
            return ProcessDraw(draw, targetResolution, new Vector2(padding, padding), camera);
        }

        /// <summary>
        /// Extracts strokes as grouped collections of <see cref="LineSegment"/> from the specified list of line renderers.
        /// </summary>
        /// <remarks>Each non-empty <see cref="LineRenderer"/> becomes one stroke in the returned list, preserving stroke
        /// boundaries required by multi-stroke recognizers such as <see cref="Mantega.AI.PDollar"/>.</remarks>
        /// <param name="renderers">A list of <see cref="LineRenderer"/> objects from which to extract strokes. Cannot be <see langword="null"/>.</param>
        /// <param name="camera">An optional <see cref="Camera"/> used to transform world positions to screen space. If <see langword="null"/>, world positions are used as-is.</param>
        /// <returns>A list of strokes, where each stroke contains at least one <see cref="LineSegment"/>.</returns>
        public static List<List<LineSegment>> ExtractStrokes(List<LineRenderer> renderers, Camera camera = null)
        {
            Validations.ValidateNotNull(renderers);

            var extractedStrokes = new List<List<LineSegment>>(renderers.Count);

            foreach (var lr in renderers)
            {
                var segments = lr.ToLineSegments(camera);
                if (segments.Count > 0)
                {
                    extractedStrokes.Add(segments);
                }
            }

            return extractedStrokes;
        }

        /// <summary>
        /// Uniformly scales and centers a collection of strokes to fit within the specified pixel resolution and padding.
        /// </summary>
        /// <remarks>Preserves the original aspect ratio and relative positions of all strokes by applying a single uniform
        /// scale factor across both axes and centering within pixel coordinates <c>[0, width - 1] × [0, height - 1]</c>.
        /// Perfectly horizontal or vertical strokes are scaled along their non-zero axis and centered on the other;
        /// zero-length degenerate strokes are centered at the middle of the target resolution.</remarks>
        /// <param name="originalStrokes">The strokes to normalize. If <see langword="null"/> or empty, an empty list is returned.</param>
        /// <param name="targetResolution">The target resolution in pixels. Both width and height must be greater than 0.</param>
        /// <param name="padding">The non-negative padding in pixels around each axis. Twice the padding must be smaller than the pixel span (<c>resolution - 1</c>).</param>
        /// <returns>A new list of normalized strokes preserving the input stroke grouping.</returns>
        public static List<List<LineSegment>> NormalizeStrokes(List<List<LineSegment>> originalStrokes, Vector2Int targetResolution, Vector2 padding)
        {
            Validations.ValidateGreaterThan(targetResolution.x, 0);
            Validations.ValidateGreaterThan(targetResolution.y, 0);
            Validations.ValidateNotNegative(padding);

            float drawableWidth = (targetResolution.x - 1) - (padding.x * 2f);
            float drawableHeight = (targetResolution.y - 1) - (padding.y * 2f);

            Validations.ValidateGreaterThan(drawableWidth, 0f);
            Validations.ValidateGreaterThan(drawableHeight, 0f);

            if (originalStrokes == null || originalStrokes.Count == 0 ||
                !TryCreateStrokesBounds(originalStrokes, out Bounds bounds))
                return new();

            bool hasWidth = bounds.size.x > Mathf.Epsilon;
            bool hasHeight = bounds.size.y > Mathf.Epsilon;

            float finalScale;
            if (!hasWidth && !hasHeight)
            {
                // Degenerate single-point drawing: map all points to the center of the texture
                finalScale = 0f;
            }
            else if (!hasWidth)
            {
                // Perfectly vertical stroke
                finalScale = drawableHeight / bounds.size.y;
            }
            else if (!hasHeight)
            {
                // Perfectly horizontal stroke
                finalScale = drawableWidth / bounds.size.x;
            }
            else
            {
                // Preserve aspect ratio using the smaller scale factor
                float scaleX = drawableWidth / bounds.size.x;
                float scaleY = drawableHeight / bounds.size.y;
                finalScale = Mathf.Min(scaleX, scaleY);
            }

            // Center symmetrically in pixel-index space [0, resolution - 1]
            Vector2 currentCenter = bounds.center;
            Vector2 targetCenter = new((targetResolution.x - 1) * 0.5f, (targetResolution.y - 1) * 0.5f);

            var processedStrokes = new List<List<LineSegment>>(originalStrokes.Count);

            foreach (var stroke in originalStrokes)
            {
                if (stroke == null || stroke.Count == 0) continue;

                var processedStroke = new List<LineSegment>(stroke.Count);
                foreach (var line in stroke)
                {
                    Vector2 newStart = TransformPoint(line.Start, currentCenter, targetCenter, finalScale);
                    Vector2 newEnd = TransformPoint(line.End, currentCenter, targetCenter, finalScale);
                    processedStroke.Add(new LineSegment(newStart, newEnd));
                }

                processedStrokes.Add(processedStroke);
            }

            return processedStrokes;
        }

        /// <inheritdoc cref="NormalizeStrokes(List{List{LineSegment}}, Vector2Int, Vector2)"/>
        public static List<List<LineSegment>> NormalizeStrokes(List<List<LineSegment>> originalStrokes, Vector2Int targetResolution, float padding)
        {
            return NormalizeStrokes(originalStrokes, targetResolution, new Vector2(padding, padding));
        }

        /// <summary>
        /// Attempts to create an axis-aligned bounding box encapsulating all endpoints across the provided strokes.
        /// </summary>
        /// <param name="strokes">The strokes to encapsulate.</param>
        /// <param name="bounds">The resulting bounding box if at least one segment exists; otherwise a default empty <see cref="Bounds"/>.</param>
        /// <returns><see langword="true"/> if at least one segment was found; otherwise <see langword="false"/>.</returns>
        private static bool TryCreateStrokesBounds(List<List<LineSegment>> strokes, out Bounds bounds)
        {
            bool initialized = false;
            bounds = default;

            foreach (var stroke in strokes)
            {
                if (stroke == null) continue;

                foreach (var line in stroke)
                {
                    if (!initialized)
                    {
                        bounds = new Bounds(line.Start, Vector2.zero);
                        initialized = true;
                    }
                    else
                    {
                        bounds.Encapsulate(line.Start);
                    }

                    bounds.Encapsulate(line.End);
                }
            }

            return initialized;
        }

        /// <summary>
        /// Transforms a point from one coordinate space to another by applying a uniform scale and translation.
        /// </summary>
        /// <param name="point">The point to transform, represented as a <see cref="Vector2"/>.</param>
        /// <param name="oldCenter">The center of the source coordinate space.</param>
        /// <param name="newCenter">The center of the target coordinate space.</param>
        /// <param name="scale">The uniform scaling factor to apply.</param>
        /// <returns>The transformed point in the target coordinate space.</returns>
        private static Vector2 TransformPoint(Vector2 point, Vector2 oldCenter, Vector2 newCenter, float scale)
        {
            return ((point - oldCenter) * scale) + newCenter;
        }
    }
}

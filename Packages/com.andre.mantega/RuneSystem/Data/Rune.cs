using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Mantega.RuneSystem.Editor")]

namespace Mantega.RuneSystem
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    using Mantega.AI;

    /// <summary>
    /// Represents a single drawn template of a rune, storing its normalized texture, $P point cloud, and <see cref="RuneType"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "New Rune", menuName = "Runes/Rune")]
    public class Rune : ScriptableObject
    {
        #region Fields & Properties
        /// <summary>
        /// The normalized texture representing this rune template.
        /// </summary>
        [SerializeField] private Texture2D _texture;

        /// <summary>
        /// Gets the normalized texture representing this rune template.
        /// </summary>
        public Texture2D Texture => _texture;

        /// <summary>
        /// The pre-normalized $P point cloud representing this rune template.
        /// </summary>
        [SerializeField] private PDollar.PDollarPoint[] _points;

        /// <summary>
        /// Gets a read-only view of the pre-normalized $P point cloud for this rune template.
        /// </summary>
        public IReadOnlyList<PDollar.PDollarPoint> Points => _points ?? Array.Empty<PDollar.PDollarPoint>();

        /// <summary>
        /// The semantic <see cref="RuneType"/> associated with this rune template.
        /// </summary>
        [SerializeField] private RuneType _type;

        /// <summary>
        /// Gets the <see cref="RuneType"/> associated with this rune template.
        /// </summary>
        public RuneType Type => _type;

        /// <summary>
        /// Gets a value indicating whether this rune has a valid type, texture, and at least two $P points.
        /// </summary>
        public bool IsValid => _type != null && _texture != null && _points != null && _points.Length > 1;
        #endregion

#if UNITY_EDITOR
        #region Editor Methods
        /// <summary>
        /// Updates the serialized data of this rune asset from editor tooling.
        /// </summary>
        /// <param name="type">The semantic <see cref="RuneType"/> of the rune.</param>
        /// <param name="texture">The normalized <see cref="Texture2D"/> of the rune.</param>
        /// <param name="points">The pre-normalized $P point cloud array.</param>
        internal void SetData(RuneType type, Texture2D texture, PDollar.PDollarPoint[] points)
        {
            _type = type;
            _texture = texture;
            _points = points ?? Array.Empty<PDollar.PDollarPoint>();
            UnityEditor.EditorUtility.SetDirty(this);
        }
        #endregion
#endif
    }
}

namespace Mantega.RuneSystem
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

#if UNITY_EDITOR
    using Mantega.Core;
    using Mantega.Core.Diagnostics;
#endif

    /// <summary>
    /// Groups multiple <see cref="Rune"/> drawing templates representing a specific visual way of drawing a <see cref="RuneType"/>.
    /// </summary>
    /// <remarks>A <see cref="RuneRegistry"/> may contain multiple <see cref="RuneSet"/> assets sharing the same
    /// <see cref="RuneType"/> when a rune concept can be written in distinct visual forms.</remarks>
    [CreateAssetMenu(fileName = "New Rune Set", menuName = "Runes/RuneSet")]
    public class RuneSet : ScriptableObject
    {
        #region Fields & Properties
        /// <summary>
        /// The rune type associated with this rune set.
        /// </summary>
#if UNITY_EDITOR
        [CallOnChange(nameof(OnTypeChange))]
#endif
        [SerializeField] private RuneType _type;

        /// <summary>
        /// Gets the <see cref="RuneType"/> represented by all runes in this set.
        /// </summary>
        public RuneType Type => _type;

        /// <summary>
        /// The runes associated with this rune set.
        /// </summary>
        [SerializeField] private Rune[] _runes;

        /// <summary>
        /// Gets a read-only list of all <see cref="Rune"/> templates belonging to this set.
        /// </summary>
        public IReadOnlyList<Rune> Runes => _runes ?? Array.Empty<Rune>();

#if UNITY_EDITOR
        /// <summary>
        /// Optional editor-only icon representing this rune set in the Project window and Rune Creator.
        /// </summary>
        [SerializeField, Tooltip("Optional editor-only icon representing this rune set in the Project window and Rune Creator.")] private Texture2D _icon;

        /// <summary>
        /// Gets the editor-only icon representing this rune set.
        /// </summary>
        public Texture2D Icon => _icon;
#endif
        #endregion

#if UNITY_EDITOR
        #region Editor Validation & Helpers
        /// <summary>
        /// Validates the rune set and fixes inconsistencies.
        /// </summary>
        private void OnValidate()
        {
            if (_runes == null || _runes.Length == 0) return;

            HashSet<Rune> seen = new();
            bool modified = false;

            for (int i = 0; i < _runes.Length; i++)
            {
                Rune rune = _runes[i];
                if (rune == null) continue;

                if (_type == null)
                {
                    Log.Warning($"Assign a {nameof(RuneType)} to '{name}' before adding runes. Clearing slot {i}.", this);
                    _runes[i] = null;
                    modified = true;
                    continue;
                }

                if (rune.Type != _type)
                {
                    string runeTypeName = rune.Type != null ? rune.Type.name : "None";
                    Log.Warning($"Rune '{rune.name}' has type '{runeTypeName}', which does not match set type '{_type.name}'. Clearing slot {i}.", this);
                    _runes[i] = null;
                    modified = true;
                    continue;
                }

                if (!seen.Add(rune))
                {
                    Log.Warning($"Duplicate rune '{rune.name}' in {nameof(RuneSet)} '{name}'. Clearing slot {i}.", this);
                    _runes[i] = null;
                    modified = true;
                }
            }

            if (modified)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        /// <summary>
        /// Adds a <see cref="Rune"/> to this set.
        /// </summary>
        /// <remarks>The rune needs to match the set <see cref="Type"/> and not already be present.</remarks>
        /// <param name="rune">The rune to add.</param>
        /// <returns><see langword="true"/> if the rune was added; otherwise <see langword="false"/>.</returns>
        internal bool AddRune(Rune rune)
        {
            if (rune == null) return false;

            if (_type == null || rune.Type != _type)
            {
                string runeTypeName = rune.Type != null ? rune.Type.name : "None";
                string setTypeName = _type != null ? _type.name : "None";
                Log.Warning($"Cannot add rune '{rune.name}' (type '{runeTypeName}') to {nameof(RuneSet)} '{name}' (type '{setTypeName}').", this);
                return false;
            }

            if (_runes != null)
            {
                for (int i = 0; i < _runes.Length; i++)
                {
                    if (_runes[i] == rune) return false;
                }
            }

            int currentLength = _runes != null ? _runes.Length : 0;
            Array.Resize(ref _runes, currentLength + 1);
            _runes[currentLength] = rune;

            UnityEditor.EditorUtility.SetDirty(this);
            return true;
        }

        /// <summary>
        /// Handles changes to the rune type.
        /// </summary>
        /// <param name="_">The previous rune type.</param>
        /// <param name="newType">The newly selected rune type.</param>
        private void OnTypeChange(RuneType _, RuneType newType)
        {
            ResetRunes();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        /// <summary>
        /// Clears the runes collection.
        /// </summary>
        private void ResetRunes()
        {
            _runes = Array.Empty<Rune>();
        }
        #endregion
#endif
    }
}

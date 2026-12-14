namespace Mantega.RuneSystem
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

#if UNITY_EDITOR
    using Mantega.Core.Diagnostics;
#endif

    /// <summary>
    /// Catalog of <see cref="RuneSet"/> assets used by the rune recognition system.
    /// </summary>
    /// <remarks>Multiple distinct <see cref="RuneSet"/> assets may share the same <see cref="RuneType"/> to represent
    /// different visual ways of drawing the same rune concept.</remarks>
    [CreateAssetMenu(fileName = "New Rune Registry", menuName = "Runes/RuneRegistry")]
    public class RuneRegistry : ScriptableObject
    {
        #region Fields & Properties
        /// <summary>
        /// The Rune sets registered in this registry.
        /// </summary>
        [SerializeField] private RuneSet[] _runeSets;

        /// <summary>
        /// Gets a read-only list of all <see cref="RuneSet"/> entries registered in this catalog.
        /// </summary>
        public IReadOnlyList<RuneSet> RuneSets => _runeSets ?? Array.Empty<RuneSet>();
        #endregion

        #region Query Helpers
        /// <summary>
        /// Returns all registered <see cref="RuneSet"/> instances matching the specified <see cref="RuneType"/>.
        /// </summary>
        /// <param name="type">The <see cref="RuneType"/> to search for.</param>
        /// <returns>A list of matching <see cref="RuneSet"/> assets (empty if none match).</returns>
        public List<RuneSet> GetRuneSets(RuneType type)
        {
            Validations.ValidateNotNull(type, this);
            List<RuneSet> matches = new();
            if (_runeSets == null) return matches;

            for (int i = 0; i < _runeSets.Length; i++)
            {
                RuneSet set = _runeSets[i];
                if (set != null && set.Type == type)
                {
                    matches.Add(set);
                }
            }

            return matches;
        }
        #endregion

#if UNITY_EDITOR
        #region Editor Validation
        /// <summary>
        /// Validates rune set references and clears duplicate entries.
        /// </summary>
        /// <remarks>Marks the registry dirty when duplicate references
        /// are removed.</remarks>
        private void OnValidate()
        {
            if (_runeSets == null || _runeSets.Length == 0) return;

            HashSet<RuneSet> seen = new();
            bool modified = false;

            for (int i = 0; i < _runeSets.Length; i++)
            {
                RuneSet set = _runeSets[i];
                if (set == null) continue;

                // Allow multiple distinct RuneSets with the same RuneType, but prevent duplicate references to the exact same RuneSet asset
                if (!seen.Add(set))
                {
                    Log.Warning($"Duplicate {nameof(RuneSet)} reference '{set.name}' in {nameof(RuneRegistry)} '{name}'. Clearing slot {i}.", this);
                    _runeSets[i] = null;
                    modified = true;
                }
            }

            if (modified)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }
        #endregion
#endif
    }
}

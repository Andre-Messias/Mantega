namespace Mantega.RuneSystem.Editor
{
    using System.Collections.Generic;
    using System.IO;
    using UnityEditor;
    using UnityEngine;

    using Mantega.AI;
    using Mantega.Core.Diagnostics;
    using Mantega.Drawer;
    using Mantega.Geometry;

    /// <summary>
    /// Editor window for creating, browsing, and editing <see cref="Rune"/>, <see cref="RuneSet"/>,
    /// and <see cref="RuneRegistry"/> assets.
    /// </summary>
    public class RuneCreatorWindow : EditorWindow
    {
        #region Constants & Palette
        /// <summary>
        /// Width, in pixels, of the left context sidebar panel.
        /// </summary>
        private const float SIDEBAR_WIDTH = 240f;

        /// <summary>
        /// Width and height, in pixels, of the interactive 2D drawing canvas.
        /// </summary>
        private const float CANVAS_SIZE = 260f;

        /// <summary>
        /// Width and height, in pixels, of the normalized texture preview box.
        /// </summary>
        private const float TEXTURE_PREVIEW_SIZE = 140f;

        /// <summary>
        /// Width and height, in pixels, of the interactive $P point-cloud preview box.
        /// </summary>
        private const float POINT_CLOUD_SIZE = 180f;

        /// <summary>
        /// Hit-test radius, in pixels, used when picking a $P point handle to drag.
        /// </summary>
        private const float POINT_PICK_RADIUS = 9f;

        /// <summary>
        /// Color palette used to visually differentiate strokes by <see cref="PDollar.PDollarPoint.StrokeID"/> in the $P point-cloud preview.
        /// </summary>
        private static readonly Color[] StrokePalette =
        {
            new(0.16f, 0.50f, 0.95f, 1f),
            new(0.15f, 0.72f, 0.35f, 1f),
            new(0.95f, 0.52f, 0.12f, 1f),
            new(0.70f, 0.28f, 0.88f, 1f),
            new(0.10f, 0.74f, 0.78f, 1f),
            new(0.90f, 0.25f, 0.42f, 1f)
        };
        #endregion

        #region Modes & Context
        /// <summary>
        /// Defines whether the window is creating a new <see cref="Rune"/> asset or editing an existing one.
        /// </summary>
        private enum EditorMode
        {
            /// <summary>
            /// Creates a brand-new <see cref="Rune"/> asset on save.
            /// </summary>
            CreateNew,

            /// <summary>
            /// Updates an existing <see cref="Rune"/> asset in-place on save.
            /// </summary>
            EditExisting
        }

        /// <summary>
        /// Tracks which asset type is currently being selected in Unity's filtered Object Picker.
        /// </summary>
        private enum ContextPickerKind
        {
            /// <summary>
            /// No asset type selected.
            /// </summary>
            None,
            /// <summary>
            /// <see cref="Mantega.RuneSystem.Rune"/> asset type.
            /// </summary>
            Rune,
            /// <summary>
            /// <see cref="Mantega.RuneSystem.RuneSet"/> asset type.
            /// </summary>
            RuneSet,
            /// <summary>
            /// <see cref="Mantega.RuneSystem.RuneRegistry"/> asset type.
            /// </summary>
            RuneRegistry
        }

        /// <summary>
        /// Unique control ID used to identify Object Picker events triggered by the context dropdown.
        /// </summary>
        private const int CONTEXT_PICKER_CONTROL_ID = 948271;

        /// <summary>
        /// Active editing mode of the window.
        /// </summary>
        private EditorMode _mode = EditorMode.CreateNew;

        /// <summary>
        /// Asset type awaited from the currently open Object Picker, if any.
        /// </summary>
        private ContextPickerKind _pendingPickerKind = ContextPickerKind.None;

        /// <summary>
        /// Cached toolbar button style used to display the currently loaded context asset.
        /// </summary>
        private GUIStyle _toolbarContextLabelStyle;

        // Sidebar browsing contexts (at most one active)
        /// <summary>
        /// Currently browsed <see cref="RuneRegistry"/> displayed as a nested tree in the sidebar.
        /// </summary>
        private RuneRegistry _activeRegistry;

        /// <summary>
        /// Currently browsed <see cref="RuneSet"/> displayed as a flat rune list in the sidebar.
        /// </summary>
        private RuneSet _activeRuneSet;

        /// <summary>
        /// Foldout expansion state per <see cref="RuneSet"/> when browsing a <see cref="RuneRegistry"/>.
        /// </summary>
        private readonly Dictionary<RuneSet, bool> _registryFoldouts = new();

        /// <summary>
        /// Current scroll offset of the sidebar panel.
        /// </summary>
        private Vector2 _sidebarScroll;

        // Target fields
        /// <summary>
        /// The existing <see cref="Rune"/> asset currently loaded for editing.
        /// </summary>
        private Rune _editingRune;

        /// <summary>
        /// Selected <see cref="RuneType"/> to assign when saving the rune.
        /// </summary>
        private RuneType _runeType;

        /// <summary>
        /// Optional <see cref="RuneSet"/> to which newly created runes are automatically added.
        /// </summary>
        private RuneSet _targetRuneSet;

        /// <summary>
        /// Project-relative destination folder (under <c>Assets/</c>) used when creating new rune assets.
        /// </summary>
        private string _outputFolder = "Assets";

        /// <summary>
        /// Base file name used when generating new rune assets.
        /// </summary>
        private string _baseAssetName = "NewRune";

        /// <summary>
        /// When <see langword="true"/>, appends an incremental numeric suffix (e.g. <c>_01</c>, <c>_02</c>) to new asset names.
        /// </summary>
        private bool _autoIncrementName = true;

        /// <summary>
        /// When <see langword="true"/>, clears the drawing canvas and working points after saving a new rune.
        /// </summary>
        private bool _clearAfterSave = true;
        #endregion

        #region Canvas & Drawing State
        // Strokes stored in bottom-left origin canvas coordinates [0..CANVAS_SIZE] (Y up, matching Texture2D & runtime)
        /// <summary>
        /// Raw multi-stroke pointer paths recorded on the drawing canvas, stored in bottom-left origin space.
        /// </summary>
        private readonly List<List<Vector2>> _rawStrokes = new();

        /// <summary>
        /// The stroke currently being drawn while the left mouse button is held down.
        /// </summary>
        private List<Vector2> _currentStroke;

        /// <summary>
        /// Indicates whether a mouse-drag stroke is actively in progress on the canvas.
        /// </summary>
        private bool _isDrawingOnCanvas;

        /// <summary>
        /// Minimum distance, in canvas pixels, required before appending a new sample point to the active stroke.
        /// </summary>
        private float _minPointDistance = 3f;

        /// <summary>
        /// When <see langword="true"/>, draws the existing rune's saved texture as a translucent tracing guide behind the canvas.
        /// </summary>
        private bool _showReferenceOverlay = true;

        /// <summary>
        /// Opacity applied to the translucent reference overlay when editing an existing rune.
        /// </summary>
        private readonly float _referenceOverlayAlpha = 0.28f;
        #endregion

        #region Bake Settings & Live Preview
        /// <summary>
        /// Target pixel dimensions used to normalize and rasterize the rune texture.
        /// </summary>
        private Vector2Int _resolution = new(105, 105);

        /// <summary>
        /// Pixel padding around each axis applied during stroke normalization.
        /// </summary>
        private Vector2 _padding = new(10f, 10f);

        /// <summary>
        /// Circular brush thickness, in pixels, used when rasterizing strokes onto the output texture.
        /// </summary>
        private int _brushThickness = 4;

        /// <summary>
        /// Foreground stroke color used on both the canvas and the baked texture.
        /// </summary>
        private Color _brushColor = Color.black;

        /// <summary>
        /// Background fill color used on both the canvas and the baked texture.
        /// </summary>
        private Color _backgroundColor = Color.white;

        /// <summary>
        /// Controls expansion of the Bake &amp; Brush Settings foldout.
        /// </summary>
        private bool _showBakeSettings;

        /// <summary>
        /// Temporary live preview texture baked from the current canvas strokes; destroyed on clear or <see cref="OnDisable"/>.
        /// </summary>
        private Texture2D _previewTexture;
        #endregion

        #region $P Point Cloud State
        /// <summary>
        /// Active working list of normalized <see cref="PDollar.PDollarPoint"/> samples to be saved into the rune asset.
        /// </summary>
        private readonly List<PDollar.PDollarPoint> _workingPoints = new();

        /// <summary>
        /// Indicates whether <see cref="_workingPoints"/> has been manually modified via dragging or the points list editor.
        /// </summary>
        private bool _pointsManuallyEdited;

        /// <summary>
        /// Enables clicking and dragging individual points directly inside the $P point-cloud preview.
        /// </summary>
        private bool _enablePointDragging = true;

        /// <summary>
        /// Controls whether connecting segments between consecutive points of the same stroke are drawn in the $P preview.
        /// </summary>
        private bool _showPointLines = true;

        /// <summary>
        /// Controls whether numeric point indices are displayed next to each point in the $P preview.
        /// </summary>
        private bool _showPointIndices;

        /// <summary>
        /// Controls expansion of the manual $P points list foldout.
        /// </summary>
        private bool _showManualPointsList;

        /// <summary>
        /// Index of the currently highlighted point in <see cref="_workingPoints"/>, or <c>-1</c> if none is selected.
        /// </summary>
        private int _selectedPointIndex = -1;

        /// <summary>
        /// Index of the point actively being dragged in the $P preview, or <c>-1</c> when idle.
        /// </summary>
        private int _draggingPointIndex = -1;

        /// <summary>
        /// Current scroll offset of the manual $P points list.
        /// </summary>
        private Vector2 _pointsListScroll;

        /// <summary>
        /// Current scroll offset of the main workspace panel.
        /// </summary>
        private Vector2 _mainScroll;
        #endregion

        #region Menu & Static Openers
        /// <summary>
        /// Opens the Rune Creator window from the Unity top menu.
        /// </summary>
        [MenuItem("Window/Mantega/Rune Creator")]
        public static void OpenWindow()
        {
            RuneCreatorWindow window = GetWindow<RuneCreatorWindow>("Rune Creator");
            window.minSize = new Vector2(720f, 560f);
            window.Show();
        }

        /// <summary>
        /// Opens the Rune Creator window focused on editing a specific <see cref="Rune"/> asset.
        /// </summary>
        /// <param name="rune">The rune to load for editing.</param>
        public static void OpenForRune(Rune rune)
        {
            RuneCreatorWindow window = GetWindow<RuneCreatorWindow>("Rune Creator");
            window.minSize = new Vector2(720f, 560f);
            window.LoadStandaloneRune(rune);
            window.Show();
            window.Focus();
        }

        /// <summary>
        /// Opens the Rune Creator window with a <see cref="RuneSet"/> loaded in the sidebar.
        /// </summary>
        /// <param name="runeSet">The rune set to browse and edit.</param>
        public static void OpenForRuneSet(RuneSet runeSet)
        {
            RuneCreatorWindow window = GetWindow<RuneCreatorWindow>("Rune Creator");
            window.minSize = new Vector2(940f, 580f);
            window.LoadRuneSetContext(runeSet);
            window.Show();
            window.Focus();
        }

        /// <summary>
        /// Opens the Rune Creator window with a <see cref="RuneRegistry"/> loaded in the sidebar.
        /// </summary>
        /// <param name="registry">The rune registry to browse and edit.</param>
        public static void OpenForRegistry(RuneRegistry registry)
        {
            RuneCreatorWindow window = GetWindow<RuneCreatorWindow>("Rune Creator");
            window.minSize = new Vector2(940f, 580f);
            window.LoadRegistryContext(registry);
            window.Show();
            window.Focus();
        }

        /// <summary>
        /// Intercepts double-clicking on <see cref="Rune"/>, <see cref="RuneSet"/>, or <see cref="RuneRegistry"/>
        /// assets in the Project window to open them directly in the Rune Creator.
        /// </summary>
        [UnityEditor.Callbacks.OnOpenAsset]
#if UNITY_6000_3_OR_NEWER
        private static bool OnOpenAsset(EntityId entityId, int line)
        {
            return TryOpenAsset(EditorUtility.EntityIdToObject(entityId));
        }
#else
        private static bool OnOpenAsset(int instanceID, int line)
        {
            return TryOpenAsset(EditorUtility.InstanceIDToObject(instanceID));
        }
#endif

        /// <summary>
        /// Opens the Rune Creator window if <paramref name="asset"/> is a <see cref="Rune"/>,
        /// <see cref="RuneSet"/>, or <see cref="RuneRegistry"/>.
        /// </summary>
        /// <param name="asset">The asset opened in the Project window.</param>
        /// <returns><see langword="true"/> if the asset was handled by the Rune Creator; otherwise <see langword="false"/>.</returns>
        private static bool TryOpenAsset(UnityEngine.Object asset)
        {
            if (asset is Rune rune)
            {
                OpenForRune(rune);
                return true;
            }

            if (asset is RuneSet runeSet)
            {
                OpenForRuneSet(runeSet);
                return true;
            }

            if (asset is RuneRegistry registry)
            {
                OpenForRegistry(registry);
                return true;
            }

            return false;
        }
        #endregion

        #region Lifecycle
        /// <summary>
        /// Releases temporary editor preview textures when the window is disabled or closed.
        /// </summary>
        private void OnDisable()
        {
            ReleasePreviewTexture();
        }
        #endregion

        #region Context Loading
        /// <summary>
        /// Clears any sidebar context and opens a single <see cref="Rune"/> for editing.
        /// </summary>
        /// <param name="rune">The rune asset to edit.</param>
        private void LoadStandaloneRune(Rune rune)
        {
            _activeRegistry = null;
            _activeRuneSet = null;
            SelectRuneForEditing(rune);
        }

        /// <summary>
        /// Loads a <see cref="RuneSet"/> into the sidebar and selects its first rune (or prepares creation if empty).
        /// </summary>
        /// <param name="runeSet">The rune set to browse.</param>
        private void LoadRuneSetContext(RuneSet runeSet)
        {
            _activeRegistry = null;
            _activeRuneSet = runeSet;

            if (runeSet == null) return;

            _targetRuneSet = runeSet;
            _runeType = runeSet.Type;
            UpdateFolderFromAsset(runeSet);

            // Select first non-null rune in the set if available; otherwise prepare Create New inside this set
            Rune firstRune = null;
            var runes = runeSet.Runes;
            for (int i = 0; i < runes.Count; i++)
            {
                if (runes[i] != null)
                {
                    firstRune = runes[i];
                    break;
                }
            }

            if (firstRune != null)
            {
                SelectRuneForEditing(firstRune);
            }
            else
            {
                PrepareCreateNewInSet(runeSet);
            }
        }

        /// <summary>
        /// Loads a <see cref="RuneRegistry"/> into the sidebar tree and selects the first available rune.
        /// </summary>
        /// <param name="registry">The rune registry to browse.</param>
        private void LoadRegistryContext(RuneRegistry registry)
        {
            _activeRegistry = registry;
            _activeRuneSet = null;
            _registryFoldouts.Clear();

            if (registry == null) return;

            var sets = registry.RuneSets;
            for (int i = 0; i < sets.Count; i++)
            {
                if (sets[i] != null)
                {
                    _registryFoldouts[sets[i]] = true;
                }
            }

            // Auto-select the first available rune in the registry, or prepare Create New in the first set
            for (int i = 0; i < sets.Count; i++)
            {
                RuneSet set = sets[i];
                if (set == null) continue;

                var runes = set.Runes;
                for (int j = 0; j < runes.Count; j++)
                {
                    if (runes[j] != null)
                    {
                        _targetRuneSet = set;
                        SelectRuneForEditing(runes[j]);
                        return;
                    }
                }
            }

            for (int i = 0; i < sets.Count; i++)
            {
                if (sets[i] != null)
                {
                    PrepareCreateNewInSet(sets[i]);
                    return;
                }
            }
        }

        /// <summary>
        /// Switches the window into <see cref="EditorMode.EditExisting"/> mode for the specified <see cref="Rune"/>
        /// and populates the $P point-cloud editor with its saved points.
        /// </summary>
        /// <param name="rune">The rune asset to select for editing.</param>
        private void SelectRuneForEditing(Rune rune)
        {
            _mode = EditorMode.EditExisting;
            _editingRune = rune;
            _runeType = rune != null ? rune.Type : null;
            ClearCanvasStrokesOnly();
            LoadWorkingPointsFromRune(rune);
            _selectedPointIndex = -1;
            _draggingPointIndex = -1;
            Repaint();
        }

        /// <summary>
        /// Switches the window into <see cref="EditorMode.CreateNew"/> mode preconfigured for the specified <see cref="RuneSet"/>.
        /// </summary>
        /// <param name="set">The target rune set to pre-fill type, folder, and base name from.</param>
        private void PrepareCreateNewInSet(RuneSet set)
        {
            _mode = EditorMode.CreateNew;
            _editingRune = null;
            _targetRuneSet = set;
            _runeType = set != null ? set.Type : _runeType;

            if (set != null)
            {
                UpdateFolderFromAsset(set);
                if (set.Type != null)
                {
                    _baseAssetName = !string.IsNullOrEmpty(set.Type.Name) ? set.Type.Name : set.Type.name;
                }
            }

            ClearDrawingAndPoints();
            Repaint();
        }

        /// <summary>
        /// Sets <see cref="_outputFolder"/> to the project folder containing <paramref name="asset"/>.
        /// </summary>
        /// <param name="asset">The reference asset whose directory should be used.</param>
        private void UpdateFolderFromAsset(UnityEngine.Object asset)
        {
            if (asset == null) return;
            string path = AssetDatabase.GetAssetPath(asset);
            if (!string.IsNullOrEmpty(path))
            {
                string dir = Path.GetDirectoryName(path)?.Replace("\\", "/");
                if (!string.IsNullOrEmpty(dir) && AssetDatabase.IsValidFolder(dir))
                {
                    _outputFolder = dir;
                }
            }
        }
        #endregion

        #region Main GUI
        /// <summary>
        /// Renders the top toolbar, optional sidebar, and main drawing/editing workspace.
        /// </summary>
        private void OnGUI()
        {
            HandleContextPickerEvents();
            DrawTopBar();

            EditorGUILayout.BeginHorizontal();
            {
                if (_activeRegistry != null || _activeRuneSet != null)
                {
                    DrawSidebar();
                }

                DrawMainWorkspace();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Processes selection events coming from Unity's filtered Object Picker triggered by the context menu.
        /// </summary>
        private void HandleContextPickerEvents()
        {
            Event evt = Event.current;
            if (evt == null || _pendingPickerKind == ContextPickerKind.None) return;

            if ((evt.commandName == "ObjectSelectorUpdated" || evt.commandName == "ObjectSelectorClosed") &&
                EditorGUIUtility.GetObjectPickerControlID() == CONTEXT_PICKER_CONTROL_ID)
            {
                UnityEngine.Object picked = EditorGUIUtility.GetObjectPickerObject();

                if (picked != null)
                {
                    if (_pendingPickerKind == ContextPickerKind.Rune && picked is Rune rune)
                    {
                        LoadStandaloneRune(rune);
                    }
                    else if (_pendingPickerKind == ContextPickerKind.RuneSet && picked is RuneSet set)
                    {
                        LoadRuneSetContext(set);
                    }
                    else if (_pendingPickerKind == ContextPickerKind.RuneRegistry && picked is RuneRegistry reg)
                    {
                        LoadRegistryContext(reg);
                    }
                }

                if (evt.commandName == "ObjectSelectorClosed")
                {
                    _pendingPickerKind = ContextPickerKind.None;
                }

                Repaint();
            }
        }

        /// <summary>
        /// Draws the top toolbar containing mode switching, the filtered context picker, active asset button, and sidebar toggle.
        /// </summary>
        private void DrawTopBar()
        {
            _toolbarContextLabelStyle ??= new GUIStyle(EditorStyles.toolbarButton)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 8, 0, 0),
                richText = false
            };

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            {
                // Mode switch
                EditorGUI.BeginChangeCheck();
                EditorMode newMode = (EditorMode)GUILayout.Toolbar(
                    (int)_mode,
                    new[] { "Create New", "Edit Existing" },
                    EditorStyles.toolbarButton,
                    GUILayout.Width(200f));

                if (EditorGUI.EndChangeCheck() && newMode != _mode)
                {
                    _mode = newMode;
                    if (_mode == EditorMode.EditExisting && _editingRune != null)
                    {
                        SelectRuneForEditing(_editingRune);
                    }
                    else if (_mode == EditorMode.CreateNew)
                    {
                        _editingRune = null;
                        if (_rawStrokes.Count == 0)
                        {
                            _workingPoints.Clear();
                            _pointsManuallyEdited = false;
                        }
                    }
                }

                GUILayout.Space(8f);

                // Filtered context picker dropdown (Rune / RuneSet / RuneRegistry only)
                if (EditorGUILayout.DropdownButton(new GUIContent("Open Context"), FocusType.Passive, EditorStyles.toolbarDropDown, GUILayout.Width(105f)))
                {
                    GenericMenu menu = new();
                    menu.AddItem(new GUIContent("Rune..."), false, () =>
                    {
                        _pendingPickerKind = ContextPickerKind.Rune;
                        EditorGUIUtility.ShowObjectPicker<Rune>(_editingRune, allowSceneObjects: false, string.Empty, CONTEXT_PICKER_CONTROL_ID);
                    });
                    menu.AddItem(new GUIContent("RuneSet..."), false, () =>
                    {
                        _pendingPickerKind = ContextPickerKind.RuneSet;
                        EditorGUIUtility.ShowObjectPicker<RuneSet>(_activeRuneSet, allowSceneObjects: false, string.Empty, CONTEXT_PICKER_CONTROL_ID);
                    });
                    menu.AddItem(new GUIContent("RuneRegistry..."), false, () =>
                    {
                        _pendingPickerKind = ContextPickerKind.RuneRegistry;
                        EditorGUIUtility.ShowObjectPicker<RuneRegistry>(_activeRegistry, allowSceneObjects: false, string.Empty, CONTEXT_PICKER_CONTROL_ID);
                    });
                    menu.ShowAsContext();
                }

                // Current active context display (aligned inside toolbar; click to ping in Project)
                UnityEngine.Object currentContext = _activeRegistry != null
                    ? _activeRegistry
                    : (_activeRuneSet != null ? _activeRuneSet : _editingRune);

                if (currentContext != null)
                {
                    string contextTypeTag = currentContext is RuneRegistry ? "RuneRegistry"
                        : (currentContext is RuneSet ? "RuneSet" : "Rune");
                    Texture2D contextIcon = currentContext is RuneSet rs
                        ? RuneIconUtility.ResolveIcon(rs)
                        : (currentContext is Rune r
                            ? RuneIconUtility.ResolveIcon(r)
                            : RuneIconUtility.GetDefaultScriptIcon(currentContext as ScriptableObject));

                    GUIContent ctxContent = new(
                        $" {currentContext.name} ({contextTypeTag})",
                        contextIcon,
                        "Click to locate this asset in the Project window");

                    if (GUILayout.Button(ctxContent, _toolbarContextLabelStyle, GUILayout.MinWidth(160f), GUILayout.MaxWidth(280f)))
                    {
                        EditorGUIUtility.PingObject(currentContext);
                    }
                }
                else
                {
                    GUILayout.Label("No context loaded", EditorStyles.toolbarButton, GUILayout.Width(120f));
                }

                if ((_activeRegistry != null || _activeRuneSet != null) &&
                    GUILayout.Button("Close Sidebar", EditorStyles.toolbarButton, GUILayout.Width(95f)))
                {
                    _activeRegistry = null;
                    _activeRuneSet = null;
                }

                GUILayout.FlexibleSpace();
            }
            EditorGUILayout.EndHorizontal();
        }
        #endregion

        #region Sidebar (RuneSet & RuneRegistry)
        /// <summary>
        /// Draws the scrollable left sidebar panel for the active <see cref="RuneRegistry"/> or <see cref="RuneSet"/>.
        /// </summary>
        private void DrawSidebar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(SIDEBAR_WIDTH), GUILayout.ExpandHeight(true));
            {
                _sidebarScroll = EditorGUILayout.BeginScrollView(_sidebarScroll);
                {
                    if (_activeRegistry != null)
                    {
                        DrawRegistrySidebar(_activeRegistry);
                    }
                    else if (_activeRuneSet != null)
                    {
                        DrawRuneSetSidebar(_activeRuneSet);
                    }
                }
                EditorGUILayout.EndScrollView();
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Renders the nested collapsible tree of <see cref="RuneSet"/>s and their <see cref="Rune"/>s for a <see cref="RuneRegistry"/>.
        /// </summary>
        /// <param name="registry">The registry to display.</param>
        private void DrawRegistrySidebar(RuneRegistry registry)
        {
            EditorGUILayout.LabelField($"Registry: {registry.name}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{registry.RuneSets.Count} RuneSet(s)", EditorStyles.miniLabel);
            EditorGUILayout.Space(4);

            var sets = registry.RuneSets;
            if (sets.Count == 0)
            {
                EditorGUILayout.HelpBox("This RuneRegistry has no RuneSets yet.", MessageType.Info);
                return;
            }

            for (int i = 0; i < sets.Count; i++)
            {
                RuneSet set = sets[i];
                if (set == null) continue;

                if (!_registryFoldouts.TryGetValue(set, out bool expanded))
                {
                    expanded = true;
                    _registryFoldouts[set] = true;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
                {
                    Texture2D setIcon = RuneIconUtility.ResolveIcon(set);
                    string typeLabel = set.Type != null ? set.Type.name : "No Type";
                    GUIContent headerContent = new($" {set.name} ({set.Runes.Count})", setIcon, $"Type: {typeLabel}");

                    expanded = EditorGUILayout.Foldout(expanded, headerContent, toggleOnLabelClick: true);
                    _registryFoldouts[set] = expanded;
                }
                EditorGUILayout.EndHorizontal();

                if (expanded)
                {
                    EditorGUI.indentLevel++;
                    DrawRuneListForSet(set, indentPixels: 12f);

                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(14f);
                    if (GUILayout.Button("+ New Rune", EditorStyles.miniButton))
                    {
                        PrepareCreateNewInSet(set);
                    }
                    EditorGUILayout.EndHorizontal();

                    EditorGUI.indentLevel--;
                    EditorGUILayout.Space(4);
                }
            }
        }

        /// <summary>
        /// Renders the sidebar header and flat rune list for a single <see cref="RuneSet"/>.
        /// </summary>
        /// <param name="set">The rune set to display.</param>
        private void DrawRuneSetSidebar(RuneSet set)
        {
            EditorGUILayout.BeginHorizontal();
            {
                Texture2D setIcon = RuneIconUtility.ResolveIcon(set);
                if (setIcon != null)
                {
                    Rect iconRect = GUILayoutUtility.GetRect(28f, 28f, GUILayout.Width(28f), GUILayout.Height(28f));
                    GUI.DrawTexture(iconRect, setIcon, ScaleMode.ScaleToFit, alphaBlend: true);
                }

                EditorGUILayout.BeginVertical();
                {
                    EditorGUILayout.LabelField(set.name, EditorStyles.boldLabel);
                    string typeLabel = set.Type != null ? set.Type.name : "No RuneType";
                    EditorGUILayout.LabelField($"Type: {typeLabel} ({set.Runes.Count})", EditorStyles.miniLabel);
                }
                EditorGUILayout.EndVertical();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);
            DrawRuneListForSet(set, indentPixels: 0f);
            EditorGUILayout.Space(6);

            if (GUILayout.Button("+ New Rune in Set", GUILayout.Height(24f)))
            {
                PrepareCreateNewInSet(set);
            }
        }

        /// <summary>
        /// Renders selectable rune buttons (with thumbnails) for every non-null <see cref="Rune"/> in <paramref name="set"/>.
        /// </summary>
        /// <param name="set">The rune set whose runes are listed.</param>
        /// <param name="indentPixels">Optional left indentation, in pixels, used inside registry tree foldouts.</param>
        private void DrawRuneListForSet(RuneSet set, float indentPixels)
        {
            var runes = set.Runes;
            if (runes.Count == 0)
            {
                EditorGUILayout.LabelField("  (Empty set)", EditorStyles.miniLabel);
                return;
            }

            for (int i = 0; i < runes.Count; i++)
            {
                Rune rune = runes[i];
                if (rune == null) continue;

                bool isSelected = _mode == EditorMode.EditExisting && _editingRune == rune;
                Color prevBg = GUI.backgroundColor;
                if (isSelected)
                {
                    GUI.backgroundColor = new Color(0.35f, 0.62f, 0.95f, 1f);
                }

                EditorGUILayout.BeginHorizontal();
                if (indentPixels > 0f) GUILayout.Space(indentPixels);

                Texture2D thumb = RuneIconUtility.ResolveIcon(rune)
                    ?? (Texture2D)EditorGUIUtility.IconContent("console.warnicon.sml").image;

                GUIContent itemContent = new($"  {rune.name}", thumb, rune.IsValid ? "Valid Rune" : "Incomplete Rune");
                GUIStyle btnStyle = new(GUI.skin.button)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fixedHeight = 30f,
                    imagePosition = ImagePosition.ImageLeft
                };

                if (GUILayout.Button(itemContent, btnStyle))
                {
                    _targetRuneSet = set;
                    SelectRuneForEditing(rune);
                }

                EditorGUILayout.EndHorizontal();
                GUI.backgroundColor = prevBg;
            }
        }
        #endregion

        #region Main Workspace
        /// <summary>
        /// Draws the scrollable right-hand workspace containing target fields, canvas, previews, settings, and save controls.
        /// </summary>
        private void DrawMainWorkspace()
        {
            _mainScroll = EditorGUILayout.BeginScrollView(_mainScroll);
            EditorGUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(10, 10, 8, 10) });
            {
                DrawTargetAssetSection();
                EditorGUILayout.Space(8);
                DrawCanvasAndPreviewsSection();
                EditorGUILayout.Space(8);
                DrawBakeSettingsSection();
                EditorGUILayout.Space(6);
                DrawManualPointsSection();
                EditorGUILayout.Space(10);
                DrawSaveSection();
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Draws the asset metadata section for either creating a new <see cref="Rune"/> or editing an existing one.
        /// </summary>
        private void DrawTargetAssetSection()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            {
                if (_mode == EditorMode.CreateNew)
                {
                    EditorGUILayout.LabelField("Create New Rune", EditorStyles.boldLabel);

                    EditorGUI.BeginChangeCheck();
                    _targetRuneSet = (RuneSet)EditorGUILayout.ObjectField("Add to RuneSet (Optional)", _targetRuneSet, typeof(RuneSet), false);
                    if (EditorGUI.EndChangeCheck() && _targetRuneSet != null)
                    {
                        if (_targetRuneSet.Type != null)
                        {
                            _runeType = _targetRuneSet.Type;
                        }
                        UpdateFolderFromAsset(_targetRuneSet);
                    }

                    _runeType = (RuneType)EditorGUILayout.ObjectField("Rune Type", _runeType, typeof(RuneType), false);

                    if (_targetRuneSet != null && _targetRuneSet.Type != null && _runeType != _targetRuneSet.Type)
                    {
                        EditorGUILayout.HelpBox(
                            $"Selected RuneType does not match '{_targetRuneSet.name}' (expects '{_targetRuneSet.Type.name}').",
                            MessageType.Warning);
                    }

                    EditorGUILayout.BeginHorizontal();
                    {
                        _outputFolder = EditorGUILayout.TextField("Output Folder", _outputFolder);
                        if (GUILayout.Button("Browse", GUILayout.Width(64f)))
                        {
                            string chosen = EditorUtility.OpenFolderPanel("Select Rune Output Folder", Application.dataPath, "");
                            if (!string.IsNullOrEmpty(chosen))
                            {
                                string normalizedDataPath = Application.dataPath.Replace("\\", "/");
                                chosen = chosen.Replace("\\", "/");
                                if (chosen.StartsWith(normalizedDataPath))
                                {
                                    _outputFolder = "Assets" + chosen.Substring(normalizedDataPath.Length);
                                }
                                else
                                {
                                    Log.Warning("Output folder must be inside the project's Assets/ directory.");
                                }
                            }
                        }
                    }
                    EditorGUILayout.EndHorizontal();

                    _baseAssetName = EditorGUILayout.TextField("Asset Name", _baseAssetName);

                    EditorGUILayout.BeginHorizontal();
                    _autoIncrementName = EditorGUILayout.ToggleLeft("Auto-increment name", _autoIncrementName, GUILayout.Width(160f));
                    _clearAfterSave = EditorGUILayout.ToggleLeft("Clear canvas after save", _clearAfterSave, GUILayout.Width(170f));
                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.LabelField("Edit Existing Rune", EditorStyles.boldLabel);

                    EditorGUI.BeginChangeCheck();
                    Rune pickedRune = (Rune)EditorGUILayout.ObjectField("Rune Asset", _editingRune, typeof(Rune), false);
                    if (EditorGUI.EndChangeCheck())
                    {
                        SelectRuneForEditing(pickedRune);
                    }

                    if (_editingRune != null)
                    {
                        _runeType = (RuneType)EditorGUILayout.ObjectField("Rune Type", _runeType, typeof(RuneType), false);

                        string statusInfo = _rawStrokes.Count > 0
                            ? "New drawing in canvas — saving will update both Texture2D sub-asset and $P points."
                            : (_pointsManuallyEdited
                                ? "$P points edited manually — saving will keep current Texture2D and update $P points."
                                : "Draw on the canvas to replace the texture & $P points, or edit $P points / RuneType directly.");
                        EditorGUILayout.HelpBox(statusInfo, MessageType.Info);
                    }
                    else
                    {
                        EditorGUILayout.HelpBox("Select a Rune asset above (or from the sidebar) to edit it.", MessageType.Warning);
                    }
                }
            }
            EditorGUILayout.EndVertical();
        }
        #endregion

        #region Canvas & Live Previews
        /// <summary>
        /// Draws the interactive drawing canvas and the live normalized output previews side by side.
        /// </summary>
        private void DrawCanvasAndPreviewsSection()
        {
            EditorGUILayout.BeginHorizontal();
            {
                DrawInteractiveCanvasPanel();
                GUILayout.Space(10f);
                DrawLivePreviewsPanel();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// Renders the 2D drawing canvas, optional translucent reference overlay, anti-aliased strokes, and stroke controls.
        /// </summary>
        private void DrawInteractiveCanvasPanel()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(CANVAS_SIZE + 16f));
            {
                EditorGUILayout.LabelField("Drawing Canvas (Click & Drag)", EditorStyles.boldLabel);

                Rect canvasRect = GUILayoutUtility.GetRect(CANVAS_SIZE, CANVAS_SIZE, GUILayout.Width(CANVAS_SIZE), GUILayout.Height(CANVAS_SIZE));
                EditorGUI.DrawRect(canvasRect, _backgroundColor);

                // Subtle reference overlay when editing an existing rune
                if (_mode == EditorMode.EditExisting && _showReferenceOverlay && _editingRune != null && _editingRune.Texture != null)
                {
                    Color prevColor = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, _referenceOverlayAlpha);
                    GUI.DrawTexture(canvasRect, _editingRune.Texture, ScaleMode.ScaleToFit, alphaBlend: true);
                    GUI.color = prevColor;
                }

                // Draw border
                Handles.BeginGUI();
                Handles.color = new Color(0.25f, 0.25f, 0.25f, 1f);
                Handles.DrawSolidRectangleWithOutline(canvasRect, Color.clear, new Color(0.25f, 0.25f, 0.25f, 1f));

                // Draw strokes (converting bottom-left canvas space back to IMGUI top-left space)
                for (int s = 0; s < _rawStrokes.Count; s++)
                {
                    List<Vector2> stroke = _rawStrokes[s];
                    if (stroke.Count == 0) continue;

                    Handles.color = _brushColor;
                    if (stroke.Count == 1)
                    {
                        Vector2 p = CanvasToGui(stroke[0], canvasRect);
                        Handles.DrawSolidDisc(p, Vector3.forward, Mathf.Max(2f, _brushThickness * 0.6f));
                    }
                    else
                    {
                        Vector3[] poly = new Vector3[stroke.Count];
                        for (int i = 0; i < stroke.Count; i++)
                        {
                            poly[i] = CanvasToGui(stroke[i], canvasRect);
                        }
                        Handles.DrawAAPolyLine(Mathf.Max(2f, _brushThickness * 1.4f), poly);
                    }
                }
                Handles.EndGUI();

                HandleCanvasInput(canvasRect);

                EditorGUILayout.Space(4);
                EditorGUILayout.BeginHorizontal();
                {
                    GUI.enabled = _rawStrokes.Count > 0;
                    if (GUILayout.Button("Undo Stroke"))
                    {
                        _rawStrokes.RemoveAt(_rawStrokes.Count - 1);
                        RebuildLiveOutputsFromCanvas();
                    }
                    if (GUILayout.Button("Clear"))
                    {
                        ClearDrawingAndPoints();
                        if (_mode == EditorMode.EditExisting && _editingRune != null)
                        {
                            LoadWorkingPointsFromRune(_editingRune);
                        }
                    }
                    GUI.enabled = true;
                }
                EditorGUILayout.EndHorizontal();

                _minPointDistance = EditorGUILayout.Slider("Min Dist", _minPointDistance, 1f, 12f);

                if (_mode == EditorMode.EditExisting && _editingRune != null && _editingRune.Texture != null)
                {
                    _showReferenceOverlay = EditorGUILayout.ToggleLeft("Show existing rune guide", _showReferenceOverlay);
                }

                EditorGUILayout.LabelField($"Strokes: {_rawStrokes.Count}", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Handles left mouse down, drag, and up events inside <paramref name="canvasRect"/> to record multi-stroke paths.
        /// </summary>
        /// <param name="canvasRect">The IMGUI rectangle of the drawing canvas.</param>
        private void HandleCanvasInput(Rect canvasRect)
        {
            Event evt = Event.current;
            if (evt == null) return;

            if (evt.type == EventType.MouseDown && evt.button == 0 && canvasRect.Contains(evt.mousePosition))
            {
                _isDrawingOnCanvas = true;
                _currentStroke = new List<Vector2> { GuiToCanvas(evt.mousePosition, canvasRect) };
                _rawStrokes.Add(_currentStroke);
                RebuildLiveOutputsFromCanvas();
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && _isDrawingOnCanvas && _currentStroke != null)
            {
                Vector2 clampedMouse = new(
                    Mathf.Clamp(evt.mousePosition.x, canvasRect.xMin, canvasRect.xMax),
                    Mathf.Clamp(evt.mousePosition.y, canvasRect.yMin, canvasRect.yMax));
                Vector2 canvasPos = GuiToCanvas(clampedMouse, canvasRect);

                if (_currentStroke.Count == 0 || Vector2.Distance(_currentStroke[_currentStroke.Count - 1], canvasPos) >= _minPointDistance)
                {
                    _currentStroke.Add(canvasPos);
                    RebuildLiveOutputsFromCanvas();
                }
                evt.Use();
            }
            else if ((evt.type == EventType.MouseUp || evt.rawType == EventType.MouseUp) && _isDrawingOnCanvas)
            {
                _isDrawingOnCanvas = false;
                _currentStroke = null;
                RebuildLiveOutputsFromCanvas();
                evt.Use();
            }
        }

        /// <summary>
        /// Renders the live normalized <see cref="Texture2D"/> preview alongside the interactive $P point-cloud viewer and controls.
        /// </summary>
        private void DrawLivePreviewsPanel()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.ExpandWidth(true));
            {
                EditorGUILayout.LabelField("Normalized Output & $P Point Cloud", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                {
                    // Texture2D Preview
                    EditorGUILayout.BeginVertical(GUILayout.Width(TEXTURE_PREVIEW_SIZE + 8f));
                    {
                        Texture2D displayTex = _previewTexture != null
                            ? _previewTexture
                            : (_mode == EditorMode.EditExisting && _editingRune != null ? _editingRune.Texture : null);

                        string texTitle = _previewTexture != null
                            ? $"Baked Texture ({_resolution.x}x{_resolution.y})"
                            : (displayTex != null ? $"Saved Texture ({displayTex.width}x{displayTex.height})" : $"Texture ({_resolution.x}x{_resolution.y})");
                        EditorGUILayout.LabelField(texTitle, EditorStyles.miniBoldLabel);

                        Rect texRect = GUILayoutUtility.GetRect(TEXTURE_PREVIEW_SIZE, TEXTURE_PREVIEW_SIZE, GUILayout.Width(TEXTURE_PREVIEW_SIZE), GUILayout.Height(TEXTURE_PREVIEW_SIZE));
                        EditorGUI.DrawRect(texRect, new Color(0.15f, 0.15f, 0.15f, 1f));
                        Rect inner = new(texRect.x + 2f, texRect.y + 2f, texRect.width - 4f, texRect.height - 4f);
                        if (displayTex != null)
                        {
                            GUI.DrawTexture(inner, displayTex, ScaleMode.ScaleToFit, alphaBlend: true);
                        }
                        else
                        {
                            EditorGUI.DrawRect(inner, new Color(0.22f, 0.22f, 0.22f, 1f));
                            GUI.Label(inner, "Draw on\ncanvas", new GUIStyle(EditorStyles.centeredGreyMiniLabel) { alignment = TextAnchor.MiddleCenter });
                        }
                    }
                    EditorGUILayout.EndVertical();

                    GUILayout.Space(10f);

                    // $P Point Cloud Interactive Preview
                    EditorGUILayout.BeginVertical(GUILayout.Width(POINT_CLOUD_SIZE + 8f));
                    {
                        string ptTitle = $"$P Point Cloud ({_workingPoints.Count} pts)" + (_pointsManuallyEdited ? " *" : "");
                        EditorGUILayout.LabelField(ptTitle, EditorStyles.miniBoldLabel);

                        Rect cloudRect = GUILayoutUtility.GetRect(POINT_CLOUD_SIZE, POINT_CLOUD_SIZE, GUILayout.Width(POINT_CLOUD_SIZE), GUILayout.Height(POINT_CLOUD_SIZE));
                        DrawPointCloudPreview(cloudRect);
                    }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(6);

                // $P visualization & edit toggles
                EditorGUILayout.BeginHorizontal();
                _enablePointDragging = EditorGUILayout.ToggleLeft("Drag $P points", _enablePointDragging, GUILayout.Width(115f));
                _showPointLines = EditorGUILayout.ToggleLeft("Lines", _showPointLines, GUILayout.Width(60f));
                _showPointIndices = EditorGUILayout.ToggleLeft("Indices", _showPointIndices, GUILayout.Width(70f));
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                {
                    GUI.enabled = _workingPoints.Count > 1;
                    if (GUILayout.Button("Re-Normalize $P", EditorStyles.miniButton))
                    {
                        List<PDollar.PDollarPoint> renorm = PDollar.Normalize(_workingPoints);
                        _workingPoints.Clear();
                        _workingPoints.AddRange(renorm);
                        _pointsManuallyEdited = true;
                        Repaint();
                    }
                    GUI.enabled = _rawStrokes.Count > 0 || (_mode == EditorMode.EditExisting && _editingRune != null);
                    if (GUILayout.Button("Reset $P", EditorStyles.miniButton))
                    {
                        if (_rawStrokes.Count > 0)
                        {
                            RebuildLiveOutputsFromCanvas();
                        }
                        else if (_mode == EditorMode.EditExisting && _editingRune != null)
                        {
                            LoadWorkingPointsFromRune(_editingRune);
                        }
                    }
                    GUI.enabled = true;
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Renders the normalized $P point cloud with origin axes, color-coded stroke segments, point handles, and optional index labels.
        /// </summary>
        /// <param name="rect">The IMGUI rectangle allocated for the point-cloud preview.</param>
        private void DrawPointCloudPreview(Rect rect)
        {
            EditorGUI.DrawRect(rect, new Color(0.14f, 0.14f, 0.16f, 1f));

            // Compute symmetric view range encompassing [-0.6, 0.6] or larger if user dragged points further
            float halfExtent = 0.65f;
            for (int i = 0; i < _workingPoints.Count; i++)
            {
                halfExtent = Mathf.Max(halfExtent, Mathf.Abs(_workingPoints[i].X) + 0.12f, Mathf.Abs(_workingPoints[i].Y) + 0.12f);
            }

            Vector2 center = rect.center;
            float pixelsPerUnit = (Mathf.Min(rect.width, rect.height) * 0.5f - 10f) / halfExtent;

            Handles.BeginGUI();
            // Border and origin crosshairs
            Handles.DrawSolidRectangleWithOutline(rect, Color.clear, new Color(0.32f, 0.32f, 0.36f, 1f));
            Handles.color = new Color(1f, 1f, 1f, 0.12f);
            Handles.DrawLine(new Vector3(rect.xMin, center.y), new Vector3(rect.xMax, center.y));
            Handles.DrawLine(new Vector3(center.x, rect.yMin), new Vector3(center.x, rect.yMax));

            if (_workingPoints.Count == 0)
            {
                Handles.EndGUI();
                GUI.Label(rect, "No $P points", new GUIStyle(EditorStyles.centeredGreyMiniLabel) { alignment = TextAnchor.MiddleCenter });
                return;
            }

            // Draw connecting lines per StrokeID
            if (_showPointLines)
            {
                for (int i = 1; i < _workingPoints.Count; i++)
                {
                    if (_workingPoints[i].StrokeID != _workingPoints[i - 1].StrokeID) continue;

                    Handles.color = GetStrokeColor(_workingPoints[i].StrokeID);
                    Vector2 p0 = CloudToGui(_workingPoints[i - 1].Point, center, pixelsPerUnit);
                    Vector2 p1 = CloudToGui(_workingPoints[i].Point, center, pixelsPerUnit);
                    Handles.DrawAAPolyLine(2.2f, p0, p1);
                }
            }

            // Draw point discs
            for (int i = 0; i < _workingPoints.Count; i++)
            {
                Vector2 guiPos = CloudToGui(_workingPoints[i].Point, center, pixelsPerUnit);
                bool isSelected = i == _selectedPointIndex;
                Handles.color = isSelected ? Color.yellow : GetStrokeColor(_workingPoints[i].StrokeID);
                Handles.DrawSolidDisc(guiPos, Vector3.forward, isSelected ? 4.5f : 3.2f);
            }
            Handles.EndGUI();

            // Optional point index labels
            if (_showPointIndices)
            {
                GUIStyle idxStyle = new(EditorStyles.miniLabel)
                {
                    fontSize = 9,
                    normal = { textColor = new Color(0.92f, 0.92f, 0.92f, 0.9f) }
                };
                for (int i = 0; i < _workingPoints.Count; i++)
                {
                    Vector2 guiPos = CloudToGui(_workingPoints[i].Point, center, pixelsPerUnit);
                    GUI.Label(new Rect(guiPos.x + 4f, guiPos.y - 8f, 22f, 14f), i.ToString(), idxStyle);
                }
            }

            // Interactive dragging of $P points
            if (_enablePointDragging)
            {
                HandlePointCloudInput(rect, center, pixelsPerUnit);
            }
        }

        /// <summary>
        /// Handles picking and dragging individual <see cref="PDollar.PDollarPoint"/> handles inside the point-cloud preview.
        /// </summary>
        /// <param name="rect">The IMGUI rectangle of the point-cloud preview.</param>
        /// <param name="center">The GUI pixel coordinate corresponding to cloud origin <c>(0, 0)</c>.</param>
        /// <param name="pixelsPerUnit">Scale factor converting normalized point-cloud units to GUI pixels.</param>
        private void HandlePointCloudInput(Rect rect, Vector2 center, float pixelsPerUnit)
        {
            Event evt = Event.current;
            if (evt == null) return;

            if (evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
            {
                int closestIndex = -1;
                float closestDist = POINT_PICK_RADIUS;
                for (int i = 0; i < _workingPoints.Count; i++)
                {
                    Vector2 guiPos = CloudToGui(_workingPoints[i].Point, center, pixelsPerUnit);
                    float d = Vector2.Distance(guiPos, evt.mousePosition);
                    if (d < closestDist)
                    {
                        closestDist = d;
                        closestIndex = i;
                    }
                }

                _selectedPointIndex = closestIndex;
                _draggingPointIndex = closestIndex;
                Repaint();
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && _draggingPointIndex >= 0 && _draggingPointIndex < _workingPoints.Count)
            {
                Vector2 clamped = new(
                    Mathf.Clamp(evt.mousePosition.x, rect.xMin + 6f, rect.xMax - 6f),
                    Mathf.Clamp(evt.mousePosition.y, rect.yMin + 6f, rect.yMax - 6f));
                Vector2 cloudPos = GuiToCloud(clamped, center, pixelsPerUnit);

                PDollar.PDollarPoint pt = _workingPoints[_draggingPointIndex];
                _workingPoints[_draggingPointIndex] = new PDollar.PDollarPoint(cloudPos, pt.StrokeID);
                _pointsManuallyEdited = true;
                Repaint();
                evt.Use();
            }
            else if ((evt.type == EventType.MouseUp || evt.rawType == EventType.MouseUp) && _draggingPointIndex >= 0)
            {
                _draggingPointIndex = -1;
                evt.Use();
            }
        }
        #endregion

        #region Bake Settings & Manual $P Points List
        /// <summary>
        /// Draws the collapsible foldout for resolution, padding, brush thickness, and color settings.
        /// </summary>
        private void DrawBakeSettingsSection()
        {
            _showBakeSettings = EditorGUILayout.Foldout(_showBakeSettings, "Bake & Brush Settings", toggleOnLabelClick: true);
            if (!_showBakeSettings) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            {
                EditorGUI.BeginChangeCheck();
                _resolution = EditorGUILayout.Vector2IntField("Resolution", _resolution);
                _resolution.x = Mathf.Max(8, _resolution.x);
                _resolution.y = Mathf.Max(8, _resolution.y);

                _padding = EditorGUILayout.Vector2Field("Padding", _padding);
                _padding.x = Mathf.Clamp(_padding.x, 0f, (_resolution.x - 2) * 0.5f);
                _padding.y = Mathf.Clamp(_padding.y, 0f, (_resolution.y - 2) * 0.5f);

                _brushThickness = EditorGUILayout.IntSlider("Brush Thickness", _brushThickness, 1, 20);
                _brushColor = EditorGUILayout.ColorField("Brush Color", _brushColor);
                _backgroundColor = EditorGUILayout.ColorField("Background Color", _backgroundColor);

                if (EditorGUI.EndChangeCheck() && _rawStrokes.Count > 0)
                {
                    RebuildLiveOutputsFromCanvas(preserveManualPoints: _pointsManuallyEdited);
                }
            }
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// Draws the collapsible scrollable list allowing exact numeric editing, addition, and deletion of individual $P points.
        /// </summary>
        private void DrawManualPointsSection()
        {
            _showManualPointsList = EditorGUILayout.Foldout(
                _showManualPointsList,
                $"Manual $P Points Editor ({_workingPoints.Count} points)",
                toggleOnLabelClick: true);

            if (!_showManualPointsList) return;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            {
                _pointsListScroll = EditorGUILayout.BeginScrollView(_pointsListScroll, GUILayout.Height(160f));
                {
                    int removeIndex = -1;
                    for (int i = 0; i < _workingPoints.Count; i++)
                    {
                        PDollar.PDollarPoint pt = _workingPoints[i];
                        bool isSelected = i == _selectedPointIndex;
                        Color prevBg = GUI.backgroundColor;
                        if (isSelected) GUI.backgroundColor = new Color(0.95f, 0.85f, 0.35f, 1f);

                        EditorGUILayout.BeginHorizontal();
                        {
                            if (GUILayout.Button($"#{i:00}", GUILayout.Width(36f)))
                            {
                                _selectedPointIndex = i;
                                Repaint();
                            }

                            EditorGUI.BeginChangeCheck();
                            Vector2 newPos = EditorGUILayout.Vector2Field(GUIContent.none, pt.Point, GUILayout.MinWidth(140f));
                            GUILayout.Label("Stroke", GUILayout.Width(42f));
                            int newStrokeId = Mathf.Max(0, EditorGUILayout.IntField(pt.StrokeID, GUILayout.Width(40f)));
                            if (EditorGUI.EndChangeCheck())
                            {
                                _workingPoints[i] = new PDollar.PDollarPoint(newPos, newStrokeId);
                                _pointsManuallyEdited = true;
                                _selectedPointIndex = i;
                            }

                            if (GUILayout.Button("×", GUILayout.Width(22f)))
                            {
                                removeIndex = i;
                            }
                        }
                        EditorGUILayout.EndHorizontal();

                        GUI.backgroundColor = prevBg;
                    }

                    if (removeIndex >= 0)
                    {
                        _workingPoints.RemoveAt(removeIndex);
                        if (_selectedPointIndex == removeIndex) _selectedPointIndex = -1;
                        else if (_selectedPointIndex > removeIndex) _selectedPointIndex--;
                        _pointsManuallyEdited = true;
                    }
                }
                EditorGUILayout.EndScrollView();

                EditorGUILayout.BeginHorizontal();
                {
                    if (GUILayout.Button("+ Add Point"))
                    {
                        int lastStroke = _workingPoints.Count > 0 ? _workingPoints[_workingPoints.Count - 1].StrokeID : 0;
                        _workingPoints.Add(new PDollar.PDollarPoint(Vector2.zero, lastStroke));
                        _selectedPointIndex = _workingPoints.Count - 1;
                        _pointsManuallyEdited = true;
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();
        }
        #endregion

        #region Saving & Sub-Asset Management
        /// <summary>
        /// Validates the current state and draws the primary save button for creating or updating the target <see cref="Rune"/>.
        /// </summary>
        private void DrawSaveSection()
        {
            bool canSave;
            string validationMessage = null;

            if (_mode == EditorMode.CreateNew)
            {
                if (_runeType == null)
                    validationMessage = "Select a RuneType before saving.";
                else if (_rawStrokes.Count == 0 || _previewTexture == null)
                    validationMessage = "Draw a rune on the canvas before saving.";
                else if (_workingPoints.Count <= 1)
                    validationMessage = "At least 2 $P points are required.";
                else if (string.IsNullOrWhiteSpace(_baseAssetName))
                    validationMessage = "Provide an Asset Name.";
                else if (string.IsNullOrWhiteSpace(_outputFolder) || !AssetDatabase.IsValidFolder(_outputFolder))
                    validationMessage = "Output Folder must be a valid folder under Assets/.";

                canSave = validationMessage == null;
            }
            else
            {
                if (_editingRune == null)
                    validationMessage = "Select an existing Rune to edit.";
                else if (_runeType == null)
                    validationMessage = "Select a RuneType before saving.";
                else if (_rawStrokes.Count == 0 && _editingRune.Texture == null)
                    validationMessage = "Draw a rune on the canvas to generate a Texture2D.";
                else if (_workingPoints.Count <= 1)
                    validationMessage = "At least 2 $P points are required.";

                canSave = validationMessage == null;
            }

            if (validationMessage != null)
            {
                EditorGUILayout.HelpBox(validationMessage, MessageType.Warning);
            }

            GUI.enabled = canSave;
            string buttonLabel = _mode == EditorMode.CreateNew ? "Save New Rune" : "Save Changes to Rune";
            if (GUILayout.Button(buttonLabel, GUILayout.Height(34f)))
            {
                if (_mode == EditorMode.CreateNew)
                    SaveNewRuneAsset();
                else
                    SaveExistingRuneAsset();
            }
            GUI.enabled = true;
        }

        /// <summary>
        /// Creates a new <see cref="Rune"/> asset, embeds its baked <see cref="Texture2D"/> as a sub-asset,
        /// optionally registers it into <see cref="_targetRuneSet"/>, and refreshes the AssetDatabase.
        /// </summary>
        private void SaveNewRuneAsset()
        {
            string assetPath = BuildUniqueAssetPath(_outputFolder, _baseAssetName, _autoIncrementName);
            string assetName = Path.GetFileNameWithoutExtension(assetPath);

            Rune rune = CreateInstance<Rune>();
            rune.name = assetName;
            AssetDatabase.CreateAsset(rune, assetPath);

            // Clone preview texture and embed it as a sub-asset inside the .asset container
            Texture2D embeddedTexture = CloneTextureForSubAsset(_previewTexture, $"{assetName}_Texture");
            AssetDatabase.AddObjectToAsset(embeddedTexture, rune);

            rune.SetData(_runeType, embeddedTexture, _workingPoints.ToArray());

            if (_targetRuneSet != null && _targetRuneSet.Type == _runeType)
            {
                _targetRuneSet.AddRune(rune);
                string setPath = AssetDatabase.GetAssetPath(_targetRuneSet);
                if (!string.IsNullOrEmpty(setPath))
                {
                    AssetDatabase.ImportAsset(setPath, ImportAssetOptions.ForceUpdate);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            EditorGUIUtility.PingObject(rune);

            if (_clearAfterSave)
            {
                ClearDrawingAndPoints();
            }

            Repaint();
        }

        /// <summary>
        /// Updates <see cref="_editingRune"/> in-place, preserving its asset GUID while updating or replacing its embedded
        /// <see cref="Texture2D"/> sub-asset, <see cref="RuneType"/>, and $P points.
        /// </summary>
        private void SaveExistingRuneAsset()
        {
            string assetPath = AssetDatabase.GetAssetPath(_editingRune);
            if (string.IsNullOrEmpty(assetPath))
            {
                Log.Error($"Could not resolve asset path for rune '{_editingRune.name}'.", _editingRune);
                return;
            }

            Texture2D finalTexture = _editingRune.Texture;

            if (_rawStrokes.Count > 0 && _previewTexture != null)
            {
                bool existingIsOwnSubAsset = finalTexture != null &&
                                             AssetDatabase.IsSubAsset(finalTexture) &&
                                             AssetDatabase.GetAssetPath(finalTexture) == assetPath;

                if (existingIsOwnSubAsset &&
                    finalTexture.width == _previewTexture.width &&
                    finalTexture.height == _previewTexture.height &&
                    finalTexture.isReadable)
                {
                    // Update existing sub-asset pixels in-place to preserve internal fileID
                    finalTexture.SetPixels32(_previewTexture.GetPixels32());
                    finalTexture.Apply();
                    EditorUtility.SetDirty(finalTexture);
                }
                else
                {
                    Texture2D newSubAsset = CloneTextureForSubAsset(_previewTexture, $"{_editingRune.name}_Texture");
                    AssetDatabase.AddObjectToAsset(newSubAsset, _editingRune);

                    if (existingIsOwnSubAsset)
                    {
                        AssetDatabase.RemoveObjectFromAsset(finalTexture);
                        DestroyImmediate(finalTexture, allowDestroyingAssets: true);
                    }

                    finalTexture = newSubAsset;
                }
            }

            _editingRune.SetData(_runeType, finalTexture, _workingPoints.ToArray());

            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            ClearCanvasStrokesOnly();
            LoadWorkingPointsFromRune(_editingRune);
            EditorGUIUtility.PingObject(_editingRune);
            Repaint();
        }
        #endregion

        #region Processing & Helpers
        /// <summary>
        /// Runs the runtime normalization, rasterization, and $P point-cloud pipeline on <see cref="_rawStrokes"/>
        /// to refresh the live preview texture and working points.
        /// </summary>
        /// <param name="preserveManualPoints">When <see langword="true"/>, keeps existing manual edits to <see cref="_workingPoints"/> intact.</param>
        private void RebuildLiveOutputsFromCanvas(bool preserveManualPoints = false)
        {
            ReleasePreviewTexture();

            List<List<LineSegment>> rawSegmentStrokes = ConvertRawStrokesToSegments();
            if (rawSegmentStrokes.Count == 0)
            {
                if (!preserveManualPoints)
                {
                    _workingPoints.Clear();
                    _pointsManuallyEdited = false;
                }
                Repaint();
                return;
            }

            List<List<LineSegment>> normalizedStrokes = RuneProcessor.NormalizeStrokes(rawSegmentStrokes, _resolution, _padding);
            if (normalizedStrokes.Count == 0)
            {
                Repaint();
                return;
            }

            // Rasterize live texture using the exact runtime TextureDrawer pipeline
            _previewTexture = TextureDrawer.CreateSolidTexture(_resolution.x, _resolution.y, _backgroundColor);
            TextureDrawer.DrawStrokes(_previewTexture, normalizedStrokes, _brushThickness, _brushColor);

            // Compute normalized $P point cloud unless preserving manual edits during a brush-only tweak
            if (!preserveManualPoints)
            {
                List<PDollar.PDollarPoint> rawCloud = PDollar.ToPoints(normalizedStrokes);
                _workingPoints.Clear();
                if (rawCloud.Count > 1)
                {
                    _workingPoints.AddRange(PDollar.Normalize(rawCloud));
                }
                _pointsManuallyEdited = false;
                _selectedPointIndex = -1;
            }

            Repaint();
        }

        /// <summary>
        /// Converts the raw canvas polylines in <see cref="_rawStrokes"/> into grouped <see cref="LineSegment"/> strokes.
        /// </summary>
        /// <returns>A list of strokes suitable for <see cref="RuneProcessor.NormalizeStrokes"/>.</returns>
        private List<List<LineSegment>> ConvertRawStrokesToSegments()
        {
            List<List<LineSegment>> strokes = new(_rawStrokes.Count);

            for (int s = 0; s < _rawStrokes.Count; s++)
            {
                List<Vector2> pts = _rawStrokes[s];
                if (pts == null || pts.Count == 0) continue;

                List<LineSegment> segments = new(Mathf.Max(1, pts.Count - 1));
                if (pts.Count == 1)
                {
                    segments.Add(new LineSegment(pts[0], pts[0]));
                }
                else
                {
                    for (int i = 0; i < pts.Count - 1; i++)
                    {
                        segments.Add(new LineSegment(pts[i], pts[i + 1]));
                    }
                }

                strokes.Add(segments);
            }

            return strokes;
        }

        /// <summary>
        /// Copies the saved $P points from <paramref name="rune"/> into <see cref="_workingPoints"/> and resets the manual-edit flag.
        /// </summary>
        /// <param name="rune">The rune whose points should be loaded.</param>
        private void LoadWorkingPointsFromRune(Rune rune)
        {
            _workingPoints.Clear();
            _pointsManuallyEdited = false;

            if (rune == null || rune.Points == null) return;

            for (int i = 0; i < rune.Points.Count; i++)
            {
                _workingPoints.Add(rune.Points[i]);
            }
        }

        /// <summary>
        /// Clears all strokes from the drawing canvas and releases <see cref="_previewTexture"/> without clearing <see cref="_workingPoints"/>.
        /// </summary>
        private void ClearCanvasStrokesOnly()
        {
            _rawStrokes.Clear();
            _currentStroke = null;
            _isDrawingOnCanvas = false;
            ReleasePreviewTexture();
        }

        /// <summary>
        /// Clears both the drawing canvas strokes and the working $P point cloud selection state.
        /// </summary>
        private void ClearDrawingAndPoints()
        {
            ClearCanvasStrokesOnly();
            _workingPoints.Clear();
            _pointsManuallyEdited = false;
            _selectedPointIndex = -1;
            _draggingPointIndex = -1;
        }

        /// <summary>
        /// Immediately destroys <see cref="_previewTexture"/> if allocated to prevent editor texture leaks.
        /// </summary>
        private void ReleasePreviewTexture()
        {
            if (_previewTexture != null)
            {
                DestroyImmediate(_previewTexture);
                _previewTexture = null;
            }
        }

        /// <summary>
        /// Creates a persistent <see cref="Texture2D"/> copy of <paramref name="source"/> ready to be embedded as a sub-asset.
        /// </summary>
        /// <param name="source">The readable source texture to clone.</param>
        /// <param name="textureName">The asset name assigned to the cloned sub-asset texture.</param>
        /// <returns>A newly created <see cref="Texture2D"/> containing a copy of <paramref name="source"/>'s pixels.</returns>
        private static Texture2D CloneTextureForSubAsset(Texture2D source, string textureName)
        {
            Texture2D copy = new(source.width, source.height, TextureFormat.RGBA32, mipChain: false)
            {
                name = textureName,
                filterMode = source.filterMode,
                wrapMode = TextureWrapMode.Clamp
            };
            copy.SetPixels32(source.GetPixels32());
            copy.Apply();
            return copy;
        }

        /// <summary>
        /// Generates a unique project-relative <c>.asset</c> path inside <paramref name="folder"/> using <paramref name="baseName"/>.
        /// </summary>
        /// <param name="folder">Valid project folder path under <c>Assets/</c>.</param>
        /// <param name="baseName">Base file name without extension.</param>
        /// <param name="autoIncrement">When <see langword="true"/>, finds the first free <c>_01</c>, <c>_02</c>, ... suffix.</param>
        /// <returns>A unique asset path safe to pass to <see cref="AssetDatabase.CreateAsset"/>.</returns>
        private static string BuildUniqueAssetPath(string folder, string baseName, bool autoIncrement)
        {
            string sanitized = baseName.Trim();
            if (!autoIncrement)
            {
                return AssetDatabase.GenerateUniqueAssetPath($"{folder}/{sanitized}.asset");
            }

            for (int index = 1; index < 10000; index++)
            {
                string candidate = $"{folder}/{sanitized}_{index:00}.asset";
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(candidate) == null)
                {
                    return candidate;
                }
            }

            return AssetDatabase.GenerateUniqueAssetPath($"{folder}/{sanitized}.asset");
        }

        /// <summary>
        /// Converts a top-left IMGUI mouse coordinate into bottom-left canvas space (Y up) matching <see cref="Texture2D"/> and runtime cameras.
        /// </summary>
        /// <param name="guiPos">The mouse position in IMGUI coordinates.</param>
        /// <param name="canvasRect">The canvas IMGUI rectangle.</param>
        /// <returns>The equivalent position in bottom-left canvas space.</returns>
        private static Vector2 GuiToCanvas(Vector2 guiPos, Rect canvasRect)
        {
            return new Vector2(guiPos.x - canvasRect.xMin, canvasRect.yMax - guiPos.y);
        }

        /// <summary>
        /// Converts a bottom-left canvas coordinate (Y up) back into top-left IMGUI space for rendering.
        /// </summary>
        /// <param name="canvasPos">The position in bottom-left canvas space.</param>
        /// <param name="canvasRect">The canvas IMGUI rectangle.</param>
        /// <returns>The equivalent position in IMGUI coordinates.</returns>
        private static Vector2 CanvasToGui(Vector2 canvasPos, Rect canvasRect)
        {
            return new Vector2(canvasRect.xMin + canvasPos.x, canvasRect.yMax - canvasPos.y);
        }

        /// <summary>
        /// Projects a normalized $P point-cloud coordinate (origin-centered, Y up) into top-left IMGUI space.
        /// </summary>
        /// <param name="cloudPos">The point-cloud coordinate.</param>
        /// <param name="center">The GUI pixel coordinate representing the cloud origin.</param>
        /// <param name="pixelsPerUnit">Scale factor from cloud units to GUI pixels.</param>
        /// <returns>The projected GUI coordinate.</returns>
        private static Vector2 CloudToGui(Vector2 cloudPos, Vector2 center, float pixelsPerUnit)
        {
            return new Vector2(center.x + cloudPos.x * pixelsPerUnit, center.y - cloudPos.y * pixelsPerUnit);
        }

        /// <summary>
        /// Converts a top-left IMGUI coordinate inside the point-cloud preview back into normalized $P cloud space (Y up).
        /// </summary>
        /// <param name="guiPos">The GUI pixel coordinate.</param>
        /// <param name="center">The GUI pixel coordinate representing the cloud origin.</param>
        /// <param name="pixelsPerUnit">Scale factor from cloud units to GUI pixels.</param>
        /// <returns>The unprojected point-cloud coordinate.</returns>
        private static Vector2 GuiToCloud(Vector2 guiPos, Vector2 center, float pixelsPerUnit)
        {
            return new Vector2((guiPos.x - center.x) / pixelsPerUnit, (center.y - guiPos.y) / pixelsPerUnit);
        }

        /// <summary>
        /// Returns a deterministic display color from <see cref="StrokePalette"/> for the specified stroke identifier.
        /// </summary>
        /// <param name="strokeId">The stroke index to colorize.</param>
        /// <returns>A <see cref="Color"/> assigned to <paramref name="strokeId"/>.</returns>
        private static Color GetStrokeColor(int strokeId)
        {
            return StrokePalette[Mathf.Abs(strokeId) % StrokePalette.Length];
        }
        #endregion
    }
}

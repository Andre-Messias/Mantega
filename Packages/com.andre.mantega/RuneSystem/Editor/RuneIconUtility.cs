namespace Mantega.RuneSystem.Editor
{
    using UnityEditor;
    using UnityEngine;

    /// <summary>
    /// Shared editor utility for generating safe static preview textures and resolving icons for RuneSystem assets.
    /// </summary>
    internal static class RuneIconUtility
    {
        /// <summary>
        /// Creates a readable resized copy of <paramref name="source"/> suitable for returning from
        /// <see cref="UnityEditor.Editor.RenderStaticPreview"/>.
        /// </summary>
        /// <remarks>Uses a temporary <see cref="RenderTexture"/> and <see cref="Graphics.Blit(Texture, RenderTexture)"/>
        /// so compressed or non-readable source textures work without errors, and returns a newly allocated
        /// <see cref="Texture2D"/> that Unity can safely destroy after caching the thumbnail.</remarks>
        public static Texture2D CreateStaticPreview(Texture2D source, int width, int height)
        {
            if (source == null || width <= 0 || height <= 0) return null;

            RenderTexture rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;

            try
            {
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                Graphics.Blit(source, rt);
                RenderTexture.active = rt;

                Texture2D preview = new(width, height, TextureFormat.RGBA32, mipChain: false);
                preview.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                preview.Apply();
                return preview;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        /// <summary>
        /// Gets the default custom icon assigned to the <see cref="MonoScript"/> of <paramref name="target"/> in its .cs.meta.
        /// </summary>
        public static Texture2D GetDefaultScriptIcon(ScriptableObject target)
        {
            if (target == null) return null;
            MonoScript script = MonoScript.FromScriptableObject(target);
            return script != null ? EditorGUIUtility.GetIconForObject(script) : null;
        }

        /// <summary>
        /// Resolves the best display icon for a <see cref="Rune"/>, falling back to its script's default icon.
        /// </summary>
        public static Texture2D ResolveIcon(Rune rune)
        {
            if (rune == null) return null;
            return rune.Texture != null ? rune.Texture : GetDefaultScriptIcon(rune);
        }

        /// <summary>
        /// Resolves the best display icon for a <see cref="RuneType"/>, falling back to its script's default icon.
        /// </summary>
        public static Texture2D ResolveIcon(RuneType runeType)
        {
            if (runeType == null) return null;
            return runeType.Icon != null ? runeType.Icon : GetDefaultScriptIcon(runeType);
        }

        /// <summary>
        /// Resolves the best display icon for a <see cref="RuneSet"/>, falling back to its <see cref="RuneType.Icon"/>
        /// and then to its script's default icon.
        /// </summary>
        public static Texture2D ResolveIcon(RuneSet set)
        {
            if (set == null) return null;
            if (set.Icon != null) return set.Icon;
            if (set.Type != null && set.Type.Icon != null) return set.Type.Icon;
            return GetDefaultScriptIcon(set);
        }
    }
}

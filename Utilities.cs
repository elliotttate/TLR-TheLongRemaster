using UnityEngine;
using Il2Cpp;
using MelonLoader;
using System.Collections.Generic;

namespace TheLongRemaster
{
    internal static class Utils
    {
        // ============================================================================
        // ASSET CACHES - Load each asset only ONCE
        // ============================================================================

        private static readonly Dictionary<string, Mesh> _meshCache = new();
        private static readonly Dictionary<string, Texture2D> _textureCache = new();
        private static readonly Dictionary<string, Material> _materialCache = new();
        private static readonly Dictionary<string, Material> _glassMaterialCache = new();

        // Base materials - loaded once and reused as templates
        private static Material? _baseMaterial;
        private static Material? _baseGlassMaterial;

        // ============================================================================
        // SCENE DETECTION
        // ============================================================================

        public static bool IsMainScene(string scene)
        {
            return !(string.IsNullOrEmpty(scene) ||
                     scene.Contains("MainMenu") ||
                     scene == "Boot" ||
                     scene == "Empty" ||
                     scene.Contains("_SANDBOX") ||
                     scene.Contains("_DLC01"));
        }

        // ============================================================================
        // OPTIMIZED NAME COMPARISON - No regex in hot path
        // ============================================================================

        public static bool CompareName(string name, string compare)
        {
            string sanitized = SanitizeObjectName(name);

            // Exact match first (fastest)
            if (sanitized.Equals(compare, System.StringComparison.OrdinalIgnoreCase))
                return true;

            // Contains check as fallback
            return sanitized.IndexOf(compare, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Sanitizes object name by removing spaces, parenthetical content, and trailing digits.
        /// Optimized to avoid regex operations.
        /// </summary>
        public static string SanitizeObjectName(string s)
        {
            if (string.IsNullOrEmpty(s))
                return s;

            // Use a char array for efficient manipulation
            char[] result = new char[s.Length];
            int resultIndex = 0;
            bool inParentheses = false;

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];

                if (c == '(')
                {
                    inParentheses = true;
                    continue;
                }
                if (c == ')')
                {
                    inParentheses = false;
                    continue;
                }
                if (inParentheses)
                    continue;

                // Skip spaces
                if (c == ' ')
                    continue;

                result[resultIndex++] = c;
            }

            // Remove trailing digits
            while (resultIndex > 0 && char.IsDigit(result[resultIndex - 1]))
            {
                resultIndex--;
            }

            return new string(result, 0, resultIndex);
        }

        /// <summary>
        /// Gets normalized lookup keys for dictionary matching.
        /// Tries multiple variants to handle prefixes and LOD suffixes.
        /// </summary>
        public static IEnumerable<string> GetLookupKeys(string objectName)
        {
            string sanitized = SanitizeObjectName(objectName);
            if (string.IsNullOrEmpty(sanitized))
                yield break;

            foreach (string key in BuildLookupKeys(sanitized))
                yield return key;

            string noLod = StripLodSuffix(sanitized);
            if (!noLod.Equals(sanitized, System.StringComparison.OrdinalIgnoreCase))
            {
                foreach (string key in BuildLookupKeys(noLod))
                    yield return key;
            }
        }

        private static IEnumerable<string> BuildLookupKeys(string name)
        {
            yield return name;

            string withPrefab = EnsurePrefabSuffix(name);
            if (!withPrefab.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                yield return withPrefab;

            string noPrefix = StripCommonPrefixes(name);
            if (!noPrefix.Equals(name, System.StringComparison.OrdinalIgnoreCase))
            {
                yield return noPrefix;

                string noPrefixPrefab = EnsurePrefabSuffix(noPrefix);
                if (!noPrefixPrefab.Equals(noPrefix, System.StringComparison.OrdinalIgnoreCase))
                    yield return noPrefixPrefab;
            }

            string noDish = StripDishPrefix(noPrefix);
            if (!noDish.Equals(noPrefix, System.StringComparison.OrdinalIgnoreCase))
            {
                yield return noDish;

                string noDishPrefab = EnsurePrefabSuffix(noDish);
                if (!noDishPrefab.Equals(noDish, System.StringComparison.OrdinalIgnoreCase))
                    yield return noDishPrefab;
            }

            // Handle underscore variations (e.g., OBJ_Bowl_C -> BowlC)
            string noUnderscores = RemoveInternalUnderscores(noPrefix);
            if (!noUnderscores.Equals(noPrefix, System.StringComparison.OrdinalIgnoreCase))
            {
                yield return noUnderscores;

                string noUnderscoresPrefab = EnsurePrefabSuffix(noUnderscores);
                if (!noUnderscoresPrefab.Equals(noUnderscores, System.StringComparison.OrdinalIgnoreCase))
                    yield return noUnderscoresPrefab;
            }
        }

        private static string StripLodSuffix(string name)
        {
            int lodIndex = name.IndexOf("_LOD", System.StringComparison.OrdinalIgnoreCase);
            if (lodIndex >= 0)
                return name.Substring(0, lodIndex);

            return name;
        }

        private static string StripCommonPrefixes(string name)
        {
            if (name.StartsWith("OBJ_", System.StringComparison.OrdinalIgnoreCase))
                return name.Substring(4);
            if (name.StartsWith("INTERACTIVE_", System.StringComparison.OrdinalIgnoreCase))
                return name.Substring(12);
            if (name.StartsWith("CONTAINER_", System.StringComparison.OrdinalIgnoreCase))
                return name.Substring(10);

            return name;
        }

        private static string StripDishPrefix(string name)
        {
            if (name.StartsWith("Dish", System.StringComparison.OrdinalIgnoreCase))
                return name.Substring(4);

            return name;
        }

        private static string EnsurePrefabSuffix(string name)
        {
            if (name.EndsWith("_Prefab", System.StringComparison.OrdinalIgnoreCase))
                return name;

            return name + "_Prefab";
        }

        /// <summary>
        /// Removes internal underscores from name while preserving _Prefab suffix.
        /// e.g., "Bowl_C_Prefab" -> "BowlC_Prefab", "Bowl_B" -> "BowlB"
        /// </summary>
        private static string RemoveInternalUnderscores(string name)
        {
            // Preserve _Prefab suffix if present
            bool hasPrefabSuffix = name.EndsWith("_Prefab", System.StringComparison.OrdinalIgnoreCase);
            string baseName = hasPrefabSuffix ? name.Substring(0, name.Length - 7) : name;

            // Remove underscores from base name
            string cleaned = baseName.Replace("_", "");

            return hasPrefabSuffix ? cleaned + "_Prefab" : cleaned;
        }

        // ============================================================================
        // CACHED ASSET LOADING
        // ============================================================================

        /// <summary>
        /// Loads a mesh from the TLR bundle with caching.
        /// Each mesh is only loaded once from the bundle.
        /// </summary>
        public static Mesh LoadTLRMesh(string meshName)
        {
            if (_meshCache.TryGetValue(meshName, out var cached))
                return cached;

            var mesh = TLRMelon.TLRBundle.LoadAsset<Mesh>(meshName);
            if (mesh != null)
            {
                _meshCache[meshName] = mesh;
                if (Settings.instance.DebugObjects)
                    MelonLogger.Msg($"[Cache] Loaded mesh: {meshName}");
            }
            return mesh;
        }

        /// <summary>
        /// Loads a texture from the TLR bundle with caching.
        /// </summary>
        public static Texture2D LoadTLRTexture(string textureName)
        {
            if (_textureCache.TryGetValue(textureName, out var cached))
                return cached;

            var texture = TLRMelon.TLRBundle.LoadAsset<Texture2D>(textureName);
            if (texture != null)
            {
                _textureCache[textureName] = texture;
                if (Settings.instance.DebugObjects)
                    MelonLogger.Msg($"[Cache] Loaded texture: {textureName}");
            }
            return texture;
        }

        /// <summary>
        /// Gets the base material template (loaded once from GEAR_Stick).
        /// </summary>
        private static Material GetBaseMaterial()
        {
            if (_baseMaterial == null)
            {
                var gearPrefab = GearItem.LoadGearItemPrefab("GEAR_Stick");
                if (gearPrefab != null)
                {
                    var child = gearPrefab.gameObject.transform.GetChild(0);
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (renderer != null)
                    {
                        _baseMaterial = renderer.material;
                        if (Settings.instance.DebugObjects)
                            MelonLogger.Msg("[Cache] Loaded base material from GEAR_Stick");
                    }
                }
            }
            return _baseMaterial;
        }

        /// <summary>
        /// Gets the base glass material template (loaded once from GEAR_MagnifyingLens).
        /// </summary>
        private static Material GetBaseGlassMaterial()
        {
            if (_baseGlassMaterial == null)
            {
                var gearPrefab = GearItem.LoadGearItemPrefab("GEAR_MagnifyingLens");
                if (gearPrefab != null)
                {
                    var child = gearPrefab.gameObject.transform.GetChild(0);
                    var renderer = child.GetComponent<MeshRenderer>();
                    if (renderer != null && renderer.materials.Length > 1)
                    {
                        _baseGlassMaterial = renderer.materials[1];
                        if (Settings.instance.DebugObjects)
                            MelonLogger.Msg("[Cache] Loaded base glass material from GEAR_MagnifyingLens");
                    }
                }
            }
            return _baseGlassMaterial;
        }

        /// <summary>
        /// Creates a TLD-compatible material with the specified texture.
        /// Materials are cached - same texture returns same material instance.
        /// </summary>
        public static Material MakeTLDMatWithTexture(string textureName)
        {
            if (_materialCache.TryGetValue(textureName, out var cached))
                return cached;

            var baseMat = GetBaseMaterial();
            if (baseMat == null)
            {
                MelonLogger.Error($"Failed to get base material for texture: {textureName}");
                return null;
            }

            var mat = new Material(baseMat);
            mat.name = textureName + "_mat";
            mat.mainTexture = LoadTLRTexture(textureName);

            _materialCache[textureName] = mat;

            if (Settings.instance.DebugObjects)
                MelonLogger.Msg($"[Cache] Created material: {textureName}");

            return mat;
        }

        /// <summary>
        /// Creates a TLD-compatible glass material with the specified texture.
        /// Glass materials are cached separately.
        /// </summary>
        public static Material MakeTLDGlassMatWithTexture(string textureName)
        {
            if (_glassMaterialCache.TryGetValue(textureName, out var cached))
                return cached;

            var baseMat = GetBaseGlassMaterial();
            if (baseMat == null)
            {
                MelonLogger.Error($"Failed to get base glass material for texture: {textureName}");
                return null;
            }

            var mat = new Material(baseMat);
            mat.name = textureName + "_Glass_mat";
            mat.mainTexture = LoadTLRTexture(textureName);

            _glassMaterialCache[textureName] = mat;

            if (Settings.instance.DebugObjects)
                MelonLogger.Msg($"[Cache] Created glass material: {textureName}");

            return mat;
        }

        // ============================================================================
        // LOGGING UTILITIES
        // ============================================================================

        public static void LogObjSwap(string obj)
        {
            if (Settings.instance.DebugObjects)
            {
                MelonLogger.Msg("Swap object for remaster: " + obj);
            }
        }

        public static void LogObjCount(GameObject[] list)
        {
            if (Settings.instance.DebugObjects)
            {
                MelonLogger.Msg("Found objects in scene: " + list.Length);
            }
        }

        public static void LogPerformance(string message, System.Diagnostics.Stopwatch sw)
        {
            if (Settings.instance.DebugObjects)
            {
                MelonLogger.Msg($"[Perf] {message}: {sw.ElapsedMilliseconds}ms");
            }
        }

        // ============================================================================
        // COMPONENT HELPERS
        // ============================================================================

        public static MeshFilter[] GrabObjChildrenFilters(GameObject obj)
        {
            return obj.GetComponentsInChildren<MeshFilter>();
        }

        public static MeshRenderer[] GrabObjChildrenRenderers(GameObject obj)
        {
            return obj.GetComponentsInChildren<MeshRenderer>();
        }

        // ============================================================================
        // CACHE MANAGEMENT
        // ============================================================================

        /// <summary>
        /// Clears all asset caches. Call when unloading or if memory is a concern.
        /// </summary>
        public static void ClearCaches()
        {
            _meshCache.Clear();
            _textureCache.Clear();
            _materialCache.Clear();
            _glassMaterialCache.Clear();
            // Don't clear base materials - they're still valid

            if (Settings.instance.DebugObjects)
                MelonLogger.Msg("[Cache] All caches cleared");
        }

        /// <summary>
        /// Reports current cache statistics.
        /// </summary>
        public static void LogCacheStats()
        {
            MelonLogger.Msg($"[Cache Stats] Meshes: {_meshCache.Count}, Textures: {_textureCache.Count}, " +
                           $"Materials: {_materialCache.Count}, Glass Materials: {_glassMaterialCache.Count}");
        }
    }
}

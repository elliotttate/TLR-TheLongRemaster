using MelonLoader;
using UnityEngine;
using Il2Cpp;
using Il2CppTLD.Gear;
using System.Collections.Generic;
using System.Diagnostics;
using Action = System.Action;

namespace TheLongRemaster
{
    public class TLRMelon : MelonMod
    {
        private static AssetBundle? assetBundle;

        internal static AssetBundle TLRBundle
        {
            get => assetBundle ?? throw new System.NullReferenceException(nameof(assetBundle));
        }

        // ============================================================================
        // SWAP ACTION REGISTRY - Dictionary-based lookup replaces 40+ if statements
        // ============================================================================

        private static readonly Dictionary<string, System.Action<GameObject>> SwapActions = new(System.StringComparer.OrdinalIgnoreCase)
        {
            // Metal Frame Beds
            ["INTERACTIVE_TwinBedB"] = SwapMetalBed,

            // Chairs
            ["Obj_ChairA_Prefab"] = SwapChairA,

            // Metal Lockers
            ["MetalLockerC"] = SwapLockerTriple,
            ["MetalLockerB"] = SwapLockerDouble,
            ["OBJ_MetalLockerDoorA1_Prefab"] = SwapLockerDoorBreakable,
            ["OBJ_MetalLockerDoorA_Prefab"] = SwapLockerDoorBreakable,
            ["CONTAINER_MetalLockerA"] = SwapLockerSingle,
            ["OBJ_MetalLockerA_Prefab"] = SwapLockerSingleBreakable,

            // Bunk Beds
            ["INTERACTIVE_BunkBed"] = SwapBunkBed,

            // Filing Cabinets
            ["CONTAINER_MetalFileCabinetA"] = SwapFilingCabinet,
            ["OBJ_MetalFileCabinetB_Prefab"] = SwapFilingCabinetBroken,
            ["OBJ_MetalCabinetA_Prefab"] = SwapFilingCabinetBroken,
            ["OBJ_MetalFileCabinetDrawerA2_Prefab"] = SwapFilingCabinetDrawer,
            ["OBJ_MetalFileCabinet_Prefab"] = SwapFilingCabinetFull,

            // Dishes - Cups
            ["OBJ_CupA_Prefab"] = SwapGlassCup,

            // Dishes - Bowls
            ["BowlC_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlCTLR"),
            ["BowlB_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlBTLR"),
            ["BowlBBroken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlBBrokenTLR"),
            ["BowlA2Broken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlBBrokenTLR"),
            ["BowlA_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlATLR"),
            ["BowlA1_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlATLR"),
            ["BowlA2_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishBowlBTLR"),

            // Dishes - Plates
            ["OBJ_DishPlateA_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateATLR"),
            ["PlateA1_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateATLR"),
            ["PlateB1_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB1TLR"),
            ["PlateB2_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB2TLR"),
            ["PlateB3_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB3TLR"),
            ["PlateABroken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateABrokenTLR"),
            ["PlateA1Broken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateABrokenTLR"),
            ["PlateB1Broken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB1BrokenTLR"),
            ["PlateB2Broken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB2BrokenTLR"),
            ["PlateB3Broken_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishPlateB3BrokenTLR"),

            // Dishes - Serving
            ["DishServeB1_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishServeB1TLR"),
            ["DishServeB2_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishServeB2TLR"),
            ["DishServeB3_Prefab"] = (obj) => SwapSimpleDish(obj, "SM_DishServeB3TLR"),

            // Pillows
            ["WhalingShipBedPillow_Prefab"] = SwapPillow,
            ["OBJ_WhalingShipBedPillow_Prefab"] = SwapPillow,

            // Curtains
            ["OBJ_CurtainA_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainATLR"),
            ["OBJ_CurtainB_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainBTLR"),
            ["OBJ_CurtainC_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainCTLR"),
            ["OBJ_CurtainD_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainDTLR"),
            ["OBJ_CurtainE_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainETLR"),
            ["OBJ_CurtainF_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainFTLR"),
            ["CurtainA2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainATLR"),
            ["CurtainB2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainBTLR"),
            ["CurtainC2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainCTLR"),
            ["CurtainD2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainDTLR"),
            ["CurtainE2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainETLR"),
            ["CurtainF2_Prefab"] = (obj) => SwapCurtain(obj, "SM_CurtainFTLR"),

            // Metal Desks
            ["CONTAINER_MetalDesk"] = SwapMetalDesk,
            ["CONTAINER_MetalDesk_DamagedA"] = SwapMetalDesk,
        };

        // ============================================================================
        // MELON LOADER LIFECYCLE
        // ============================================================================

        public override void OnInitializeMelon()
        {
            try
            {
                assetBundle = LoadAssetBundle("TLR.tlrbundle");
            }
            catch (System.Exception ex)
            {
                MelonLogger.Error($"[TLR] Failed to load asset bundle: {ex.Message}");
                throw;
            }

            Settings.instance.AddToModSettings("TLR");

            // Register console commands
            uConsole.RegisterCommand("countGameObjects", new Action(Console_countItems));
            uConsole.RegisterCommand("swapObjectsTLR", new Action(ExecuteMeshSwap));
            uConsole.RegisterCommand("tlrCacheStats", new Action(Utils.LogCacheStats));
            uConsole.RegisterCommand("tlrClearCache", new Action(Utils.ClearCaches));

            MelonLogger.Msg("[TLR] Initialized successfully");
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            if (GameManager.IsMainMenuActive())
                return;

            if (Utils.IsMainScene(sceneName))
            {
                ExecuteMeshSwap();
            }
        }

        // ============================================================================
        // ASSET BUNDLE LOADING
        // ============================================================================

        private static AssetBundle LoadAssetBundle(string path)
        {
            using var stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(path);
            if (stream == null)
                throw new System.Exception($"Failed to load embedded resource: {path}");

            // Write to temp file to avoid IL2CPP GC issues with LoadFromMemory
            string tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TLR_bundle.tmp");
            MelonLogger.Msg($"[TLR] Extracting asset bundle to: {tempPath}");

            using (var fileStream = System.IO.File.Create(tempPath))
            {
                stream.CopyTo(fileStream);
            }

            var fileInfo = new System.IO.FileInfo(tempPath);
            MelonLogger.Msg($"[TLR] Loading asset bundle ({fileInfo.Length} bytes)...");

            var bundle = AssetBundle.LoadFromFile(tempPath);
            if (bundle == null)
                throw new System.Exception($"AssetBundle.LoadFromFile returned null for: {tempPath}");

            MelonLogger.Msg($"[TLR] Asset bundle loaded successfully");
            return bundle;
        }

        // ============================================================================
        // CONSOLE COMMANDS
        // ============================================================================

        public static void Console_countItems()
        {
            GameObject[] SceneObjects = GameManager.FindObjectsOfType<GameObject>();
            uConsole.Log($"Found {SceneObjects.Length} objects in scene");
        }

        // ============================================================================
        // MAIN SWAP EXECUTION - Optimized single-pass with dictionary lookup
        // ============================================================================

        public static void ExecuteMeshSwap()
        {
            var sw = Stopwatch.StartNew();

            GameObject[] sceneObjects = GameManager.FindObjectsOfType<GameObject>();
            Utils.LogObjCount(sceneObjects);

            int swapCount = 0;

            // Single pass through all objects - O(n) instead of O(n * m)
            foreach (GameObject obj in sceneObjects)
            {
                if (obj == null) continue;

                foreach (string key in Utils.GetLookupKeys(obj.name))
                {
                    // Dictionary lookup is O(1) instead of checking 40+ if statements
                    if (!SwapActions.TryGetValue(key, out var swapAction))
                        continue;

                    // Special case: Skip LOD variants for bunk beds
                    if (key.Equals("INTERACTIVE_BunkBed", System.StringComparison.OrdinalIgnoreCase) && obj.name.Contains("LOD"))
                        break;

                    try
                    {
                        swapAction(obj);
                        swapCount++;
                    }
                    catch (System.Exception ex)
                    {
                        MelonLogger.Error($"Error swapping {obj.name}: {ex.Message}");
                    }
                    break;
                }
            }

            sw.Stop();
            Utils.LogPerformance($"Mesh swap complete. Swapped {swapCount} objects", sw);
        }

        // ============================================================================
        // SWAP HANDLERS - Individual object type handlers
        // ============================================================================

        private static void SwapMetalBed(GameObject obj)
        {
            var filter = obj.GetComponent<MeshFilter>();
            if (filter == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_MetalBedFrameTLR_D");
            var renderer = obj.GetComponent<MeshRenderer>();

            filter.mesh = Utils.LoadTLRMesh("SM_MetalBedFrameSingleTLR");
            if (renderer != null) renderer.material = mat;

            // Swap child mattress
            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("OBJ_MetalBedMatressSingle"))
                {
                    f.mesh = Utils.LoadTLRMesh("SM_MetalBedFrameMattressSingleTLR");
                }
            }
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.gameObject.name.Contains("OBJ_MetalBedMatressSingle"))
                {
                    r.material = mat;
                }
            }
        }

        private static void SwapChairA(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_ChairATLR_D");
            var mesh = Utils.LoadTLRMesh("SM_ChairATLR");

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.gameObject.name.Contains("ChairA"))
                    r.material = mat;
            }
            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("ChairA"))
                    f.mesh = mesh;
            }
        }

        private static void SwapLockerTriple(GameObject obj)
        {
            var renderer = obj.GetComponent<MeshRenderer>();
            if (renderer == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_LockersTLR_D");
            var mat2 = Utils.MakeTLDMatWithTexture("T_LockersBTLR_D");

            renderer.material = mat;
            obj.GetComponent<MeshFilter>().mesh = Utils.LoadTLRMesh("SM_LockerTripleTLR");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("DoorC1"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorATLR");
                else if (f.gameObject.name.Contains("DoorC2"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorBTLR");
                else if (f.gameObject.name.Contains("DoorC3"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorCTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
            {
                r.material = r.gameObject.name.Contains("DoorC2") ? mat2 : mat;
            }
        }

        private static void SwapLockerDouble(GameObject obj)
        {
            if (obj.transform.childCount == 0) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_LockersTLR_D");
            var mat2 = Utils.MakeTLDMatWithTexture("T_LockersBTLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("MetalLockerB"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoubleTLR");
                else if (f.gameObject.name.Contains("DoorB1"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorATLR");
                else if (f.gameObject.name.Contains("DoorB2"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorCTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
            {
                r.material = r.gameObject.name.Contains("DoorB2") ? mat2 : mat;
            }
        }

        private static void SwapLockerDoorBreakable(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_LockersBTLR_D");
            var mesh = Utils.LoadTLRMesh("SM_LockerDoorATLR");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
                f.mesh = mesh;
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapLockerSingle(GameObject obj)
        {
            if (obj.transform.childCount <= 1) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_LockersTLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("Door"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerDoorCTLR");
                else if (f.gameObject.name.Contains("MetalLockerA"))
                    f.mesh = Utils.LoadTLRMesh("SM_LockerSingleTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapLockerSingleBreakable(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_LockersTLR_D");
            var mesh = Utils.LoadTLRMesh("SM_LockerSingleTLR");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
                f.mesh = mesh;
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapBunkBed(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_BunkBedTLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("BedFrame"))
                    f.mesh = Utils.LoadTLRMesh("SM_BunkBed_MattressTLR");
                else if (f.gameObject.name.Contains("BedBedding"))
                    f.mesh = Utils.LoadTLRMesh("SM_BunkBed_BeddingTLR");
                else if (f.gameObject.name.Contains("INTERACTIVE_BunkBed_LOD0"))
                    f.mesh = Utils.LoadTLRMesh("SM_BunkBed_FrameTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapFilingCabinet(GameObject obj)
        {
            if (obj.transform.childCount <= 1) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_FileCabinetATLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("DrawerA1"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerATLR");
                else if (f.gameObject.name.Contains("DrawerA2"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerBTLR");
                else if (f.gameObject.name.Contains("DrawerA3"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerCTLR");
                else if (f.gameObject.name.Contains("DrawerA4"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerDTLR");
                else if (f.gameObject.name.Contains("FileCabinetA"))
                    f.mesh = Utils.LoadTLRMesh("SM_FileCabinetTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapFilingCabinetBroken(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_FileCabinetATLR_D");
            var mesh = Utils.LoadTLRMesh("SM_FileCabinetTLR");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
                f.mesh = mesh;
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapFilingCabinetDrawer(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_FileCabinetATLR_D");
            var mesh = Utils.LoadTLRMesh("SM_MetalDrawerATLR");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
                f.mesh = mesh;
            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapFilingCabinetFull(GameObject obj)
        {
            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_FileCabinetATLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("MetalFileCabinetDrawerA1"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerATLR");
                else if (f.gameObject.name.Contains("MetalFileCabinetDrawerA2"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerBTLR");
                else if (f.gameObject.name.Contains("MetalFileCabinetDrawerA3"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerCTLR");
                else if (f.gameObject.name.Contains("MetalFileCabinetDrawerA4"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDrawerDTLR");
                else if (f.gameObject.name.Contains("MetalFileCabinet_LOD0"))
                    f.mesh = Utils.LoadTLRMesh("SM_FileCabinetTLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }

        private static void SwapGlassCup(GameObject obj)
        {
            var filter = obj.GetComponentInChildren<MeshFilter>();
            if (filter == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDGlassMatWithTexture("T_CupA_GlassTLR_D");
            var renderer = obj.GetComponentInChildren<MeshRenderer>();

            if (renderer != null) renderer.material = mat;
            filter.mesh = Utils.LoadTLRMesh("SM_GlassATLR");
        }

        private static void SwapSimpleDish(GameObject obj, string meshName)
        {
            var filter = obj.GetComponentInChildren<MeshFilter>();
            if (filter == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_DishesTLR_D");
            var renderer = obj.GetComponentInChildren<MeshRenderer>();

            if (renderer != null) renderer.material = mat;
            filter.mesh = Utils.LoadTLRMesh(meshName);
        }

        private static void SwapPillow(GameObject obj)
        {
            var filter = obj.GetComponent<MeshFilter>();
            if (filter == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_PillowCaseTLR_D");
            var renderer = obj.GetComponent<MeshRenderer>();

            if (renderer != null) renderer.material = mat;
            filter.mesh = Utils.LoadTLRMesh("SM_PillowTLROffset");
        }

        private static void SwapCurtain(GameObject obj, string meshName)
        {
            var filter = obj.GetComponentInChildren<MeshFilter>();
            if (filter == null) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_CurtainsATLR_D");

            filter.mesh = Utils.LoadTLRMesh(meshName);
            var renderer = obj.GetComponentInChildren<MeshRenderer>();
            if (renderer != null) renderer.material = mat;
        }

        private static void SwapMetalDesk(GameObject obj)
        {
            if (obj.transform.childCount == 0) return;

            var firstChild = obj.transform.GetChild(0);
            if (!firstChild.name.Contains("CONTAINER_MetalDesk")) return;

            Utils.LogObjSwap(obj.name);

            var mat = Utils.MakeTLDMatWithTexture("T_MetalDeskTLR_D");

            foreach (var f in obj.GetComponentsInChildren<MeshFilter>())
            {
                if (f.gameObject.name.Contains("CONTAINER_MetalDesk"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDeskTLR");
                else if (f.gameObject.name.Contains("OBJ_MetalDeskDrawer1"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDeskDrawer1TLR");
                else if (f.gameObject.name.Contains("OBJ_MetalDeskDrawer2"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDeskDrawer2TLR");
                else if (f.gameObject.name.Contains("OBJ_MetalDeskDrawer3"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDeskDrawer3TLR");
                else if (f.gameObject.name.Contains("OBJ_MetalDeskDrawer4"))
                    f.mesh = Utils.LoadTLRMesh("SM_MetalDeskDrawer4TLR");
            }

            foreach (var r in obj.GetComponentsInChildren<MeshRenderer>())
                r.material = mat;
        }
    }
}

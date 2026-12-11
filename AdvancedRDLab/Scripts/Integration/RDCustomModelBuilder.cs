#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Builds cohesive, HDRP-safe procedural 3D prefabs for all 5 specialized R&D Laboratory equipment items
    /// (Automated Prototype Line, Quality Scanner, Material Analyzer, 3D Printer, Testing Station) plus R&D
    /// lab furniture. Uses Big Ambitions' native HDRP/Lit shader with explicit white albedo maps, capped
    /// indoor metallic values, opaque-decal render queue (2225), and clean emissive accents so models never
    /// render pitch-black under any indoor lighting or floor surface.
    /// </summary>
    public static class RDCustomModelBuilder
    {
        private const string HdrpLitShaderName = "HDRP/Lit";
        private const int HdrpOpaqueDecalQueue = 2225;

        private readonly struct MatSpec : IEquatable<MatSpec>
        {
            public readonly Color32 Color;
            public readonly byte MetallicByte;
            public readonly byte SmoothnessByte;
            public readonly byte EmissiveByte;

            public MatSpec(Color c, float metallic, float smoothness, float emissive = 0f)
            {
                Color = c;
                MetallicByte = (byte)Mathf.Clamp(Mathf.RoundToInt(metallic * 255f), 0, 255);
                SmoothnessByte = (byte)Mathf.Clamp(Mathf.RoundToInt(smoothness * 255f), 0, 255);
                EmissiveByte = (byte)Mathf.Clamp(Mathf.RoundToInt(emissive * 50f), 0, 255);
            }

            public bool Equals(MatSpec other) =>
                Color.r == other.Color.r && Color.g == other.Color.g &&
                Color.b == other.Color.b && Color.a == other.Color.a &&
                MetallicByte == other.MetallicByte &&
                SmoothnessByte == other.SmoothnessByte &&
                EmissiveByte == other.EmissiveByte;

            public override bool Equals(object? obj) => obj is MatSpec other && Equals(other);
            public override int GetHashCode() =>
                (Color.r << 24) ^ (Color.g << 16) ^ (Color.b << 8) ^
                MetallicByte ^ (SmoothnessByte << 4) ^ EmissiveByte;
        }

        // Unified R&D Laboratory Material Palette (shared across all 5 remodeled R&D machines)
        private static readonly MatSpec MatLabWhite    = new(new Color(0.90f, 0.92f, 0.95f), 0.08f, 0.55f);
        private static readonly MatSpec MatLabGrey     = new(new Color(0.71f, 0.76f, 0.81f), 0.16f, 0.50f);
        private static readonly MatSpec MatDarkSlate   = new(new Color(0.22f, 0.26f, 0.31f), 0.28f, 0.46f);
        private static readonly MatSpec MatSteel       = new(new Color(0.80f, 0.83f, 0.86f), 0.42f, 0.72f);
        private static readonly MatSpec MatBeltRubber  = new(new Color(0.16f, 0.19f, 0.22f), 0.02f, 0.26f);
        private static readonly MatSpec MatAccentBlue  = new(new Color(0.12f, 0.53f, 0.90f), 0.15f, 0.60f);
        private static readonly MatSpec MatAccentOrange= new(new Color(0.95f, 0.49f, 0.09f), 0.15f, 0.58f);
        private static readonly MatSpec MatScreenDark  = new(new Color(0.09f, 0.13f, 0.18f), 0.10f, 0.84f);
        private static readonly MatSpec MatGlassFrame  = new(new Color(0.62f, 0.82f, 0.92f), 0.12f, 0.88f);
        private static readonly MatSpec MatMatGreen    = new(new Color(0.14f, 0.44f, 0.36f), 0.02f, 0.34f);

        // Emissive status / display / optical accents
        private static readonly MatSpec MatGlowCyan    = new(new Color(0.15f, 0.85f, 1.00f), 0.05f, 0.90f, 1.6f);
        private static readonly MatSpec MatGlowGreen   = new(new Color(0.18f, 0.92f, 0.52f), 0.05f, 0.90f, 1.8f);
        private static readonly MatSpec MatGlowAmber   = new(new Color(1.00f, 0.72f, 0.18f), 0.05f, 0.88f, 1.4f);

        // Additional furniture materials (for existing desks/workbenches)
        private static readonly MatSpec MatWoodWarm    = new(new Color(0.76f, 0.64f, 0.46f), 0.00f, 0.36f);
        private static readonly MatSpec MatBlueprint   = new(new Color(0.12f, 0.38f, 0.74f), 0.00f, 0.38f);
        private static readonly MatSpec MatClayWarm    = new(new Color(0.88f, 0.76f, 0.62f), 0.00f, 0.35f);

        private static GameObject? _inactivePrefabHolder;
        private static readonly Dictionary<(int BaseMatId, MatSpec Spec), Material> MaterialCache = new();
        private static readonly List<Mesh> CombinedMeshes = new();
        private static readonly HashSet<string> ProtectedAnimatedNames = new(StringComparer.Ordinal)
        {
            "PrintHead",
            "Chamber",
            "LaserBar",
            "Arm1",
            "Arm2",
            "PrototypeCore",
            "ProbeArm",
            "PrototypeTurntable",
            "SampleVial1"
        };
        private static bool _loggedShaderInfo;

        private static Transform GetPrefabHolder()
        {
            if (_inactivePrefabHolder == null)
            {
                _inactivePrefabHolder = new GameObject("ARDL_HiddenPrefabHolder");
                _inactivePrefabHolder.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(_inactivePrefabHolder);
            }
            return _inactivePrefabHolder.transform;
        }

        public static void CleanupAll()
        {
            if (_inactivePrefabHolder != null)
            {
                UnityEngine.Object.Destroy(_inactivePrefabHolder);
                _inactivePrefabHolder = null;
            }

            foreach (var mat in MaterialCache.Values)
            {
                if (mat != null)
                    UnityEngine.Object.Destroy(mat);
            }
            MaterialCache.Clear();

            for (int i = 0; i < CombinedMeshes.Count; i++)
            {
                if (CombinedMeshes[i] != null)
                    UnityEngine.Object.Destroy(CombinedMeshes[i]);
            }
            CombinedMeshes.Clear();
            _loggedShaderInfo = false;
        }

        public static GameObject CreateCustomMachinePrefab(string equipmentId, GameObject templatePrefab)
        {
            var holder = GetPrefabHolder();
            string prefabName = "ARDL_Prefab_" + equipmentId;
            var existing = holder.Find(prefabName);
            if (existing != null)
                return existing.gameObject;

            // Instantiate under inactive holder so root.activeSelf remains TRUE when the game later Instantiates it
            var root = UnityEngine.Object.Instantiate(templatePrefab, holder, false);
            root.name = prefabName;
            root.SetActive(true);

            Material? baseMat = null;
            var existingRenderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in existingRenderers)
            {
                if (r != null && r.sharedMaterial != null && baseMat == null)
                    baseMat = r.sharedMaterial;

                if (r != null)
                    r.enabled = false;
            }

            var visualRoot = new GameObject("ARDL_Visual_" + equipmentId);
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

            switch (equipmentId)
            {
                case "automated_prototype_line":
                    BuildPrototypeLine(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(1.86f, 1.70f, 0.90f));
                    break;
                case "quality_scanner":
                    BuildQualityScanner(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(1.10f, 1.70f, 0.86f));
                    break;
                case "material_analyzer":
                    BuildMaterialAnalyzer(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.72f, 0f), new Vector3(1.20f, 1.44f, 0.82f));
                    break;
                case "printer_3d":
                    Build3DPrinter(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.80f, 0f), new Vector3(0.98f, 1.60f, 0.88f));
                    break;
                case "testing_station":
                    BuildTestingStation(visualRoot.transform, baseMat);
                    break;
                case "rd_desk":
                    BuildResearchDesk(visualRoot.transform, baseMat);
                    break;
                case "basic_workbench":
                    BuildPrototypeWorkbench(visualRoot.transform, baseMat);
                    break;
                case "rd_worktable":
                    BuildDraftingWorktable(visualRoot.transform, baseMat);
                    break;
                case "rd_storage":
                    BuildSampleCabinet(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.90f, 0f), new Vector3(1.10f, 1.80f, 0.58f));
                    break;
            }

            CombineStaticMeshesByMaterial(visualRoot.transform);
            return root;
        }

        private static void CombineStaticMeshesByMaterial(Transform visualRoot)
        {
            try
            {
                var filters = visualRoot.GetComponentsInChildren<MeshFilter>(true);
                if (filters == null || filters.Length <= 2)
                    return;

                var byMaterial = new Dictionary<Material, List<(MeshFilter Filter, MeshRenderer Renderer)>>();
                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable)
                        continue;

                    if (IsInsideAnimatedSubtree(mf.transform, visualRoot))
                        continue;

                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || !mr.enabled || mr.sharedMaterial == null)
                        continue;

                    if (!byMaterial.TryGetValue(mr.sharedMaterial, out var list))
                    {
                        list = new List<(MeshFilter, MeshRenderer)>();
                        byMaterial[mr.sharedMaterial] = list;
                    }
                    list.Add((mf, mr));
                }

                Matrix4x4 rootWorldToLocal = visualRoot.worldToLocalMatrix;
                int batchIdx = 0;

                foreach (var kv in byMaterial)
                {
                    var list = kv.Value;
                    if (list.Count < 2)
                        continue;

                    var combines = new CombineInstance[list.Count];
                    int totalVerts = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var mf = list[i].Filter;
                        combines[i] = new CombineInstance
                        {
                            mesh = mf.sharedMesh,
                            transform = rootWorldToLocal * mf.transform.localToWorldMatrix
                        };
                        totalVerts += mf.sharedMesh.vertexCount;
                    }

                    var combinedMesh = new Mesh
                    {
                        name = $"{visualRoot.name}_Batch_{batchIdx++}",
                        indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
                    };
                    combinedMesh.CombineMeshes(combines, mergeSubMeshes: true, useMatrices: true);
                    combinedMesh.RecalculateBounds();
                    combinedMesh.UploadMeshData(markNoLongerReadable: true);
                    CombinedMeshes.Add(combinedMesh);

                    var batchGo = new GameObject(combinedMesh.name);
                    batchGo.transform.SetParent(visualRoot, false);
                    batchGo.transform.localPosition = Vector3.zero;
                    batchGo.transform.localRotation = Quaternion.identity;
                    batchGo.transform.localScale = Vector3.one;

                    var newMf = batchGo.AddComponent<MeshFilter>();
                    newMf.sharedMesh = combinedMesh;
                    var newMr = batchGo.AddComponent<MeshRenderer>();
                    newMr.sharedMaterial = kv.Key;

                    for (int i = 0; i < list.Count; i++)
                    {
                        var go = list[i].Filter.gameObject;
                        UnityEngine.Object.DestroyImmediate(list[i].Renderer);
                        UnityEngine.Object.DestroyImmediate(list[i].Filter);
                        if (go != null && go.transform != visualRoot && go.transform.childCount == 0 && go.GetComponents<Component>().Length <= 1)
                            UnityEngine.Object.DestroyImmediate(go);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[AdvancedRDLab] CombineStaticMeshesByMaterial skipped: " + ex.Message);
            }
        }

        private static bool IsInsideAnimatedSubtree(Transform t, Transform root)
        {
            var cur = t;
            while (cur != null && cur != root)
            {
                if (ProtectedAnimatedNames.Contains(cur.name))
                    return true;
                cur = cur.parent;
            }
            return false;
        }

        // =========================================================================
        // 1) RnD_PrototypeLine — สายผลิตต้นแบบอัตโนมัติ (1.86 x 1.70 x 0.90 m)
        // =========================================================================
        private static void BuildPrototypeLine(Transform parent, Material? baseMat)
        {
            var model = CreateSubGroup(parent, "RnD_PrototypeLine");

            // 4 Rubber leveling feet + steel corner support legs
            float[] legXs = { -0.82f, 0.82f };
            float[] legZs = { -0.34f, 0.34f };
            int idx = 0;
            foreach (float lx in legXs)
            {
                foreach (float lz in legZs)
                {
                    AddBox(model, $"Foot_{idx}", new Vector3(lx, 0.025f, lz), new Vector3(0.11f, 0.05f, 0.11f), MatBeltRubber, baseMat);
                    idx++;
                }
            }

            // Main enclosed conveyor cabinet base (raised slightly off floor for shadow read)
            AddBox(model, "BaseChassis", new Vector3(0f, 0.43f, 0f), new Vector3(1.76f, 0.76f, 0.78f), MatLabWhite, baseMat);
            AddBox(model, "BaseTrimStripeF", new Vector3(0f, 0.68f, 0.395f), new Vector3(1.74f, 0.07f, 0.02f), MatAccentBlue, baseMat);
            AddBox(model, "BaseTrimStripeB", new Vector3(0f, 0.68f, -0.395f), new Vector3(1.74f, 0.07f, 0.02f), MatAccentBlue, baseMat);
            AddBox(model, "ServiceDoorL", new Vector3(-0.48f, 0.38f, 0.395f), new Vector3(0.56f, 0.44f, 0.018f), MatLabGrey, baseMat);
            AddBox(model, "ServiceDoorR", new Vector3(0.48f, 0.38f, 0.395f), new Vector3(0.56f, 0.44f, 0.018f), MatLabGrey, baseMat);

            // Conveyor bed, matte rubber belt, stainless guide rails & 7 visible rollers
            AddBox(model, "ConveyorDeck", new Vector3(0f, 0.835f, 0f), new Vector3(1.82f, 0.05f, 0.74f), MatDarkSlate, baseMat);
            AddBox(model, "ConveyorBelt", new Vector3(0f, 0.875f, 0f), new Vector3(1.68f, 0.03f, 0.56f), MatBeltRubber, baseMat);
            AddBox(model, "GuideRailF", new Vector3(0f, 0.905f, 0.31f), new Vector3(1.80f, 0.07f, 0.045f), MatSteel, baseMat);
            AddBox(model, "GuideRailB", new Vector3(0f, 0.905f, -0.31f), new Vector3(1.80f, 0.07f, 0.045f), MatSteel, baseMat);

            for (int r = 0; r < 7; r++)
            {
                float rx = -0.75f + r * 0.25f;
                var roller = AddCylinder(model, $"BeltRoller_{r}", new Vector3(rx, 0.878f, 0f), new Vector3(0.042f, 0.27f, 0.042f), MatSteel, baseMat);
                roller.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Intake tray (left -X) and Output prototype collection tray (right +X) with workpieces
            AddBox(model, "IntakeTray", new Vector3(-0.76f, 0.91f, 0f), new Vector3(0.24f, 0.04f, 0.44f), MatLabGrey, baseMat);
            AddBox(model, "RawBlank", new Vector3(-0.76f, 0.965f, 0f), new Vector3(0.14f, 0.07f, 0.16f), MatLabWhite, baseMat);
            AddBox(model, "OutputTray", new Vector3(0.76f, 0.91f, 0f), new Vector3(0.24f, 0.04f, 0.44f), MatAccentBlue, baseMat);
            AddBox(model, "FinishedPrototype", new Vector3(0.76f, 0.975f, 0f), new Vector3(0.15f, 0.09f, 0.18f), MatAccentOrange, baseMat);
            AddBox(model, "CenterWorkpiece", new Vector3(0f, 0.935f, 0f), new Vector3(0.18f, 0.09f, 0.20f), MatLabWhite, baseMat);
            AddBox(model, "CenterWorkpieceCore", new Vector3(0f, 0.985f, 0f), new Vector3(0.10f, 0.03f, 0.10f), MatGlowCyan, baseMat);

            // Rear robotic arm mounting pedestals
            AddBox(model, "RearColumnL", new Vector3(-0.44f, 1.06f, -0.34f), new Vector3(0.18f, 0.36f, 0.16f), MatDarkSlate, baseMat);
            AddBox(model, "RearColumnR", new Vector3(0.44f, 1.06f, -0.34f), new Vector3(0.18f, 0.36f, 0.16f), MatDarkSlate, baseMat);

            // Articulated Robotic Arm 1 (Left — animated as parent.Find("Arm1")!)
            BuildRoboticArmAssembly(parent, "Arm1", new Vector3(-0.44f, 1.24f, -0.34f), baseMat);

            // Articulated Robotic Arm 2 (Right — animated as parent.Find("Arm2")!)
            BuildRoboticArmAssembly(parent, "Arm2", new Vector3(0.44f, 1.24f, -0.34f), baseMat);

            // Front HMI Control Panel (+Z) & 3-color status light tower
            AddBox(model, "ControlMount", new Vector3(0f, 0.62f, 0.42f), new Vector3(0.48f, 0.30f, 0.09f), MatDarkSlate, baseMat);
            AddBox(model, "ControlBezel", new Vector3(0f, 0.64f, 0.468f), new Vector3(0.40f, 0.20f, 0.015f), MatScreenDark, baseMat);
            AddBox(model, "ControlScreen_Emissive", new Vector3(0f, 0.64f, 0.478f), new Vector3(0.34f, 0.15f, 0.01f), MatGlowCyan, baseMat);
            AddBox(model, "BtnStart_Emissive", new Vector3(-0.14f, 0.52f, 0.472f), new Vector3(0.05f, 0.04f, 0.02f), MatGlowGreen, baseMat);
            AddBox(model, "BtnStop", new Vector3(0.14f, 0.52f, 0.472f), new Vector3(0.05f, 0.04f, 0.02f), MatAccentOrange, baseMat);

            AddStatusTower(model, "StatusTower", new Vector3(0.84f, 0.90f, -0.34f), baseMat);
        }

        private static void BuildRoboticArmAssembly(Transform parent, string armName, Vector3 basePos, Material? baseMat)
        {
            var arm = CreateSubGroup(parent, armName);
            arm.localPosition = basePos;

            // Rotary turret & shoulder joint
            AddCylinder(arm, "TurretBase", new Vector3(0f, 0.04f, 0f), new Vector3(0.15f, 0.04f, 0.15f), MatAccentBlue, baseMat);
            var shoulderJoint = AddCylinder(arm, "ShoulderJoint", new Vector3(0f, 0.12f, 0.02f), new Vector3(0.12f, 0.08f, 0.12f), MatAccentOrange, baseMat);
            shoulderJoint.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Lower arm boom rising up and forward over belt
            var lowerBoom = AddBox(arm, "LowerBoom", new Vector3(0f, 0.25f, 0.11f), new Vector3(0.09f, 0.30f, 0.09f), MatLabWhite, baseMat);
            lowerBoom.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);

            // Elbow joint
            var elbow = AddCylinder(arm, "ElbowJoint", new Vector3(0f, 0.37f, 0.20f), new Vector3(0.10f, 0.07f, 0.10f), MatAccentOrange, baseMat);
            elbow.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Forearm reaching over belt center (+Z)
            var forearm = AddBox(arm, "Forearm", new Vector3(0f, 0.32f, 0.31f), new Vector3(0.075f, 0.075f, 0.24f), MatSteel, baseMat);
            forearm.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);

            // Vertical wrist & precision dual-jaw tool head
            AddCylinder(arm, "WristCylinder", new Vector3(0f, 0.21f, 0.36f), new Vector3(0.065f, 0.08f, 0.065f), MatDarkSlate, baseMat);
            AddBox(arm, "ToolHead", new Vector3(0f, 0.11f, 0.36f), new Vector3(0.12f, 0.06f, 0.10f), MatAccentBlue, baseMat);
            AddBox(arm, "GripperL", new Vector3(-0.045f, 0.04f, 0.36f), new Vector3(0.022f, 0.09f, 0.04f), MatSteel, baseMat);
            AddBox(arm, "GripperR", new Vector3(0.045f, 0.04f, 0.36f), new Vector3(0.022f, 0.09f, 0.04f), MatSteel, baseMat);
            AddBox(arm, "ToolLed_Emissive", new Vector3(0f, 0.11f, 0.415f), new Vector3(0.05f, 0.025f, 0.015f), MatGlowCyan, baseMat);
        }

        // =========================================================================
        // 2) RnD_QualityScanner — เครื่องสแกนคุณภาพ (1.10 x 1.70 x 0.86 m)
        // =========================================================================
        private static void BuildQualityScanner(Transform parent, Material? baseMat)
        {
            var model = CreateSubGroup(parent, "RnD_QualityScanner");

            // Pedestal base with recessed toe-kick & blue R&D trim
            AddBox(model, "ToeKick", new Vector3(0f, 0.05f, 0f), new Vector3(0.96f, 0.10f, 0.72f), MatDarkSlate, baseMat);
            AddBox(model, "PedestalBody", new Vector3(0f, 0.48f, 0f), new Vector3(1.04f, 0.78f, 0.78f), MatLabWhite, baseMat);
            AddBox(model, "AccentStripeF", new Vector3(0f, 0.76f, 0.395f), new Vector3(1.02f, 0.07f, 0.018f), MatAccentBlue, baseMat);
            AddBox(model, "AccentStripeB", new Vector3(0f, 0.76f, -0.395f), new Vector3(1.02f, 0.07f, 0.018f), MatAccentBlue, baseMat);
            AddBox(model, "SidePanelL", new Vector3(-0.525f, 0.44f, 0f), new Vector3(0.018f, 0.48f, 0.56f), MatLabGrey, baseMat);
            AddBox(model, "SidePanelR", new Vector3(0.525f, 0.44f, 0f), new Vector3(0.018f, 0.48f, 0.56f), MatLabGrey, baseMat);

            // Open pass-through inspection stage & guide rails
            AddBox(model, "ScanBed", new Vector3(0f, 0.90f, 0f), new Vector3(0.94f, 0.06f, 0.68f), MatBeltRubber, baseMat);
            AddBox(model, "StageRailF", new Vector3(0f, 0.94f, 0.31f), new Vector3(0.96f, 0.04f, 0.05f), MatSteel, baseMat);
            AddBox(model, "StageRailB", new Vector3(0f, 0.94f, -0.31f), new Vector3(0.96f, 0.04f, 0.05f), MatSteel, baseMat);
            AddBox(model, "CalibGridLine1", new Vector3(0f, 0.933f, 0f), new Vector3(0.84f, 0.008f, 0.02f), MatAccentBlue, baseMat);
            AddBox(model, "CalibGridLine2", new Vector3(0f, 0.933f, 0f), new Vector3(0.02f, 0.008f, 0.54f), MatAccentBlue, baseMat);

            // Centered specimen pallet & prototype under scan
            AddBox(model, "SpecimenTray", new Vector3(0f, 0.955f, 0f), new Vector3(0.32f, 0.04f, 0.28f), MatLabGrey, baseMat);
            AddBox(model, "ScanSample", new Vector3(0f, 1.035f, 0f), new Vector3(0.18f, 0.12f, 0.16f), MatLabWhite, baseMat);
            AddBox(model, "ScanSampleCap", new Vector3(0f, 1.105f, 0f), new Vector3(0.10f, 0.03f, 0.10f), MatAccentOrange, baseMat);

            // Wide optical gantry arch straddling the bed (clear pass-through tunnel)
            AddBox(model, "ArchLegL", new Vector3(-0.44f, 1.29f, 0f), new Vector3(0.14f, 0.74f, 0.30f), MatLabWhite, baseMat);
            AddBox(model, "ArchLegR", new Vector3(0.44f, 1.29f, 0f), new Vector3(0.14f, 0.74f, 0.30f), MatLabWhite, baseMat);
            AddBox(model, "ArchTrimL", new Vector3(-0.515f, 1.29f, 0f), new Vector3(0.025f, 0.68f, 0.22f), MatAccentBlue, baseMat);
            AddBox(model, "ArchTrimR", new Vector3(0.515f, 1.29f, 0f), new Vector3(0.025f, 0.68f, 0.22f), MatAccentBlue, baseMat);
            AddBox(model, "ArchBridge", new Vector3(0f, 1.64f, 0f), new Vector3(1.04f, 0.15f, 0.34f), MatLabWhite, baseMat);
            AddBox(model, "ArchCapTop", new Vector3(0f, 1.725f, 0f), new Vector3(0.96f, 0.035f, 0.24f), MatAccentBlue, baseMat);

            // Slide rails under arch for optical head
            AddBox(model, "ScanRailL", new Vector3(-0.34f, 1.54f, 0f), new Vector3(0.03f, 0.03f, 0.56f), MatSteel, baseMat);
            AddBox(model, "ScanRailR", new Vector3(0.34f, 1.54f, 0f), new Vector3(0.03f, 0.03f, 0.56f), MatSteel, baseMat);

            // Animated Optical Laser Scanner Bar (parent.Find("LaserBar")!)
            var laserGroup = CreateSubGroup(parent, "LaserBar");
            laserGroup.localPosition = new Vector3(0f, 1.52f, 0f);
            AddBox(laserGroup, "OpticalHeadBody", Vector3.zero, new Vector3(0.64f, 0.07f, 0.12f), MatDarkSlate, baseMat);
            AddCylinder(laserGroup, "LensRingL", new Vector3(-0.18f, -0.04f, 0f), new Vector3(0.07f, 0.025f, 0.07f), MatSteel, baseMat);
            AddCylinder(laserGroup, "LensRingC", new Vector3(0f, -0.045f, 0f), new Vector3(0.09f, 0.03f, 0.09f), MatSteel, baseMat);
            AddCylinder(laserGroup, "LensRingR", new Vector3(0.18f, -0.04f, 0f), new Vector3(0.07f, 0.025f, 0.07f), MatSteel, baseMat);
            AddBox(laserGroup, "LaserEmitterStrip_Emissive", new Vector3(0f, -0.06f, 0f), new Vector3(0.56f, 0.022f, 0.045f), MatGlowGreen, baseMat);
            AddBox(laserGroup, "LaserBeamGuide_Emissive", new Vector3(0f, -0.26f, 0f), new Vector3(0.52f, 0.012f, 0.015f), MatGlowCyan, baseMat);

            // Front angled readout console (+Z)
            var console = CreateSubGroup(model, "FrontConsole");
            console.localPosition = new Vector3(0f, 0.62f, 0.42f);
            AddBox(console, "ConsoleHousing", Vector3.zero, new Vector3(0.46f, 0.24f, 0.10f), MatDarkSlate, baseMat);
            AddBox(console, "ConsoleDisplay_Emissive", new Vector3(-0.04f, 0.02f, 0.056f), new Vector3(0.28f, 0.14f, 0.012f), MatGlowCyan, baseMat);
            AddBox(console, "PassLed_Emissive", new Vector3(0.16f, 0.05f, 0.056f), new Vector3(0.045f, 0.045f, 0.015f), MatGlowGreen, baseMat);
            AddBox(console, "ScanBtn", new Vector3(0.16f, -0.04f, 0.056f), new Vector3(0.045f, 0.045f, 0.018f), MatAccentOrange, baseMat);

            AddStatusTower(model, "StatusTower", new Vector3(0.42f, 1.74f, -0.08f), baseMat);
        }

        // =========================================================================
        // 3) RnD_MaterialAnalyzer — เครื่องวิเคราะห์วัสดุ (1.20 x 1.44 x 0.82 m)
        // =========================================================================
        private static void BuildMaterialAnalyzer(Transform parent, Material? baseMat)
        {
            var model = CreateSubGroup(parent, "RnD_MaterialAnalyzer");

            // Lab bench base with leveling feet, drawer & blue trim
            AddBox(model, "ToeKick", new Vector3(0f, 0.05f, 0f), new Vector3(1.08f, 0.10f, 0.68f), MatDarkSlate, baseMat);
            AddBox(model, "BenchBase", new Vector3(0f, 0.47f, 0f), new Vector3(1.16f, 0.76f, 0.76f), MatLabWhite, baseMat);
            AddBox(model, "BenchTop", new Vector3(0f, 0.875f, 0f), new Vector3(1.20f, 0.055f, 0.80f), MatLabGrey, baseMat);
            AddBox(model, "FrontStripe", new Vector3(0f, 0.78f, 0.385f), new Vector3(1.14f, 0.06f, 0.018f), MatAccentBlue, baseMat);
            AddBox(model, "DrawerL", new Vector3(-0.28f, 0.44f, 0.385f), new Vector3(0.48f, 0.42f, 0.018f), MatLabGrey, baseMat);
            AddBox(model, "DrawerR", new Vector3(0.28f, 0.44f, 0.385f), new Vector3(0.48f, 0.42f, 0.018f), MatLabGrey, baseMat);
            AddBox(model, "HandleL", new Vector3(-0.28f, 0.56f, 0.402f), new Vector3(0.14f, 0.025f, 0.025f), MatSteel, baseMat);
            AddBox(model, "HandleR", new Vector3(0.28f, 0.56f, 0.402f), new Vector3(0.14f, 0.025f, 0.025f), MatSteel, baseMat);

            // Cylindrical Sample / Centrifuge Chamber on RIGHT (+X, matching screenshot silhouette)
            AddBox(model, "ChamberPlinth", new Vector3(0.24f, 0.94f, -0.02f), new Vector3(0.52f, 0.08f, 0.52f), MatDarkSlate, baseMat);
            AddCylinder(model, "ChamberOuterShell", new Vector3(0.24f, 1.15f, -0.02f), new Vector3(0.46f, 0.18f, 0.46f), MatLabWhite, baseMat);
            AddCylinder(model, "ChamberBlueCollar", new Vector3(0.24f, 1.03f, -0.02f), new Vector3(0.48f, 0.04f, 0.48f), MatAccentBlue, baseMat);
            AddCylinder(model, "ChamberSteelRim", new Vector3(0.24f, 1.33f, -0.02f), new Vector3(0.47f, 0.025f, 0.47f), MatSteel, baseMat);
            AddBox(model, "LidHinge", new Vector3(0.24f, 1.34f, -0.25f), new Vector3(0.14f, 0.06f, 0.07f), MatDarkSlate, baseMat);
            AddBox(model, "LidLatch", new Vector3(0.24f, 1.33f, 0.22f), new Vector3(0.10f, 0.05f, 0.06f), MatAccentOrange, baseMat);

            // Rotating internal rotor & glowing viewport lid (animated as parent.Find("Chamber")!)
            var chamberRotor = CreateSubGroup(parent, "Chamber");
            chamberRotor.localPosition = new Vector3(0.24f, 1.36f, -0.02f);
            AddCylinder(chamberRotor, "ViewportGlass", Vector3.zero, new Vector3(0.32f, 0.02f, 0.32f), MatScreenDark, baseMat);
            AddBox(chamberRotor, "RotorBar1_Emissive", new Vector3(0f, 0.018f, 0f), new Vector3(0.24f, 0.015f, 0.045f), MatGlowCyan, baseMat);
            AddBox(chamberRotor, "RotorBar2_Emissive", new Vector3(0f, 0.018f, 0f), new Vector3(0.045f, 0.015f, 0.24f), MatGlowCyan, baseMat);
            AddCylinder(chamberRotor, "RotorHub", new Vector3(0f, 0.03f, 0f), new Vector3(0.09f, 0.025f, 0.09f), MatAccentOrange, baseMat);

            // Control & Spectral Readout Unit on LEFT (-X)
            AddBox(model, "ReadoutBody", new Vector3(-0.34f, 1.09f, -0.04f), new Vector3(0.38f, 0.38f, 0.40f), MatLabWhite, baseMat);
            AddBox(model, "ReadoutTopCap", new Vector3(-0.34f, 1.29f, -0.04f), new Vector3(0.40f, 0.035f, 0.42f), MatAccentBlue, baseMat);
            AddBox(model, "ReadoutBezel", new Vector3(-0.34f, 1.15f, 0.165f), new Vector3(0.32f, 0.19f, 0.018f), MatScreenDark, baseMat);
            AddBox(model, "ReadoutScreen_Emissive", new Vector3(-0.34f, 1.15f, 0.176f), new Vector3(0.27f, 0.14f, 0.01f), MatGlowCyan, baseMat);
            // Buttons & rotary knobs below screen
            AddCylinder(model, "Knob1", new Vector3(-0.44f, 0.99f, 0.175f), new Vector3(0.04f, 0.02f, 0.04f), MatSteel, baseMat);
            AddCylinder(model, "Knob2", new Vector3(-0.34f, 0.99f, 0.175f), new Vector3(0.04f, 0.02f, 0.04f), MatAccentOrange, baseMat);
            AddBox(model, "RunLed_Emissive", new Vector3(-0.24f, 0.99f, 0.172f), new Vector3(0.05f, 0.03f, 0.015f), MatGlowGreen, baseMat);

            // Sample vial rack in front-left
            AddBox(model, "VialRack", new Vector3(-0.34f, 0.93f, 0.27f), new Vector3(0.28f, 0.06f, 0.12f), MatDarkSlate, baseMat);
            AddCylinder(model, "Vial1_Emissive", new Vector3(-0.42f, 1.00f, 0.27f), new Vector3(0.045f, 0.07f, 0.045f), MatGlowCyan, baseMat);
            AddCylinder(model, "Vial2_Emissive", new Vector3(-0.34f, 1.00f, 0.27f), new Vector3(0.045f, 0.07f, 0.045f), MatGlowGreen, baseMat);
            AddCylinder(model, "Vial3_Emissive", new Vector3(-0.26f, 1.00f, 0.27f), new Vector3(0.045f, 0.07f, 0.045f), MatGlowAmber, baseMat);

            // Connecting Manifold & Steel Sample Transfer Pipes linking Chamber <-> Readout Unit
            AddBox(model, "ManifoldBlock", new Vector3(-0.07f, 1.00f, -0.06f), new Vector3(0.14f, 0.16f, 0.18f), MatDarkSlate, baseMat);
            var pipe1 = AddCylinder(model, "TransferPipeUpper", new Vector3(-0.06f, 1.15f, -0.04f), new Vector3(0.04f, 0.16f, 0.04f), MatSteel, baseMat);
            pipe1.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var pipe2 = AddCylinder(model, "TransferPipeLower", new Vector3(-0.06f, 1.06f, 0.02f), new Vector3(0.032f, 0.16f, 0.032f), MatAccentBlue, baseMat);
            pipe2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            AddStatusTower(model, "StatusTower", new Vector3(-0.48f, 1.31f, -0.18f), baseMat);
        }

        // =========================================================================
        // 4) RnD_3DPrinter — เครื่องพิมพ์ 3 มิติ (0.98 x 1.60 x 0.88 m)
        // =========================================================================
        private static void Build3DPrinter(Transform parent, Material? baseMat)
        {
            var model = CreateSubGroup(parent, "RnD_3DPrinter");

            // Lower enclosed material storage & PSU cabinet (Y = 0..0.74m)
            AddBox(model, "ToeKick", new Vector3(0f, 0.04f, 0f), new Vector3(0.84f, 0.08f, 0.74f), MatDarkSlate, baseMat);
            AddBox(model, "LowerCabinet", new Vector3(0f, 0.41f, 0f), new Vector3(0.90f, 0.66f, 0.80f), MatLabWhite, baseMat);
            AddBox(model, "CabinetDoor", new Vector3(-0.12f, 0.36f, 0.405f), new Vector3(0.52f, 0.48f, 0.018f), MatLabGrey, baseMat);
            AddBox(model, "CabinetHandle", new Vector3(0.08f, 0.40f, 0.422f), new Vector3(0.028f, 0.16f, 0.025f), MatSteel, baseMat);
            AddBox(model, "CabinetStripe", new Vector3(0f, 0.69f, 0.405f), new Vector3(0.88f, 0.055f, 0.018f), MatAccentBlue, baseMat);

            // Front-right touchscreen controller (+Z)
            AddBox(model, "TouchBezel", new Vector3(0.28f, 0.56f, 0.41f), new Vector3(0.24f, 0.16f, 0.025f), MatScreenDark, baseMat);
            AddBox(model, "TouchScreen_Emissive", new Vector3(0.28f, 0.56f, 0.425f), new Vector3(0.20f, 0.12f, 0.01f), MatGlowCyan, baseMat);

            // Open-view enclosed print chamber (4 pillars + back wall + glass window frames)
            AddBox(model, "ChamberFloor", new Vector3(0f, 0.77f, 0f), new Vector3(0.88f, 0.06f, 0.78f), MatDarkSlate, baseMat);
            AddBox(model, "ChamberBackWall", new Vector3(0f, 1.16f, -0.36f), new Vector3(0.86f, 0.74f, 0.06f), MatLabGrey, baseMat);

            // 4 Structural corner pillars with R&D blue outer accents
            AddBox(model, "PillarFL", new Vector3(-0.40f, 1.16f, 0.35f), new Vector3(0.085f, 0.74f, 0.085f), MatLabWhite, baseMat);
            AddBox(model, "PillarFR", new Vector3(0.40f, 1.16f, 0.35f), new Vector3(0.085f, 0.74f, 0.085f), MatLabWhite, baseMat);
            AddBox(model, "PillarBL", new Vector3(-0.40f, 1.16f, -0.35f), new Vector3(0.085f, 0.74f, 0.085f), MatLabWhite, baseMat);
            AddBox(model, "PillarBR", new Vector3(0.40f, 1.16f, -0.35f), new Vector3(0.085f, 0.74f, 0.085f), MatLabWhite, baseMat);
            AddBox(model, "PillarAccentFL", new Vector3(-0.445f, 1.16f, 0.35f), new Vector3(0.018f, 0.70f, 0.05f), MatAccentBlue, baseMat);
            AddBox(model, "PillarAccentFR", new Vector3(0.445f, 1.16f, 0.35f), new Vector3(0.018f, 0.70f, 0.05f), MatAccentBlue, baseMat);

            // Acrylic viewing window sill trims (open center so print bed & gantry are 100% visible!)
            AddBox(model, "FrontGlassTrimBot", new Vector3(0f, 0.82f, 0.36f), new Vector3(0.72f, 0.03f, 0.025f), MatGlassFrame, baseMat);
            AddBox(model, "FrontGlassTrimTop", new Vector3(0f, 1.50f, 0.36f), new Vector3(0.72f, 0.03f, 0.025f), MatGlassFrame, baseMat);
            AddBox(model, "DoorHandle", new Vector3(-0.32f, 1.16f, 0.385f), new Vector3(0.025f, 0.18f, 0.03f), MatSteel, baseMat);

            // Top gantry housing with open viewing skylight + internal LED bar
            AddBox(model, "TopFrameF", new Vector3(0f, 1.56f, 0.34f), new Vector3(0.90f, 0.09f, 0.12f), MatLabWhite, baseMat);
            AddBox(model, "TopFrameB", new Vector3(0f, 1.56f, -0.34f), new Vector3(0.90f, 0.09f, 0.12f), MatLabWhite, baseMat);
            AddBox(model, "TopFrameL", new Vector3(-0.39f, 1.56f, 0f), new Vector3(0.12f, 0.09f, 0.60f), MatLabWhite, baseMat);
            AddBox(model, "TopFrameR", new Vector3(0.39f, 1.56f, 0f), new Vector3(0.12f, 0.09f, 0.60f), MatLabWhite, baseMat);
            AddBox(model, "ChamberLedBar_Emissive", new Vector3(0f, 1.51f, -0.26f), new Vector3(0.68f, 0.025f, 0.035f), MatGlowCyan, baseMat);

            // Heated build plate, leveling clamps & half-printed prototype inside chamber
            AddBox(model, "BuildPlateBase", new Vector3(0f, 0.85f, 0f), new Vector3(0.56f, 0.04f, 0.52f), MatSteel, baseMat);
            AddBox(model, "BuildPlateSurface", new Vector3(0f, 0.875f, 0f), new Vector3(0.50f, 0.015f, 0.46f), MatBeltRubber, baseMat);
            AddBox(model, "PrintedObjectBase", new Vector3(0f, 0.94f, 0f), new Vector3(0.20f, 0.11f, 0.18f), MatAccentBlue, baseMat);
            AddBox(model, "PrintedObjectTop", new Vector3(0f, 1.02f, 0f), new Vector3(0.12f, 0.06f, 0.12f), MatGlowCyan, baseMat);

            // Z-axis steel leadscrews & X/Y gantry rails
            AddCylinder(model, "ZLeadScrewL", new Vector3(-0.31f, 1.16f, -0.24f), new Vector3(0.026f, 0.35f, 0.026f), MatSteel, baseMat);
            AddCylinder(model, "ZLeadScrewR", new Vector3(0.31f, 1.16f, -0.24f), new Vector3(0.026f, 0.35f, 0.026f), MatSteel, baseMat);
            AddBox(model, "GantryRailY_L", new Vector3(-0.32f, 1.41f, 0f), new Vector3(0.03f, 0.03f, 0.62f), MatSteel, baseMat);
            AddBox(model, "GantryRailY_R", new Vector3(0.32f, 1.41f, 0f), new Vector3(0.03f, 0.03f, 0.62f), MatSteel, baseMat);

            // Animated Print Head & X-carriage (parent.Find("PrintHead")!)
            var head = CreateSubGroup(parent, "PrintHead");
            head.localPosition = new Vector3(0f, 1.36f, 0f);
            AddBox(head, "XCrossBar", new Vector3(0f, 0.05f, 0f), new Vector3(0.62f, 0.032f, 0.032f), MatSteel, baseMat);
            AddBox(head, "ExtruderBody", Vector3.zero, new Vector3(0.15f, 0.14f, 0.15f), MatDarkSlate, baseMat);
            AddBox(head, "CoolingShroud", new Vector3(0f, -0.02f, 0.075f), new Vector3(0.13f, 0.10f, 0.03f), MatAccentOrange, baseMat);
            AddCylinder(head, "HotendNozzle", new Vector3(0f, -0.10f, 0f), new Vector3(0.04f, 0.045f, 0.04f), MatSteel, baseMat);
            AddBox(head, "NozzleLed_Emissive", new Vector3(0f, -0.08f, 0.05f), new Vector3(0.04f, 0.02f, 0.02f), MatGlowAmber, baseMat);

            // Side-mounted Filament Spool (+X right side)
            AddBox(model, "SpoolBracket", new Vector3(0.49f, 1.24f, -0.06f), new Vector3(0.12f, 0.05f, 0.08f), MatDarkSlate, baseMat);
            var spoolFlangeIn = AddCylinder(model, "SpoolFlangeIn", new Vector3(0.51f, 1.24f, -0.06f), new Vector3(0.28f, 0.012f, 0.28f), MatDarkSlate, baseMat);
            spoolFlangeIn.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var spoolFilament = AddCylinder(model, "FilamentCoil", new Vector3(0.545f, 1.24f, -0.06f), new Vector3(0.24f, 0.032f, 0.24f), MatAccentOrange, baseMat);
            spoolFilament.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var spoolFlangeOut = AddCylinder(model, "SpoolFlangeOut", new Vector3(0.58f, 1.24f, -0.06f), new Vector3(0.28f, 0.012f, 0.28f), MatDarkSlate, baseMat);
            spoolFlangeOut.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            AddBox(model, "FilamentFeedTube", new Vector3(0.52f, 1.44f, -0.06f), new Vector3(0.025f, 0.24f, 0.025f), MatLabWhite, baseMat);
        }

        // =========================================================================
        // 5) RnD_TestingStation — สถานีทดสอบคุณภาพ (1.50 x 1.30 x 0.78 m)
        // =========================================================================
        private static void BuildTestingStation(Transform parent, Material? baseMat)
        {
            var model = CreateSubGroup(parent, "RnD_TestingStation");

            // Complete 4-legged heavy-duty laboratory testing table (fixes flat beige vanilla desk!)
            float[] lx = { -0.68f, 0.68f };
            float[] lz = { -0.32f, 0.32f };
            int legIdx = 0;
            foreach (float x in lx)
            {
                foreach (float z in lz)
                {
                    AddBox(model, $"TableFoot_{legIdx}", new Vector3(x, 0.02f, z), new Vector3(0.09f, 0.04f, 0.09f), MatBeltRubber, baseMat);
                    AddBox(model, $"TableLeg_{legIdx}", new Vector3(x, 0.38f, z), new Vector3(0.06f, 0.70f, 0.06f), MatSteel, baseMat);
                    legIdx++;
                }
            }

            // Structural crossbars & lower equipment shelf
            AddBox(model, "CrossbarL", new Vector3(-0.68f, 0.20f, 0f), new Vector3(0.045f, 0.045f, 0.64f), MatDarkSlate, baseMat);
            AddBox(model, "CrossbarR", new Vector3(0.68f, 0.20f, 0f), new Vector3(0.045f, 0.045f, 0.64f), MatDarkSlate, baseMat);
            AddBox(model, "CrossbarBack", new Vector3(0f, 0.20f, -0.32f), new Vector3(1.36f, 0.045f, 0.045f), MatDarkSlate, baseMat);
            AddBox(model, "LowerShelf", new Vector3(0f, 0.22f, -0.04f), new Vector3(1.30f, 0.035f, 0.52f), MatLabGrey, baseMat);
            AddBox(model, "PowerSupplyUnit", new Vector3(-0.42f, 0.33f, -0.04f), new Vector3(0.32f, 0.18f, 0.28f), MatDarkSlate, baseMat);
            AddBox(model, "PsuLed_Emissive", new Vector3(-0.34f, 0.36f, 0.105f), new Vector3(0.05f, 0.025f, 0.01f), MatGlowGreen, baseMat);

            // Thick chemical-resistant lab tabletop (Y = 0.75m, matches deskTemplate height)
            AddBox(model, "TableTop", new Vector3(0f, 0.745f, 0f), new Vector3(1.48f, 0.07f, 0.76f), MatLabWhite, baseMat);
            AddBox(model, "TableFrontTrim", new Vector3(0f, 0.745f, 0.385f), new Vector3(1.48f, 0.07f, 0.018f), MatAccentBlue, baseMat);
            AddBox(model, "BackRiserRail", new Vector3(0f, 0.84f, -0.35f), new Vector3(1.44f, 0.12f, 0.045f), MatDarkSlate, baseMat);

            // Center: Anti-static testing mat & specimen tray with test unit
            AddBox(model, "AntiStaticMat", new Vector3(-0.04f, 0.788f, 0.05f), new Vector3(0.62f, 0.015f, 0.46f), MatMatGreen, baseMat);
            AddBox(model, "SpecimenTray", new Vector3(-0.04f, 0.81f, 0.04f), new Vector3(0.30f, 0.03f, 0.24f), MatLabGrey, baseMat);
            AddBox(model, "TestDevice", new Vector3(-0.04f, 0.86f, 0.04f), new Vector3(0.18f, 0.07f, 0.14f), MatLabWhite, baseMat);
            AddBox(model, "TestDeviceChip", new Vector3(-0.04f, 0.90f, 0.04f), new Vector3(0.08f, 0.015f, 0.08f), MatAccentOrange, baseMat);

            // Left: Digital Oscilloscope / Precision Meter
            AddBox(model, "ScopeBody", new Vector3(-0.52f, 0.92f, -0.10f), new Vector3(0.32f, 0.28f, 0.26f), MatLabWhite, baseMat);
            AddBox(model, "ScopeTrim", new Vector3(-0.52f, 1.065f, -0.10f), new Vector3(0.33f, 0.025f, 0.27f), MatAccentBlue, baseMat);
            AddBox(model, "ScopeBezel", new Vector3(-0.52f, 0.95f, 0.035f), new Vector3(0.26f, 0.17f, 0.015f), MatScreenDark, baseMat);
            AddBox(model, "ScopeScreen_Emissive", new Vector3(-0.54f, 0.95f, 0.046f), new Vector3(0.17f, 0.13f, 0.01f), MatGlowCyan, baseMat);
            AddCylinder(model, "ScopeDial1", new Vector3(-0.42f, 0.98f, 0.048f), new Vector3(0.03f, 0.018f, 0.03f), MatSteel, baseMat);
            AddCylinder(model, "ScopeDial2", new Vector3(-0.42f, 0.91f, 0.048f), new Vector3(0.03f, 0.018f, 0.03f), MatAccentOrange, baseMat);

            // Center-back: Articulated Probe Rig (animated as parent.Find("ProbeArm")!)
            AddCylinder(model, "ProbePost", new Vector3(-0.04f, 1.00f, -0.24f), new Vector3(0.04f, 0.22f, 0.04f), MatSteel, baseMat);
            var probeArm = CreateSubGroup(parent, "ProbeArm");
            probeArm.localPosition = new Vector3(-0.04f, 1.14f, -0.10f);
            AddBox(probeArm, "ProbeBoom", new Vector3(0f, 0f, -0.02f), new Vector3(0.045f, 0.045f, 0.28f), MatDarkSlate, baseMat);
            AddCylinder(probeArm, "ProbeCollar", new Vector3(0f, -0.05f, 0.12f), new Vector3(0.055f, 0.04f, 0.055f), MatAccentOrange, baseMat);
            AddCylinder(probeArm, "ProbeTip", new Vector3(0f, -0.14f, 0.12f), new Vector3(0.022f, 0.07f, 0.022f), MatSteel, baseMat);
            AddBox(probeArm, "ProbeSensorLed_Emissive", new Vector3(0f, -0.05f, 0.155f), new Vector3(0.03f, 0.02f, 0.012f), MatGlowGreen, baseMat);

            // Right: Diagnostic Display Monitor & Keypad
            AddBox(model, "MonitorBase", new Vector3(0.46f, 0.795f, -0.10f), new Vector3(0.22f, 0.025f, 0.18f), MatDarkSlate, baseMat);
            AddBox(model, "MonitorNeck", new Vector3(0.46f, 0.92f, -0.14f), new Vector3(0.055f, 0.24f, 0.055f), MatSteel, baseMat);
            var monitorHead = CreateSubGroup(model, "MonitorHead");
            monitorHead.localPosition = new Vector3(0.46f, 1.10f, -0.10f);
            monitorHead.localRotation = Quaternion.Euler(0f, -18f, 0f);
            AddBox(monitorHead, "MonitorFrame", Vector3.zero, new Vector3(0.46f, 0.30f, 0.045f), MatDarkSlate, baseMat);
            AddBox(monitorHead, "MonitorScreen_Emissive", new Vector3(0f, 0f, 0.026f), new Vector3(0.40f, 0.24f, 0.01f), MatGlowCyan, baseMat);
            AddBox(monitorHead, "PassBar_Emissive", new Vector3(0f, 0.165f, 0.01f), new Vector3(0.26f, 0.025f, 0.025f), MatGlowGreen, baseMat);

            AddBox(model, "TestKeypad", new Vector3(0.46f, 0.795f, 0.16f), new Vector3(0.32f, 0.025f, 0.14f), MatDarkSlate, baseMat);
        }

        // =========================================================================
        // Existing R&D Furniture (preserved with upgraded HDRP/Lit material pipeline)
        // =========================================================================
        private static void BuildResearchDesk(Transform parent, Material? baseMat)
        {
            AddBox(parent, "DeskTop", new Vector3(0f, 0.73f, 0f), new Vector3(1.50f, 0.06f, 0.78f), MatLabWhite, baseMat);
            AddBox(parent, "LegL", new Vector3(-0.68f, 0.35f, 0f), new Vector3(0.08f, 0.70f, 0.70f), MatDarkSlate, baseMat);
            AddBox(parent, "DrawerR", new Vector3(0.52f, 0.35f, 0f), new Vector3(0.42f, 0.70f, 0.70f), MatDarkSlate, baseMat);
            AddBox(parent, "DrawerAccent1", new Vector3(0.52f, 0.54f, 0.36f), new Vector3(0.34f, 0.03f, 0.02f), MatAccentBlue, baseMat);
            AddBox(parent, "DrawerAccent2", new Vector3(0.52f, 0.32f, 0.36f), new Vector3(0.34f, 0.03f, 0.02f), MatAccentBlue, baseMat);
            AddBox(parent, "BackPanel", new Vector3(-0.08f, 0.48f, -0.34f), new Vector3(1.18f, 0.44f, 0.04f), MatDarkSlate, baseMat);
            AddBox(parent, "StatusStrip", new Vector3(0f, 0.765f, -0.35f), new Vector3(1.42f, 0.02f, 0.03f), MatGlowCyan, baseMat);
            AddBox(parent, "BlueprintMat", new Vector3(-0.46f, 0.765f, 0.04f), new Vector3(0.42f, 0.01f, 0.34f), MatBlueprint, baseMat);
            AddBox(parent, "SampleRack", new Vector3(-0.58f, 0.80f, -0.24f), new Vector3(0.22f, 0.08f, 0.12f), MatDarkSlate, baseMat);
            AddCylinder(parent, "SampleVial1", new Vector3(-0.63f, 0.88f, -0.24f), new Vector3(0.04f, 0.08f, 0.04f), MatGlowCyan, baseMat);
            AddCylinder(parent, "SampleVial2", new Vector3(-0.53f, 0.88f, -0.24f), new Vector3(0.04f, 0.08f, 0.04f), MatGlowGreen, baseMat);
        }

        private static void BuildPrototypeWorkbench(Transform parent, Material? baseMat)
        {
            AddBox(parent, "BenchTop", new Vector3(0f, 0.74f, 0f), new Vector3(1.56f, 0.08f, 0.82f), MatWoodWarm, baseMat);
            AddBox(parent, "LegFL", new Vector3(-0.70f, 0.36f, 0.34f), new Vector3(0.08f, 0.72f, 0.08f), MatDarkSlate, baseMat);
            AddBox(parent, "LegFR", new Vector3(0.70f, 0.36f, 0.34f), new Vector3(0.08f, 0.72f, 0.08f), MatDarkSlate, baseMat);
            AddBox(parent, "LegBL", new Vector3(-0.70f, 0.36f, -0.34f), new Vector3(0.08f, 0.72f, 0.08f), MatDarkSlate, baseMat);
            AddBox(parent, "LegBR", new Vector3(0.70f, 0.36f, -0.34f), new Vector3(0.08f, 0.72f, 0.08f), MatDarkSlate, baseMat);
            AddBox(parent, "LowerShelf", new Vector3(0f, 0.22f, 0f), new Vector3(1.42f, 0.05f, 0.68f), MatDarkSlate, baseMat);
            AddBox(parent, "Pegboard", new Vector3(0f, 1.18f, -0.38f), new Vector3(1.50f, 0.78f, 0.05f), MatDarkSlate, baseMat);
            AddBox(parent, "LampArmL", new Vector3(-0.68f, 1.58f, -0.18f), new Vector3(0.06f, 0.06f, 0.44f), MatDarkSlate, baseMat);
            AddBox(parent, "LampArmR", new Vector3(0.68f, 1.58f, -0.18f), new Vector3(0.06f, 0.06f, 0.44f), MatDarkSlate, baseMat);
            AddBox(parent, "WorkLamp", new Vector3(0f, 1.56f, 0.02f), new Vector3(1.36f, 0.05f, 0.10f), MatGlowCyan, baseMat);
            AddBox(parent, "CuttingMat", new Vector3(0f, 0.785f, 0.04f), new Vector3(0.76f, 0.015f, 0.48f), MatMatGreen, baseMat);
            AddBox(parent, "PrototypeCore", new Vector3(0f, 0.88f, 0.04f), new Vector3(0.24f, 0.16f, 0.20f), MatAccentOrange, baseMat);
            AddBox(parent, "OscilloscopeBody", new Vector3(-0.56f, 0.90f, -0.06f), new Vector3(0.28f, 0.24f, 0.24f), MatDarkSlate, baseMat);
            AddBox(parent, "OscilloscopeScreen", new Vector3(-0.56f, 0.92f, 0.065f), new Vector3(0.20f, 0.14f, 0.02f), MatGlowCyan, baseMat);
            AddBox(parent, "PartsBin", new Vector3(0.56f, 0.84f, -0.12f), new Vector3(0.26f, 0.12f, 0.22f), MatAccentOrange, baseMat);
            AddBox(parent, "ToolRack1", new Vector3(-0.36f, 1.24f, -0.34f), new Vector3(0.42f, 0.06f, 0.04f), MatAccentOrange, baseMat);
            AddBox(parent, "ToolRack2", new Vector3(0.36f, 1.12f, -0.34f), new Vector3(0.42f, 0.06f, 0.04f), MatAccentBlue, baseMat);
        }

        private static void BuildDraftingWorktable(Transform parent, Material? baseMat)
        {
            AddBox(parent, "TableTop", new Vector3(0f, 0.75f, 0f), new Vector3(1.66f, 0.06f, 0.88f), MatLabWhite, baseMat);
            AddBox(parent, "FrontEdgeTrim", new Vector3(0f, 0.75f, 0.445f), new Vector3(1.66f, 0.06f, 0.02f), MatWoodWarm, baseMat);

            var legFL = AddBox(parent, "TrestleFL", new Vector3(-0.66f, 0.37f, 0.18f), new Vector3(0.07f, 0.76f, 0.07f), MatDarkSlate, baseMat);
            legFL.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var legBL = AddBox(parent, "TrestleBL", new Vector3(-0.66f, 0.37f, -0.18f), new Vector3(0.07f, 0.76f, 0.07f), MatDarkSlate, baseMat);
            legBL.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            var legFR = AddBox(parent, "TrestleFR", new Vector3(0.66f, 0.37f, 0.18f), new Vector3(0.07f, 0.76f, 0.07f), MatDarkSlate, baseMat);
            legFR.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var legBR = AddBox(parent, "TrestleBR", new Vector3(0.66f, 0.37f, -0.18f), new Vector3(0.07f, 0.76f, 0.07f), MatDarkSlate, baseMat);
            legBR.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            AddBox(parent, "Crossbar", new Vector3(0f, 0.26f, 0f), new Vector3(1.32f, 0.06f, 0.08f), MatWoodWarm, baseMat);

            var board = AddBox(parent, "DraftingBoard", new Vector3(-0.34f, 0.87f, -0.02f), new Vector3(0.74f, 0.03f, 0.54f), MatDarkSlate, baseMat);
            board.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            var sheet = AddBox(parent, "BlueprintSheet", new Vector3(-0.34f, 0.888f, -0.015f), new Vector3(0.66f, 0.01f, 0.46f), MatBlueprint, baseMat);
            sheet.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            var ruler = AddBox(parent, "DraftingRuler", new Vector3(-0.34f, 0.90f, 0.04f), new Vector3(0.68f, 0.015f, 0.035f), MatGlowCyan, baseMat);
            ruler.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);

            var turntable = AddCylinder(parent, "PrototypeTurntable", new Vector3(0.42f, 0.80f, 0.05f), new Vector3(0.42f, 0.025f, 0.42f), MatDarkSlate, baseMat);
            var modelBase = AddBox(parent, "ModelBlock", new Vector3(0f, 3.2f, 0f), new Vector3(0.44f, 4.4f, 0.44f), MatClayWarm, baseMat);
            modelBase.transform.SetParent(turntable.transform, false);
            var modelRing = AddBox(parent, "ModelAccent", new Vector3(0f, 5.6f, 0f), new Vector3(0.52f, 0.9f, 0.22f), MatGlowCyan, baseMat);
            modelRing.transform.SetParent(turntable.transform, false);

            AddCylinder(parent, "LampBase", new Vector3(0.68f, 0.80f, -0.32f), new Vector3(0.14f, 0.025f, 0.14f), MatDarkSlate, baseMat);
            var armLower = AddBox(parent, "LampLowerArm", new Vector3(0.64f, 0.98f, -0.26f), new Vector3(0.035f, 0.36f, 0.035f), MatDarkSlate, baseMat);
            armLower.transform.localRotation = Quaternion.Euler(20f, 0f, 14f);
            var armUpper = AddBox(parent, "LampUpperArm", new Vector3(0.54f, 1.18f, -0.10f), new Vector3(0.035f, 0.32f, 0.035f), MatDarkSlate, baseMat);
            armUpper.transform.localRotation = Quaternion.Euler(52f, 0f, 22f);
            AddCylinder(parent, "LampShade", new Vector3(0.46f, 1.24f, 0.02f), new Vector3(0.16f, 0.06f, 0.16f), MatGlowCyan, baseMat);
        }

        private static void BuildSampleCabinet(Transform parent, Material? baseMat)
        {
            AddBox(parent, "LowerBase", new Vector3(0f, 0.34f, 0f), new Vector3(1.06f, 0.68f, 0.52f), MatLabWhite, baseMat);
            AddBox(parent, "DoorLine", new Vector3(0f, 0.34f, 0.265f), new Vector3(0.02f, 0.62f, 0.01f), MatDarkSlate, baseMat);
            AddBox(parent, "HandleL", new Vector3(-0.08f, 0.44f, 0.275f), new Vector3(0.03f, 0.14f, 0.02f), MatSteel, baseMat);
            AddBox(parent, "HandleR", new Vector3(0.08f, 0.44f, 0.275f), new Vector3(0.03f, 0.14f, 0.02f), MatSteel, baseMat);
            AddBox(parent, "BackWall", new Vector3(0f, 1.24f, -0.22f), new Vector3(1.06f, 1.12f, 0.08f), MatDarkSlate, baseMat);
            AddBox(parent, "SideL", new Vector3(-0.50f, 1.24f, 0f), new Vector3(0.06f, 1.12f, 0.52f), MatLabWhite, baseMat);
            AddBox(parent, "SideR", new Vector3(0.50f, 1.24f, 0f), new Vector3(0.06f, 1.12f, 0.52f), MatLabWhite, baseMat);
            AddBox(parent, "TopCap", new Vector3(0f, 1.78f, 0f), new Vector3(1.08f, 0.08f, 0.54f), MatLabWhite, baseMat);
            AddBox(parent, "TopLedStrip", new Vector3(0f, 1.72f, 0.14f), new Vector3(0.92f, 0.03f, 0.04f), MatGlowCyan, baseMat);
            AddBox(parent, "Shelf1", new Vector3(0f, 1.04f, 0f), new Vector3(0.94f, 0.03f, 0.44f), MatSteel, baseMat);
            AddBox(parent, "Shelf2", new Vector3(0f, 1.38f, 0f), new Vector3(0.94f, 0.03f, 0.44f), MatSteel, baseMat);
            AddCylinder(parent, "Jar1", new Vector3(-0.30f, 0.80f, 0.02f), new Vector3(0.11f, 0.11f, 0.11f), MatGlowCyan, baseMat);
            AddCylinder(parent, "Jar2", new Vector3(-0.12f, 0.82f, 0.02f), new Vector3(0.10f, 0.13f, 0.10f), MatGlowGreen, baseMat);
            AddBox(parent, "SampleCase1", new Vector3(0.22f, 0.78f, 0.02f), new Vector3(0.32f, 0.16f, 0.24f), MatAccentOrange, baseMat);
            AddBox(parent, "SampleCase2", new Vector3(-0.24f, 1.16f, 0.02f), new Vector3(0.30f, 0.18f, 0.22f), MatAccentBlue, baseMat);
            AddCylinder(parent, "Jar3", new Vector3(0.12f, 1.17f, 0.02f), new Vector3(0.11f, 0.12f, 0.11f), MatGlowAmber, baseMat);
            AddCylinder(parent, "Jar4", new Vector3(0.30f, 1.17f, 0.02f), new Vector3(0.11f, 0.12f, 0.11f), MatGlowGreen, baseMat);
            AddCylinder(parent, "Jar5", new Vector3(-0.26f, 1.51f, 0.02f), new Vector3(0.10f, 0.11f, 0.10f), MatGlowGreen, baseMat);
            AddCylinder(parent, "Jar6", new Vector3(0f, 1.52f, 0.02f), new Vector3(0.12f, 0.12f, 0.12f), MatGlowCyan, baseMat);
            AddBox(parent, "SampleCase3", new Vector3(0.28f, 1.49f, 0.02f), new Vector3(0.24f, 0.16f, 0.20f), MatLabGrey, baseMat);
        }

        // =========================================================================
        // Shared Helpers & HDRP-Safe Material Pipeline
        // =========================================================================
        private static void AddStatusTower(Transform parent, string name, Vector3 basePos, Material? baseMat)
        {
            var tower = CreateSubGroup(parent, name);
            tower.localPosition = basePos;
            AddCylinder(tower, "Pole", new Vector3(0f, 0.08f, 0f), new Vector3(0.024f, 0.08f, 0.024f), MatSteel, baseMat);
            AddCylinder(tower, "LensGreen_Emissive", new Vector3(0f, 0.18f, 0f), new Vector3(0.052f, 0.026f, 0.052f), MatGlowGreen, baseMat);
            AddCylinder(tower, "LensAmber_Emissive", new Vector3(0f, 0.235f, 0f), new Vector3(0.052f, 0.026f, 0.052f), MatGlowAmber, baseMat);
            AddCylinder(tower, "Cap", new Vector3(0f, 0.27f, 0f), new Vector3(0.055f, 0.012f, 0.055f), MatDarkSlate, baseMat);
        }

        private static Transform CreateSubGroup(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, MatSpec spec, Material? baseMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ConfigurePrimitive(go, parent, name, pos, scale, spec, baseMat);
            return go;
        }

        private static GameObject AddCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, MatSpec spec, Material? baseMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ConfigurePrimitive(go, parent, name, pos, scale, spec, baseMat);
            return go;
        }

        private static void AddNavObstacle(GameObject target, Vector3 center, Vector3 size)
        {
            var obs = target.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.center = center;
            obs.size = size;
            obs.carving = true;
            obs.carveOnlyStationary = true;
        }

        private static void ConfigurePrimitive(GameObject go, Transform parent, string name, Vector3 pos, Vector3 scale, MatSpec spec, Material? baseMat)
        {
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;

            // Remove primitive colliders so the parent ItemController's own placement collider handles snapping cleanly
            var col = go.GetComponent<Collider>();
            if (col != null)
                UnityEngine.Object.DestroyImmediate(col);

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetOrCreateSharedMaterial(baseMat, spec);
            }
        }

        private static Material GetOrCreateSharedMaterial(Material? baseMat, MatSpec spec)
        {
            int baseId = baseMat != null ? baseMat.GetInstanceID() : 0;
            var key = (baseId, spec);
            if (MaterialCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            // Always prefer clean HDRP/Lit so we never inherit custom ColorMask ShaderGraph shaders from vanilla furniture
            Shader? hdrpLit = Shader.Find(HdrpLitShaderName);
            Material mat;
            if (hdrpLit != null)
            {
                mat = new Material(hdrpLit) { renderQueue = HdrpOpaqueDecalQueue };
            }
            else if (baseMat != null && baseMat.shader != null)
            {
                mat = new Material(baseMat);
            }
            else
            {
                mat = new Material(Shader.Find("Standard"));
            }

            mat.name = $"RnD_Mat_{spec.Color.r:X2}{spec.Color.g:X2}{spec.Color.b:X2}";

            if (!_loggedShaderInfo)
            {
                _loggedShaderInfo = true;
                Debug.Log($"[AdvancedRDLab] R&D procedural shader = {(mat.shader != null ? mat.shader.name : "null")} " +
                          $"(template = {(baseMat != null && baseMat.shader != null ? baseMat.shader.name : "none")})");
            }

            // CRITICAL HDRP FIX: bind Texture2D.whiteTexture (NEVER null!) to albedo slots so BaseColor * white = exact BaseColor.
            string[] albedoProps = { "_BaseColorMap", "_MainTex", "_BaseMap" };
            for (int i = 0; i < albedoProps.Length; i++)
            {
                if (mat.HasProperty(albedoProps[i]))
                    mat.SetTexture(albedoProps[i], Texture2D.whiteTexture);
            }

            // Clear all mask/normal/detail/color-mask textures and disable their keywords so scalar PBR properties take effect.
            string[] clearProps =
            {
                "_NormalMap", "_BumpMap", "_MaskMap", "_ColorMaskMap",
                "_DetailMap", "_DetailAlbedoMap", "_MetallicGlossMap",
                "_OcclusionMap", "_SpecGlossMap", "_EmissiveColorMap"
            };
            for (int i = 0; i < clearProps.Length; i++)
            {
                if (mat.HasProperty(clearProps[i]))
                    mat.SetTexture(clearProps[i], null);
            }

            string[] disableKeywords =
            {
                "_NORMALMAP", "_NORMALMAP_TANGENT_SPACE", "_MASKMAP",
                "_DETAIL_MAP", "_METALLICSPECGLOSSMAP", "_EMISSIVE_COLOR_MAP"
            };
            for (int i = 0; i < disableKeywords.Length; i++)
                mat.DisableKeyword(disableKeywords[i]);

            if (mat.HasProperty("_AORemapMin")) mat.SetFloat("_AORemapMin", 1f);
            if (mat.HasProperty("_AORemapMax")) mat.SetFloat("_AORemapMax", 1f);

            Color col = spec.Color;
            col.a = 1f;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);

            // Cap metallic at 0.45 so indoor rooms without baked reflection probes never turn metallic parts black.
            float metallic = Mathf.Min(spec.MetallicByte / 255f, 0.45f);
            float smoothness = spec.SmoothnessByte / 255f;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            // Configure HDRP emission cleanly for glowing screens, lasers, and status LEDs
            if (spec.EmissiveByte > 0)
            {
                float em = spec.EmissiveByte / 50f;
                if (mat.HasProperty("_AlbedoAffectEmissive")) mat.SetFloat("_AlbedoAffectEmissive", 1f);
                if (mat.HasProperty("_UseEmissiveIntensity")) mat.SetFloat("_UseEmissiveIntensity", 0f);
                if (mat.HasProperty("_EmissiveColorLDR")) mat.SetColor("_EmissiveColorLDR", col);
                if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", col * (em * 2.5f));
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", col * em);
                }
            }
            else
            {
                if (mat.HasProperty("_EmissiveColor")) mat.SetColor("_EmissiveColor", Color.black);
                if (mat.HasProperty("_EmissiveColorLDR")) mat.SetColor("_EmissiveColorLDR", Color.black);
            }

            mat.enableInstancing = true;
            MaterialCache[key] = mat;
            return mat;
        }
    }
}

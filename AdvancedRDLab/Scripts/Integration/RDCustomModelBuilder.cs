#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Builds clean, distinct, Big-Ambitions-proportioned 3D visuals for the 4 specialized R&D machines
    /// (3D Printer, Material Analyzer, Quality Scanner, Automated Prototype Line) by reusing the game's
    /// native shader/material pipeline so lighting and shadows blend seamlessly with the room.
    /// </summary>
    public static class RDCustomModelBuilder
    {
        private static GameObject? _inactivePrefabHolder;
        private static readonly Dictionary<(int BaseMatId, Color32 Color), Material> MaterialCache = new();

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
        }

        public static GameObject CreateCustomMachinePrefab(string equipmentId, GameObject templatePrefab)
        {
            var holder = GetPrefabHolder();
            // Instantiate under inactive holder so root.activeSelf remains TRUE when the game later Instantiates it!
            var root = UnityEngine.Object.Instantiate(templatePrefab, holder, false);
            root.name = "ARDL_Prefab_" + equipmentId;
            root.SetActive(true);

            // Grab a native material from the template so the URP/HDRP shader matches Big Ambitions 100%
            Material? baseMat = null;
            var existingRenderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in existingRenderers)
            {
                if (r != null && r.sharedMaterial != null && baseMat == null)
                    baseMat = r.sharedMaterial;

                if (r != null)
                    r.enabled = false; // Hide the baking machine visuals cleanly
            }

            // Build a clean child visual root
            var visualRoot = new GameObject("ARDL_Visual_" + equipmentId);
            visualRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.identity;
            visualRoot.transform.localScale = Vector3.one;

            switch (equipmentId)
            {
                case "printer_3d":
                    Build3DPrinter(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.80f, 0f), new Vector3(0.98f, 1.60f, 0.88f));
                    break;
                case "material_analyzer":
                    BuildMaterialAnalyzer(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.72f, 0f), new Vector3(1.20f, 1.44f, 0.82f));
                    break;
                case "quality_scanner":
                    BuildQualityScanner(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(1.10f, 1.70f, 0.86f));
                    break;
                case "automated_prototype_line":
                    BuildPrototypeLine(visualRoot.transform, baseMat);
                    AddNavObstacle(visualRoot, new Vector3(0f, 0.85f, 0f), new Vector3(1.86f, 1.70f, 0.90f));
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

            return root;
        }

        private static void Build3DPrinter(Transform parent, Material? baseMat)
        {
            var body = new Color(0.86f, 0.89f, 0.93f);
            var dark = new Color(0.16f, 0.20f, 0.26f);
            var accent = new Color(0.18f, 0.62f, 0.95f);
            var glow = new Color(0.25f, 0.90f, 0.65f);

            // Base cabinet
            AddBox(parent, "Base", new Vector3(0f, 0.42f, 0f), new Vector3(0.92f, 0.84f, 0.82f), body, baseMat);
            // Dark recessed print chamber
            AddBox(parent, "Chamber", new Vector3(0f, 1.18f, 0f), new Vector3(0.76f, 0.68f, 0.68f), dark, baseMat);
            // 4 vertical corner frame pillars
            AddBox(parent, "PillarFL", new Vector3(-0.40f, 1.20f, 0.34f), new Vector3(0.08f, 0.76f, 0.08f), accent, baseMat);
            AddBox(parent, "PillarFR", new Vector3(0.40f, 1.20f, 0.34f), new Vector3(0.08f, 0.76f, 0.08f), accent, baseMat);
            AddBox(parent, "PillarBL", new Vector3(-0.40f, 1.20f, -0.34f), new Vector3(0.08f, 0.76f, 0.08f), accent, baseMat);
            AddBox(parent, "PillarBR", new Vector3(0.40f, 1.20f, -0.34f), new Vector3(0.08f, 0.76f, 0.08f), accent, baseMat);
            // Top gantry cap
            AddBox(parent, "TopCap", new Vector3(0f, 1.60f, 0f), new Vector3(0.92f, 0.10f, 0.80f), body, baseMat);
            // Print head & glowing build plate
            AddBox(parent, "PrintHead", new Vector3(0f, 1.38f, 0f), new Vector3(0.18f, 0.16f, 0.18f), accent, baseMat);
            AddBox(parent, "BuildPlate", new Vector3(0f, 0.88f, 0f), new Vector3(0.54f, 0.05f, 0.50f), glow, baseMat);
            // Front touchscreen panel
            AddBox(parent, "Screen", new Vector3(0.24f, 0.64f, 0.42f), new Vector3(0.26f, 0.16f, 0.03f), accent, baseMat);
        }

        private static void BuildMaterialAnalyzer(Transform parent, Material? baseMat)
        {
            var body = new Color(0.84f, 0.87f, 0.90f);
            var dark = new Color(0.18f, 0.21f, 0.26f);
            var teal = new Color(0.14f, 0.68f, 0.62f);
            var amber = new Color(0.94f, 0.68f, 0.18f);

            // Lab bench base
            AddBox(parent, "Bench", new Vector3(0f, 0.44f, 0f), new Vector3(1.15f, 0.88f, 0.76f), body, baseMat);
            // Spectrometer cylinder / analysis chamber on left
            AddCylinder(parent, "Chamber", new Vector3(-0.28f, 1.14f, 0f), new Vector3(0.42f, 0.28f, 0.42f), teal, baseMat);
            AddBox(parent, "ChamberBase", new Vector3(-0.28f, 0.92f, 0f), new Vector3(0.48f, 0.10f, 0.48f), dark, baseMat);
            // Analysis monitor on right
            AddBox(parent, "MonitorStand", new Vector3(0.28f, 1.00f, -0.05f), new Vector3(0.08f, 0.22f, 0.08f), dark, baseMat);
            AddBox(parent, "MonitorFrame", new Vector3(0.28f, 1.26f, -0.05f), new Vector3(0.48f, 0.34f, 0.05f), dark, baseMat);
            AddBox(parent, "MonitorScreen", new Vector3(0.28f, 1.26f, -0.01f), new Vector3(0.42f, 0.28f, 0.02f), teal, baseMat);
            // Status beacon
            AddCylinder(parent, "Beacon", new Vector3(-0.28f, 1.44f, 0f), new Vector3(0.10f, 0.06f, 0.10f), amber, baseMat);
        }

        private static void BuildQualityScanner(Transform parent, Material? baseMat)
        {
            var body = new Color(0.88f, 0.90f, 0.94f);
            var dark = new Color(0.14f, 0.17f, 0.22f);
            var purple = new Color(0.46f, 0.34f, 0.86f);
            var laser = new Color(0.28f, 0.95f, 0.55f);

            // Inspection pedestal
            AddBox(parent, "Pedestal", new Vector3(0f, 0.45f, 0f), new Vector3(1.05f, 0.90f, 0.80f), body, baseMat);
            // Scanning bed
            AddBox(parent, "ScanBed", new Vector3(0f, 0.93f, 0f), new Vector3(0.82f, 0.06f, 0.64f), dark, baseMat);
            // Optical Scanner Arch (Left, Right, Top)
            AddBox(parent, "ArchLeft", new Vector3(-0.42f, 1.32f, 0f), new Vector3(0.12f, 0.78f, 0.24f), purple, baseMat);
            AddBox(parent, "ArchRight", new Vector3(0.42f, 1.32f, 0f), new Vector3(0.12f, 0.78f, 0.24f), purple, baseMat);
            AddBox(parent, "ArchTop", new Vector3(0f, 1.68f, 0f), new Vector3(0.96f, 0.14f, 0.28f), purple, baseMat);
            // Laser bar underside
            AddBox(parent, "LaserBar", new Vector3(0f, 1.59f, 0f), new Vector3(0.72f, 0.04f, 0.08f), laser, baseMat);
            // Control console on front
            AddBox(parent, "Console", new Vector3(0f, 0.72f, 0.42f), new Vector3(0.44f, 0.20f, 0.06f), dark, baseMat);
            AddBox(parent, "ConsoleDisplay", new Vector3(0f, 0.73f, 0.45f), new Vector3(0.36f, 0.12f, 0.02f), laser, baseMat);
        }

        private static void BuildPrototypeLine(Transform parent, Material? baseMat)
        {
            var body = new Color(0.82f, 0.86f, 0.91f);
            var dark = new Color(0.15f, 0.18f, 0.23f);
            var orange = new Color(0.92f, 0.48f, 0.14f);
            var blue = new Color(0.18f, 0.56f, 0.92f);

            // Main conveyor frame
            AddBox(parent, "ConveyorBase", new Vector3(0f, 0.42f, 0f), new Vector3(1.80f, 0.84f, 0.84f), body, baseMat);
            AddBox(parent, "Belt", new Vector3(0f, 0.86f, 0f), new Vector3(1.74f, 0.06f, 0.62f), dark, baseMat);
            // Dual robotic gantry arches
            AddBox(parent, "Gantry1L", new Vector3(-0.45f, 1.28f, 0.36f), new Vector3(0.12f, 0.84f, 0.12f), orange, baseMat);
            AddBox(parent, "Gantry1R", new Vector3(-0.45f, 1.28f, -0.36f), new Vector3(0.12f, 0.84f, 0.12f), orange, baseMat);
            AddBox(parent, "Gantry1Top", new Vector3(-0.45f, 1.68f, 0f), new Vector3(0.18f, 0.12f, 0.84f), orange, baseMat);

            AddBox(parent, "Gantry2L", new Vector3(0.45f, 1.28f, 0.36f), new Vector3(0.12f, 0.84f, 0.12f), blue, baseMat);
            AddBox(parent, "Gantry2R", new Vector3(0.45f, 1.28f, -0.36f), new Vector3(0.12f, 0.84f, 0.12f), blue, baseMat);
            AddBox(parent, "Gantry2Top", new Vector3(0.45f, 1.68f, 0f), new Vector3(0.18f, 0.12f, 0.84f), blue, baseMat);

            // Robotic arms hanging down
            AddBox(parent, "Arm1", new Vector3(-0.45f, 1.38f, 0f), new Vector3(0.14f, 0.42f, 0.14f), dark, baseMat);
            AddBox(parent, "Arm2", new Vector3(0.45f, 1.38f, 0f), new Vector3(0.14f, 0.42f, 0.14f), dark, baseMat);
            // Side control cabinet
            AddBox(parent, "ControlBox", new Vector3(0f, 0.66f, 0.45f), new Vector3(0.50f, 0.34f, 0.08f), dark, baseMat);
            AddBox(parent, "StatusScreen", new Vector3(0f, 0.68f, 0.49f), new Vector3(0.38f, 0.20f, 0.02f), blue, baseMat);
        }

        private static void BuildResearchDesk(Transform parent, Material? baseMat)
        {
            var topColor = new Color(0.84f, 0.88f, 0.92f);
            var darkFrame = new Color(0.14f, 0.18f, 0.24f);
            var cyan = new Color(0.18f, 0.72f, 0.96f);
            var matBlue = new Color(0.10f, 0.28f, 0.46f);
            var accentGreen = new Color(0.20f, 0.82f, 0.58f);

            // Standard desk height (0.75m) so chairs & computers snap naturally
            AddBox(parent, "DeskTop", new Vector3(0f, 0.73f, 0f), new Vector3(1.50f, 0.06f, 0.78f), topColor, baseMat);
            // Sleek steel legs & side drawer unit
            AddBox(parent, "LegL", new Vector3(-0.68f, 0.35f, 0f), new Vector3(0.08f, 0.70f, 0.70f), darkFrame, baseMat);
            AddBox(parent, "DrawerR", new Vector3(0.52f, 0.35f, 0f), new Vector3(0.42f, 0.70f, 0.70f), darkFrame, baseMat);
            AddBox(parent, "DrawerAccent1", new Vector3(0.52f, 0.54f, 0.36f), new Vector3(0.34f, 0.03f, 0.02f), cyan, baseMat);
            AddBox(parent, "DrawerAccent2", new Vector3(0.52f, 0.32f, 0.36f), new Vector3(0.34f, 0.03f, 0.02f), cyan, baseMat);
            // Back modesty panel with glowing R&D strip
            AddBox(parent, "BackPanel", new Vector3(-0.08f, 0.48f, -0.34f), new Vector3(1.18f, 0.44f, 0.04f), darkFrame, baseMat);
            AddBox(parent, "StatusStrip", new Vector3(0f, 0.765f, -0.35f), new Vector3(1.42f, 0.02f, 0.03f), cyan, baseMat);
            // Blueprint / lab pad on left side of desk (leaves center clear for computer!)
            AddBox(parent, "BlueprintMat", new Vector3(-0.46f, 0.765f, 0.04f), new Vector3(0.42f, 0.01f, 0.34f), matBlue, baseMat);
            // Small glowing sample vials rack on back-left corner
            AddBox(parent, "SampleRack", new Vector3(-0.58f, 0.80f, -0.24f), new Vector3(0.22f, 0.08f, 0.12f), darkFrame, baseMat);
            AddCylinder(parent, "SampleVial1", new Vector3(-0.63f, 0.88f, -0.24f), new Vector3(0.04f, 0.08f, 0.04f), cyan, baseMat);
            AddCylinder(parent, "SampleVial2", new Vector3(-0.53f, 0.88f, -0.24f), new Vector3(0.04f, 0.08f, 0.04f), accentGreen, baseMat);
        }

        private static void BuildPrototypeWorkbench(Transform parent, Material? baseMat)
        {
            var benchTop = new Color(0.76f, 0.64f, 0.46f);
            var steel = new Color(0.18f, 0.22f, 0.28f);
            var matGreen = new Color(0.12f, 0.46f, 0.34f);
            var amber = new Color(0.95f, 0.68f, 0.16f);
            var cyan = new Color(0.22f, 0.78f, 0.96f);

            // Heavy-duty workbench top at 0.76m height
            AddBox(parent, "BenchTop", new Vector3(0f, 0.74f, 0f), new Vector3(1.56f, 0.08f, 0.82f), benchTop, baseMat);
            // Industrial steel frame & lower storage shelf
            AddBox(parent, "LegFL", new Vector3(-0.70f, 0.36f, 0.34f), new Vector3(0.08f, 0.72f, 0.08f), steel, baseMat);
            AddBox(parent, "LegFR", new Vector3(0.70f, 0.36f, 0.34f), new Vector3(0.08f, 0.72f, 0.08f), steel, baseMat);
            AddBox(parent, "LegBL", new Vector3(-0.70f, 0.36f, -0.34f), new Vector3(0.08f, 0.72f, 0.08f), steel, baseMat);
            AddBox(parent, "LegBR", new Vector3(0.70f, 0.36f, -0.34f), new Vector3(0.08f, 0.72f, 0.08f), steel, baseMat);
            AddBox(parent, "LowerShelf", new Vector3(0f, 0.22f, 0f), new Vector3(1.42f, 0.05f, 0.68f), steel, baseMat);
            // Back tool pegboard & overhead work-lamp bar
            AddBox(parent, "Pegboard", new Vector3(0f, 1.18f, -0.38f), new Vector3(1.50f, 0.78f, 0.05f), steel, baseMat);
            AddBox(parent, "LampArmL", new Vector3(-0.68f, 1.58f, -0.18f), new Vector3(0.06f, 0.06f, 0.44f), steel, baseMat);
            AddBox(parent, "LampArmR", new Vector3(0.68f, 1.58f, -0.18f), new Vector3(0.06f, 0.06f, 0.44f), steel, baseMat);
            AddBox(parent, "WorkLamp", new Vector3(0f, 1.56f, 0.02f), new Vector3(1.36f, 0.05f, 0.10f), cyan, baseMat);
            // Precision assembly mat + prototype core in center (animated while employee works!)
            AddBox(parent, "CuttingMat", new Vector3(0f, 0.785f, 0.04f), new Vector3(0.76f, 0.015f, 0.48f), matGreen, baseMat);
            AddBox(parent, "PrototypeCore", new Vector3(0f, 0.88f, 0.04f), new Vector3(0.24f, 0.16f, 0.20f), amber, baseMat);
            // Side oscilloscope / soldering unit & parts bin
            AddBox(parent, "OscilloscopeBody", new Vector3(-0.56f, 0.90f, -0.06f), new Vector3(0.28f, 0.24f, 0.24f), steel, baseMat);
            AddBox(parent, "OscilloscopeScreen", new Vector3(-0.56f, 0.92f, 0.065f), new Vector3(0.20f, 0.14f, 0.02f), cyan, baseMat);
            AddBox(parent, "PartsBin", new Vector3(0.56f, 0.84f, -0.12f), new Vector3(0.26f, 0.12f, 0.22f), amber, baseMat);
            // Pegboard tool racks
            AddBox(parent, "ToolRack1", new Vector3(-0.36f, 1.24f, -0.34f), new Vector3(0.42f, 0.06f, 0.04f), amber, baseMat);
            AddBox(parent, "ToolRack2", new Vector3(0.36f, 1.12f, -0.34f), new Vector3(0.42f, 0.06f, 0.04f), cyan, baseMat);
        }

        private static void BuildDraftingWorktable(Transform parent, Material? baseMat)
        {
            var topWhite = new Color(0.90f, 0.92f, 0.95f);
            var legSlate = new Color(0.22f, 0.26f, 0.32f);
            var woodTrim = new Color(0.66f, 0.50f, 0.34f);
            var blueprintBlue = new Color(0.12f, 0.42f, 0.78f);
            var cyan = new Color(0.26f, 0.84f, 0.98f);
            var clayWarm = new Color(0.88f, 0.76f, 0.62f);

            // Open studio drafting tabletop (no back pegboard, distinct wide-open architectural silhouette)
            AddBox(parent, "TableTop", new Vector3(0f, 0.75f, 0f), new Vector3(1.66f, 0.06f, 0.88f), topWhite, baseMat);
            AddBox(parent, "FrontEdgeTrim", new Vector3(0f, 0.75f, 0.445f), new Vector3(1.66f, 0.06f, 0.02f), woodTrim, baseMat);

            // Twin angled trestle / A-frame studio legs + center crossbar
            var legFL = AddBox(parent, "TrestleFL", new Vector3(-0.66f, 0.37f, 0.18f), new Vector3(0.07f, 0.76f, 0.07f), legSlate, baseMat);
            legFL.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var legBL = AddBox(parent, "TrestleBL", new Vector3(-0.66f, 0.37f, -0.18f), new Vector3(0.07f, 0.76f, 0.07f), legSlate, baseMat);
            legBL.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            var legFR = AddBox(parent, "TrestleFR", new Vector3(0.66f, 0.37f, 0.18f), new Vector3(0.07f, 0.76f, 0.07f), legSlate, baseMat);
            legFR.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var legBR = AddBox(parent, "TrestleBR", new Vector3(0.66f, 0.37f, -0.18f), new Vector3(0.07f, 0.76f, 0.07f), legSlate, baseMat);
            legBR.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);

            AddBox(parent, "Crossbar", new Vector3(0f, 0.26f, 0f), new Vector3(1.32f, 0.06f, 0.08f), woodTrim, baseMat);

            // Left side: Tilted illuminated CAD / Blueprint Drafting Board
            var board = AddBox(parent, "DraftingBoard", new Vector3(-0.34f, 0.87f, -0.02f), new Vector3(0.74f, 0.03f, 0.54f), legSlate, baseMat);
            board.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            var sheet = AddBox(parent, "BlueprintSheet", new Vector3(-0.34f, 0.888f, -0.015f), new Vector3(0.66f, 0.01f, 0.46f), blueprintBlue, baseMat);
            sheet.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            var ruler = AddBox(parent, "DraftingRuler", new Vector3(-0.34f, 0.90f, 0.04f), new Vector3(0.68f, 0.015f, 0.035f), cyan, baseMat);
            ruler.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);

            // Right side: Circular Prototype Sculpting / Display Turntable (animated!)
            var turntable = AddCylinder(parent, "PrototypeTurntable", new Vector3(0.42f, 0.80f, 0.05f), new Vector3(0.42f, 0.025f, 0.42f), legSlate, baseMat);
            var modelBase = AddBox(parent, "ModelBlock", new Vector3(0f, 3.2f, 0f), new Vector3(0.44f, 4.4f, 0.44f), clayWarm, baseMat);
            modelBase.transform.SetParent(turntable.transform, false);
            var modelRing = AddBox(parent, "ModelAccent", new Vector3(0f, 5.6f, 0f), new Vector3(0.52f, 0.9f, 0.22f), cyan, baseMat);
            modelRing.transform.SetParent(turntable.transform, false);

            // Back-right corner: Articulated Swing-Arm Architect Desk Lamp
            AddCylinder(parent, "LampBase", new Vector3(0.68f, 0.80f, -0.32f), new Vector3(0.14f, 0.025f, 0.14f), legSlate, baseMat);
            var armLower = AddBox(parent, "LampLowerArm", new Vector3(0.64f, 0.98f, -0.26f), new Vector3(0.035f, 0.36f, 0.035f), legSlate, baseMat);
            armLower.transform.localRotation = Quaternion.Euler(20f, 0f, 14f);
            var armUpper = AddBox(parent, "LampUpperArm", new Vector3(0.54f, 1.18f, -0.10f), new Vector3(0.035f, 0.32f, 0.035f), legSlate, baseMat);
            armUpper.transform.localRotation = Quaternion.Euler(52f, 0f, 22f);
            AddCylinder(parent, "LampShade", new Vector3(0.46f, 1.24f, 0.02f), new Vector3(0.16f, 0.06f, 0.16f), cyan, baseMat);
        }

        private static void BuildSampleCabinet(Transform parent, Material? baseMat)
        {
            var bodyWhite = new Color(0.86f, 0.89f, 0.93f);
            var darkInner = new Color(0.12f, 0.16f, 0.22f);
            var steelTrim = new Color(0.24f, 0.29f, 0.36f);
            var cyan = new Color(0.20f, 0.78f, 0.96f);
            var emerald = new Color(0.20f, 0.84f, 0.56f);
            var amber = new Color(0.95f, 0.68f, 0.18f);

            // Lower enclosed specimen locker base (0.0m -> 0.68m)
            AddBox(parent, "LowerBase", new Vector3(0f, 0.34f, 0f), new Vector3(1.06f, 0.68f, 0.52f), bodyWhite, baseMat);
            AddBox(parent, "DoorLine", new Vector3(0f, 0.34f, 0.265f), new Vector3(0.02f, 0.62f, 0.01f), steelTrim, baseMat);
            AddBox(parent, "HandleL", new Vector3(-0.08f, 0.44f, 0.275f), new Vector3(0.03f, 0.14f, 0.02f), steelTrim, baseMat);
            AddBox(parent, "HandleR", new Vector3(0.08f, 0.44f, 0.275f), new Vector3(0.03f, 0.14f, 0.02f), steelTrim, baseMat);

            // Upper display cabinet shell (0.68m -> 1.80m) with dark interior recess
            AddBox(parent, "BackWall", new Vector3(0f, 1.24f, -0.22f), new Vector3(1.06f, 1.12f, 0.08f), darkInner, baseMat);
            AddBox(parent, "SideL", new Vector3(-0.50f, 1.24f, 0f), new Vector3(0.06f, 1.12f, 0.52f), bodyWhite, baseMat);
            AddBox(parent, "SideR", new Vector3(0.50f, 1.24f, 0f), new Vector3(0.06f, 1.12f, 0.52f), bodyWhite, baseMat);
            AddBox(parent, "TopCap", new Vector3(0f, 1.78f, 0f), new Vector3(1.08f, 0.08f, 0.54f), bodyWhite, baseMat);
            AddBox(parent, "TopLedStrip", new Vector3(0f, 1.72f, 0.14f), new Vector3(0.92f, 0.03f, 0.04f), cyan, baseMat);

            // 2 internal shelves with colorful lab specimen jars & sample crates
            AddBox(parent, "Shelf1", new Vector3(0f, 1.04f, 0f), new Vector3(0.94f, 0.03f, 0.44f), steelTrim, baseMat);
            AddBox(parent, "Shelf2", new Vector3(0f, 1.38f, 0f), new Vector3(0.94f, 0.03f, 0.44f), steelTrim, baseMat);

            // Row 1 samples (bottom display shelf)
            AddCylinder(parent, "Jar1", new Vector3(-0.30f, 0.80f, 0.02f), new Vector3(0.11f, 0.11f, 0.11f), cyan, baseMat);
            AddCylinder(parent, "Jar2", new Vector3(-0.12f, 0.82f, 0.02f), new Vector3(0.10f, 0.13f, 0.10f), emerald, baseMat);
            AddBox(parent, "SampleCase1", new Vector3(0.22f, 0.78f, 0.02f), new Vector3(0.32f, 0.16f, 0.24f), amber, baseMat);

            // Row 2 samples (middle shelf)
            AddBox(parent, "SampleCase2", new Vector3(-0.24f, 1.16f, 0.02f), new Vector3(0.30f, 0.18f, 0.22f), cyan, baseMat);
            AddCylinder(parent, "Jar3", new Vector3(0.12f, 1.17f, 0.02f), new Vector3(0.11f, 0.12f, 0.11f), amber, baseMat);
            AddCylinder(parent, "Jar4", new Vector3(0.30f, 1.17f, 0.02f), new Vector3(0.11f, 0.12f, 0.11f), emerald, baseMat);

            // Row 3 samples (top shelf)
            AddCylinder(parent, "Jar5", new Vector3(-0.26f, 1.51f, 0.02f), new Vector3(0.10f, 0.11f, 0.10f), emerald, baseMat);
            AddCylinder(parent, "Jar6", new Vector3(0f, 1.52f, 0.02f), new Vector3(0.12f, 0.12f, 0.12f), cyan, baseMat);
            AddBox(parent, "SampleCase3", new Vector3(0.28f, 1.49f, 0.02f), new Vector3(0.24f, 0.16f, 0.20f), steelTrim, baseMat);
        }

        private static GameObject AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, Material? baseMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ConfigurePrimitive(go, parent, name, pos, scale, color, baseMat);
            return go;
        }

        private static GameObject AddCylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, Material? baseMat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ConfigurePrimitive(go, parent, name, pos, scale, color, baseMat);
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

        private static void ConfigurePrimitive(GameObject go, Transform parent, string name, Vector3 pos, Vector3 scale, Color color, Material? baseMat)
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
                renderer.sharedMaterial = GetOrCreateSharedMaterial(baseMat, color);
            }
        }

        private static Material GetOrCreateSharedMaterial(Material? baseMat, Color color)
        {
            int baseId = baseMat != null ? baseMat.GetInstanceID() : 0;
            Color32 c32 = color;
            var key = (baseId, c32);
            if (MaterialCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Standard"));
            // Clear dark template textures (e.g. table1 wood texture) so our clean lab colors render accurately!
            mat.mainTexture = null;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
            if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", null);
            if (mat.HasProperty("_OcclusionMap")) mat.SetTexture("_OcclusionMap", null);
            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            mat.enableInstancing = true;

            MaterialCache[key] = mat;
            return mat;
        }
    }
}

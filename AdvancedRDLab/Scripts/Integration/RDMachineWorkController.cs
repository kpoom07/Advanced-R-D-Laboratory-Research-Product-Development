#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Core;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using Helpers;
using UnityEngine;
using UnityEngine.AI;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Drives live 3D machine & workstation animations (3D Printer, Material Analyzer, Quality Scanner,
    /// Prototype Line, Prototype Workbench, Research Desk) and continuously guides indoor R&D Employees
    /// to walk over and perform actions at active machines, Prototype Workbenches, and Research Desks
    /// whenever the lab is actively staffed (pauses on days off / off-hours unless the player is working).
    /// </summary>
    public sealed class RDMachineWorkController : MonoBehaviour
    {
        private sealed class WorkstationEntry
        {
            public string Kind { get; set; } = string.Empty;
            public bool IsHeavyMachine { get; set; }
            public Transform Transform { get; set; } = null!;
            public Transform? AnimPart1 { get; set; }
            public Transform? AnimPart2 { get; set; }
        }

        private sealed class EmployeeEntry
        {
            public Employee Employee { get; set; } = null!;
            public string EmployeeId { get; set; } = string.Empty;
            public NavMeshAgent? Agent { get; set; }
            public Animator? Animator { get; set; }
            public int WorkAnimHash { get; set; }
            public bool HasWorkAnimHash { get; set; }
        }

        private static readonly Vector3[] StandDirsBuffer = new Vector3[4];

        private RDRuntimeContext? _ctx;
        private string? _currentLabId;
        private LaboratoryData? _cachedLab;
        private readonly Dictionary<string, WorkstationEntry> _roomMachines = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<WorkstationEntry> _roomWorkstations = new();
        private readonly List<EmployeeEntry> _roomEmployees = new();
        private readonly Dictionary<string, (int StationIndex, float NextSwitchTime)> _employeeStationPlan = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _busyEmployeeIds = new(StringComparer.OrdinalIgnoreCase);
        private float _nextNavCommandTime;
        private float _nextRoomRescanTime;
        private float _nextStaffedCheckTime;
        private int _lastStaffedCheckHour = -1;
        private bool _cachedIsActivelyStaffed;
        private bool _isInsideRDLab;

        public static RDMachineWorkController Create(RDRuntimeContext ctx)
        {
            var go = new GameObject("AdvancedRDLab_MachineWorkController");
            var ctrl = go.AddComponent<RDMachineWorkController>();
            ctrl.Initialize(ctx);
            return ctrl;
        }

        private void Initialize(RDRuntimeContext ctx)
        {
            _ctx = ctx;
            GlobalEvents.onEnterBuildingDelayed += HandleEnterBuilding;
            GlobalEvents.onExitBuilding += HandleExitBuilding;
            RefreshRoomContext();
        }

        private void OnDestroy()
        {
            GlobalEvents.onEnterBuildingDelayed -= HandleEnterBuilding;
            GlobalEvents.onExitBuilding -= HandleExitBuilding;
        }

        private void HandleEnterBuilding(Address address) => RefreshRoomContext(address);
        private void HandleExitBuilding(Address _)
        {
            _isInsideRDLab = false;
            _currentLabId = null;
            _cachedLab = null;
            _cachedIsActivelyStaffed = false;
            _lastStaffedCheckHour = -1;
            _roomMachines.Clear();
            _roomWorkstations.Clear();
            _roomEmployees.Clear();
            _employeeStationPlan.Clear();
            _busyEmployeeIds.Clear();
        }

        public void RefreshRoomContext(Address? address = null)
        {
            _isInsideRDLab = false;
            _currentLabId = null;
            _cachedLab = null;
            _cachedIsActivelyStaffed = false;
            _lastStaffedCheckHour = -1;
            _nextStaffedCheckTime = 0f;
            _roomMachines.Clear();
            _roomWorkstations.Clear();
            _roomEmployees.Clear();

            if (_ctx == null)
                return;

            try
            {
                var targetAddr = address;
                if (targetAddr == null && SaveGameManager.Current != null && !string.IsNullOrEmpty(SaveGameManager.Current.CurrentStreetName))
                {
                    targetAddr = new Address(SaveGameManager.Current.CurrentStreetName, SaveGameManager.Current.CurrentStreetNumber);
                }

                if (targetAddr == null)
                    return;

                var reg = BuildingHelper.GetBuildingRegistration(targetAddr);
                if (reg == null || !string.Equals(reg.businessTypeName, GameBusinessTypeRegistrar.RDLabBusinessTypeName, StringComparison.OrdinalIgnoreCase))
                    return;

                var addrKey = GameBusinessAndStaffAdapter.FormatAddressKey(reg.Address);
                var lab = _ctx.SaveManager.CurrentData.Laboratories.FirstOrDefault(l =>
                    string.Equals(l.PropertyReference, addrKey, StringComparison.OrdinalIgnoreCase));

                if (lab == null)
                    return;

                _currentLabId = lab.LabId;
                _cachedLab = lab;
                _isInsideRDLab = true;
                _nextRoomRescanTime = Time.time + 30.0f;
                ScanRoomObjects();
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"RDMachineWorkController.RefreshRoomContext failed: {ex.Message}");
            }
        }

        private static WorkstationEntry CreateWorkstationEntry(string kind, Transform root)
        {
            bool isHeavy = kind == "printer_3d" || kind == "material_analyzer" ||
                           kind == "quality_scanner" || kind == "automated_prototype_line";
            var entry = new WorkstationEntry
            {
                Kind = kind,
                IsHeavyMachine = isHeavy,
                Transform = root
            };

            var visual = root.Find("ARDL_Visual_" + kind);
            if (visual != null)
            {
                switch (kind)
                {
                    case "printer_3d":
                        entry.AnimPart1 = visual.Find("PrintHead");
                        break;
                    case "material_analyzer":
                        entry.AnimPart1 = visual.Find("Chamber");
                        break;
                    case "quality_scanner":
                        entry.AnimPart1 = visual.Find("LaserBar");
                        break;
                    case "automated_prototype_line":
                        entry.AnimPart1 = visual.Find("Arm1");
                        entry.AnimPart2 = visual.Find("Arm2");
                        break;
                    case "basic_workbench":
                        entry.AnimPart1 = visual.Find("PrototypeCore");
                        break;
                    case "testing_station":
                        entry.AnimPart1 = visual.Find("ProbeArm");
                        break;
                    case "rd_worktable":
                        entry.AnimPart1 = visual.Find("PrototypeTurntable");
                        break;
                    case "rd_desk":
                        entry.AnimPart1 = visual.Find("SampleVial1");
                        break;
                }
            }

            return entry;
        }

        private void ScanRoomObjects()
        {
            _roomMachines.Clear();
            _roomWorkstations.Clear();
            _roomEmployees.Clear();

            var items = UnityEngine.Object.FindObjectsOfType<ItemController>();
            for (int i = 0; i < items.Length; i++)
            {
                var ic = items[i];
                if (ic == null || string.IsNullOrEmpty(ic.itemName))
                    continue;

                var eqId = GameEquipmentRegistrar.TryExtractEquipmentId(ic.itemName);
                if (!string.IsNullOrEmpty(eqId))
                {
                    var entry = CreateWorkstationEntry(eqId!, ic.transform);
                    if (!_roomMachines.ContainsKey(eqId!))
                        _roomMachines[eqId!] = entry;

                    if (eqId == "basic_workbench" || eqId == "testing_station" ||
                        eqId == "printer_3d" || eqId == "material_analyzer" ||
                        eqId == "quality_scanner" || eqId == "automated_prototype_line")
                    {
                        _roomWorkstations.Add(entry);
                    }
                    continue;
                }

                var furnId = GameEquipmentRegistrar.TryExtractFurnitureId(ic.itemName);
                if (furnId == "rd_desk" || furnId == "rd_worktable")
                {
                    _roomWorkstations.Add(CreateWorkstationEntry(furnId!, ic.transform));
                    continue;
                }

                if (ic.itemName.IndexOf("officedesk", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _roomWorkstations.Add(CreateWorkstationEntry("rd_desk", ic.transform));
                }
            }

            var emps = UnityEngine.Object.FindObjectsOfType<Employee>();
            for (int i = 0; i < emps.Length; i++)
            {
                var emp = emps[i];
                if (emp == null || emp.isPlayer || emp.employeeInstance == null)
                    continue;

                var entry = new EmployeeEntry
                {
                    Employee = emp,
                    EmployeeId = emp.employeeInstance.id,
                    Agent = emp.GetComponent<NavMeshAgent>(),
                    Animator = emp.GetComponentInChildren<Animator>()
                };

                if (entry.Animator != null && entry.Animator.parameterCount > 0)
                {
                    var parameters = entry.Animator.parameters;
                    for (int p = 0; p < parameters.Length; p++)
                    {
                        var param = parameters[p];
                        if (param.type == AnimatorControllerParameterType.Bool &&
                            (param.name.IndexOf("work", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             param.name.IndexOf("interact", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            entry.WorkAnimHash = param.nameHash;
                            entry.HasWorkAnimHash = true;
                            break;
                        }
                    }
                }

                _roomEmployees.Add(entry);
            }
        }

        private void Update()
        {
            if (!_isInsideRDLab || _ctx == null || string.IsNullOrEmpty(_currentLabId) || Time.timeScale <= 0.001f)
                return;

            float t = Time.time;

            // Periodically rescan at a low cadence (30s) in case the player placed new desks/workbenches or new staff arrived
            if (t >= _nextRoomRescanTime)
            {
                _nextRoomRescanTime = t + 30.0f;
                try { ScanRoomObjects(); } catch { }
            }

            // Respect Day-Off / Off-Hours rule, cached for 2.0s (or until game hour changes) to avoid per-frame allocations
            int currentHour = TimeHelper.CurrentHour;
            if (t >= _nextStaffedCheckTime || currentHour != _lastStaffedCheckHour)
            {
                _nextStaffedCheckTime = t + 2.0f;
                _lastStaffedCheckHour = currentHour;
                if (_cachedLab == null || !string.Equals(_cachedLab.LabId, _currentLabId, StringComparison.Ordinal))
                {
                    _cachedLab = null;
                    var labs = _ctx.SaveManager.CurrentData.Laboratories;
                    for (int i = 0; i < labs.Count; i++)
                    {
                        if (labs[i].LabId == _currentLabId)
                        {
                            _cachedLab = labs[i];
                            break;
                        }
                    }
                }

                _cachedIsActivelyStaffed = _cachedLab != null &&
                    _ctx.LabManager.IsLabActivelyStaffedNow(_cachedLab, currentHour, Plugin.ModSettingsState.RequireShiftForActiveStaff);
            }

            if (!_cachedIsActivelyStaffed)
                return;

            bool doNavTick = t >= _nextNavCommandTime;
            _busyEmployeeIds.Clear();

            // 1. Drive active timed R&D machine processes (4 specialized machines) — zero LINQ allocations
            var allProcs = _ctx.SaveManager.CurrentData.ActiveMachineProcesses;
            for (int i = 0; i < allProcs.Count; i++)
            {
                var proc = allProcs[i];
                if (proc.Completed || proc.LabId != _currentLabId)
                    continue;

                if (!_roomMachines.TryGetValue(proc.EquipmentId, out var machineEntry) || machineEntry.Transform == null)
                    continue;

                AnimateMachine(machineEntry, t);

                if (doNavTick)
                {
                    var assignedEmp = GuideEmployeeToStation(proc.AssignedEmployeeId, _busyEmployeeIds, machineEntry.Transform, 1.45f);
                    if (assignedEmp != null)
                        _busyEmployeeIds.Add(assignedEmp.EmployeeId);
                }
            }

            // 2. Continuously guide remaining indoor staff to perform actions at Prototype Workbenches & Research Desks
            if (_roomWorkstations.Count > 0 && _roomEmployees.Count > 0)
            {
                const float animDistSqr = 2.2f * 2.2f;
                for (int i = 0; i < _roomEmployees.Count; i++)
                {
                    var empEntry = _roomEmployees[i];
                    var emp = empEntry.Employee;
                    if (emp == null || !emp.gameObject.activeInHierarchy)
                        continue;

                    string empId = empEntry.EmployeeId;
                    if (_busyEmployeeIds.Contains(empId))
                        continue;

                    if (!_employeeStationPlan.TryGetValue(empId, out var plan) ||
                        plan.StationIndex >= _roomWorkstations.Count ||
                        t >= plan.NextSwitchTime)
                    {
                        int nextIdx = _roomWorkstations.Count == 1
                            ? 0
                            : ((plan.StationIndex + 1 + i) % _roomWorkstations.Count);
                        float dwellSeconds = 12f + (i % 4) * 3f;
                        plan = (nextIdx, t + dwellSeconds);
                        _employeeStationPlan[empId] = plan;
                    }

                    var station = _roomWorkstations[plan.StationIndex];
                    if (station.Transform == null)
                        continue;

                    float standOffset = station.IsHeavyMachine ? 1.45f : 1.15f;

                    if (doNavTick)
                        GuideSpecificEmployeeToStation(empEntry, station.Transform, standOffset);

                    // Animate machine/workbench/desk while employee is standing outside performing action
                    if ((emp.transform.position - station.Transform.position).sqrMagnitude <= animDistSqr)
                    {
                        if (station.IsHeavyMachine)
                            AnimateMachine(station, t);
                        else
                            AnimateWorkstation(station, t);
                    }
                }
            }

            if (doNavTick)
                _nextNavCommandTime = t + 1.4f;
        }

        private static void AnimateMachine(WorkstationEntry entry, float t)
        {
            switch (entry.Kind)
            {
                case "printer_3d":
                    if (entry.AnimPart1 != null)
                    {
                        entry.AnimPart1.localPosition = new Vector3(
                            Mathf.Sin(t * 3.2f) * 0.18f,
                            1.36f + Mathf.Sin(t * 1.4f) * 0.03f,
                            Mathf.Cos(t * 2.1f) * 0.14f);
                    }
                    break;

                case "material_analyzer":
                    if (entry.AnimPart1 != null)
                        entry.AnimPart1.Rotate(Vector3.up, 75f * Time.deltaTime, Space.Self);
                    break;

                case "quality_scanner":
                    if (entry.AnimPart1 != null)
                        entry.AnimPart1.localPosition = new Vector3(0f, 1.52f, Mathf.Sin(t * 2.5f) * 0.22f);
                    break;

                case "automated_prototype_line":
                    if (entry.AnimPart1 != null)
                        entry.AnimPart1.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.4f) * 6f, Mathf.Sin(t * 1.6f) * 14f, 0f);
                    if (entry.AnimPart2 != null)
                        entry.AnimPart2.localRotation = Quaternion.Euler(Mathf.Cos(t * 2.4f) * 6f, Mathf.Cos(t * 1.6f) * 14f, 0f);
                    break;
            }
        }

        private static void AnimateWorkstation(WorkstationEntry entry, float t)
        {
            if (entry.AnimPart1 == null)
                return;

            if (entry.Kind == "basic_workbench")
            {
                entry.AnimPart1.Rotate(Vector3.up, 35f * Time.deltaTime, Space.Self);
                entry.AnimPart1.localPosition = new Vector3(0f, 0.88f + Mathf.Sin(t * 3.0f) * 0.015f, 0.04f);
            }
            else if (entry.Kind == "rd_worktable")
            {
                entry.AnimPart1.Rotate(Vector3.up, 28f * Time.deltaTime, Space.Self);
            }
            else if (entry.Kind == "testing_station")
            {
                entry.AnimPart1.localPosition = new Vector3(-0.04f, 1.14f + Mathf.Sin(t * 3.0f) * 0.03f, -0.10f);
            }
            else if (entry.Kind == "rd_desk")
            {
                entry.AnimPart1.localPosition = new Vector3(-0.63f, 0.88f + Mathf.Sin(t * 2.6f) * 0.01f, -0.24f);
            }
        }

        private EmployeeEntry? GuideEmployeeToStation(string? preferredEmployeeId, HashSet<string> busyIds, Transform targetTf, float standOffset)
        {
            EmployeeEntry? worker = null;
            if (!string.IsNullOrEmpty(preferredEmployeeId) && !busyIds.Contains(preferredEmployeeId!))
            {
                for (int i = 0; i < _roomEmployees.Count; i++)
                {
                    var e = _roomEmployees[i];
                    if (e.Employee != null && e.Employee.gameObject.activeInHierarchy &&
                        string.Equals(e.EmployeeId, preferredEmployeeId, StringComparison.OrdinalIgnoreCase))
                    {
                        worker = e;
                        break;
                    }
                }
            }

            if (worker == null)
            {
                for (int i = 0; i < _roomEmployees.Count; i++)
                {
                    var e = _roomEmployees[i];
                    if (e.Employee != null && e.Employee.gameObject.activeInHierarchy && !busyIds.Contains(e.EmployeeId))
                    {
                        worker = e;
                        break;
                    }
                }
            }

            if (worker != null)
                GuideSpecificEmployeeToStation(worker, targetTf, standOffset);

            return worker;
        }

        private static void GuideSpecificEmployeeToStation(EmployeeEntry workerEntry, Transform targetTf, float standOffset)
        {
            try
            {
                var worker = workerEntry.Employee;
                var agent = workerEntry.Agent;
                if (worker == null || agent == null || !agent.enabled || !agent.isOnNavMesh)
                    return;

                Vector3 workerPos = worker.transform.position;
                Vector3 targetPos = FindSafeStandPosition(targetTf, workerPos, standOffset);
                float distToStandSqr = (workerPos - targetPos).sqrMagnitude;
                float distToCenterSqr = (workerPos - targetTf.position).sqrMagnitude;

                if (distToStandSqr > 0.50f * 0.50f || distToCenterSqr < 0.85f * 0.85f)
                {
                    agent.stoppingDistance = 0.25f;
                    agent.SetDestination(targetPos);
                }
                else
                {
                    // Stop cleanly outside the machine/desk and face it while performing action
                    if (agent.hasPath)
                        agent.ResetPath();

                    Vector3 lookDir = targetTf.position - workerPos;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.01f)
                    {
                        worker.transform.rotation = Quaternion.LookRotation(lookDir.normalized);
                    }

                    if (workerEntry.HasWorkAnimHash && workerEntry.Animator != null && workerEntry.Animator.isActiveAndEnabled)
                    {
                        workerEntry.Animator.SetBool(workerEntry.WorkAnimHash, true);
                    }
                }
            }
            catch
            {
                // Never break employee AI if NavMesh isn't ready
            }
        }

        private static Vector3 FindSafeStandPosition(Transform targetTf, Vector3 employeePos, float standOffset)
        {
            Vector3 center = targetTf.position;
            StandDirsBuffer[0] = targetTf.forward;
            StandDirsBuffer[1] = -targetTf.forward;
            StandDirsBuffer[2] = targetTf.right;
            StandDirsBuffer[3] = -targetTf.right;

            Vector3 bestPos = center + targetTf.forward * standOffset;
            float bestScoreSqr = float.MaxValue;
            bool foundValid = false;

            for (int i = 0; i < 4; i++)
            {
                Vector3 candidate = center + StandDirsBuffer[i] * standOffset;
                if (NavMesh.SamplePosition(candidate, out var hit, 0.75f, NavMesh.AllAreas))
                {
                    // Reject points that fall inside the machine footprint
                    float dx = hit.position.x - center.x;
                    float dz = hit.position.z - center.z;
                    if (dx * dx + dz * dz < 0.90f * 0.90f)
                        continue;

                    float walkDistSqr = (employeePos - hit.position).sqrMagnitude;
                    if (walkDistSqr < bestScoreSqr)
                    {
                        bestScoreSqr = walkDistSqr;
                        bestPos = hit.position;
                        foundValid = true;
                    }
                }
            }

            return foundValid ? bestPos : center + targetTf.forward * standOffset;
        }
    }
}

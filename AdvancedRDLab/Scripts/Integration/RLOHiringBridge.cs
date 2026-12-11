#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using Entities;

namespace AdvancedRDLab.Integration
{
    public sealed class RLOPersonSnapshot
    {
        public string NativeEmployeeId { get; set; } = string.Empty;
        public string ProfileId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public int RoleId { get; set; } = -1;
        public ResearcherRole MappedRole { get; set; } = ResearcherRole.ProductEngineer;
        public float MainSkill { get; set; } = 50f;
        public float HourlyWage { get; set; } = 35f;
        public bool IsOffGamePayroll { get; set; }
    }

    /// <summary>
    /// Soft reflection bridge to RealLifeOverhaul's TechDirector (Open Roles / "เปิดตำแหน่งงาน" app & People roster).
    /// Zero hard assembly dependency on RLO: works automatically when RLO is installed and no-ops otherwise.
    /// </summary>
    public static class RLOHiringBridge
    {
        // RLO in-game professional skills used by RolesApp / TalentCatalogue
        public static readonly string[] RLOInGameProfessionalSkills =
        {
            "ba:skill_programmer",
            "ba:skill_graphicdesigner",
            "ba:skill_customerservice",
            "ba:skill_hrmanager",
            "ba:skill_headhunter",
            "ba:skill_lawyer"
        };

        private static Type? _techDirectorType;
        private static PropertyInfo? _instanceProp;
        private static PropertyInfo? _peopleProp;
        private static MethodInfo? _openRolesMethod;
        private static bool _lookupDone;

        public static bool IsAvailable => GetTechDirectorInstance() != null;

        private static object? GetTechDirectorInstance()
        {
            if (!_lookupDone)
            {
                _lookupDone = true;
                try
                {
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        var t = asm.GetType("RealLifeOverhaul.Tech.TechDirector", throwOnError: false);
                        if (t != null)
                        {
                            _techDirectorType = t;
                            _instanceProp = t.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                            _peopleProp = t.GetProperty("People", BindingFlags.Public | BindingFlags.Instance);
                            _openRolesMethod = t.GetMethod("OpenRoles", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(int), typeof(string) }, null);
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModLogger.Warn($"RLOHiringBridge reflection lookup failed: {ex.Message}");
                }
            }

            if (_instanceProp == null)
                return null;

            try
            {
                var inst = _instanceProp.GetValue(null);
                if (inst is UnityEngine.Object uo && uo == null)
                    return null;
                return inst;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Opens RealLifeOverhaul's own "Open Roles" ("เปิดตำแหน่งงาน") phone app.
        /// Tabs: 0=Team, 1=Jobs, 2=Applicants, 3=Market, 4=Search.
        /// </summary>
        public static bool TryOpenRLORolesApp(int tab = 1, string? pick = null)
        {
            var inst = GetTechDirectorInstance();
            if (inst == null || _openRolesMethod == null)
                return false;

            try
            {
                _openRolesMethod.Invoke(inst, new object?[] { tab, pick });
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to open RLO Open Roles app: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Reads all RLO professionals currently assigned to the given business address (both in-game EmployeeInstances
        /// and RLO payroll-only professionals such as Product Manager, Business Analyst, Civil Engineer, etc.).
        /// </summary>
        public static List<RLOPersonSnapshot> GetRLOPeopleAtAddress(string addressKey)
        {
            var result = new List<RLOPersonSnapshot>();
            if (string.IsNullOrWhiteSpace(addressKey))
                return result;

            var inst = GetTechDirectorInstance();
            if (inst == null || _peopleProp == null)
                return result;

            try
            {
                if (_peopleProp.GetValue(inst) is not IEnumerable people)
                    return result;

                foreach (var person in people)
                {
                    if (person == null)
                        continue;

                    var pType = person.GetType();
                    var atReg = pType.GetField("At")?.GetValue(person) as BuildingRegistration;
                    if (atReg == null || !atReg.HasValidAddress)
                        continue;

                    string personAddr = $"{atReg.Address.streetNumber} {atReg.Address.streetName}".Trim();
                    if (!string.Equals(personAddr, addressKey, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var gameEmp = pType.GetField("Game")?.GetValue(person) as EmployeeInstance;
                    var profile = pType.GetField("File")?.GetValue(person);
                    string name = pType.GetField("Name")?.GetValue(person) as string ?? string.Empty;
                    int mainPts = pType.GetField("MainPoints")?.GetValue(person) is int mp ? mp : 50;

                    int roleId = -1;
                    string profileId = string.Empty;
                    float wage = 35f;

                    if (profile != null)
                    {
                        var prType = profile.GetType();
                        if (prType.GetField("Role")?.GetValue(profile) is int r)
                            roleId = r;
                        if (prType.GetField("Id")?.GetValue(profile) is string pid)
                            profileId = pid;
                        if (string.IsNullOrWhiteSpace(name) && prType.GetField("Name")?.GetValue(profile) is string pname)
                            name = pname;
                        if (prType.GetField("Wage")?.GetValue(profile) is int cents && cents > 0)
                            wage = cents / 100f;
                        if (mainPts <= 0 && prType.GetField("Main")?.GetValue(profile) is int mainThousandths && mainThousandths > 0)
                            mainPts = mainThousandths / 1000;
                    }

                    result.Add(new RLOPersonSnapshot
                    {
                        NativeEmployeeId = gameEmp?.id ?? string.Empty,
                        ProfileId = profileId,
                        FullName = string.IsNullOrWhiteSpace(name) ? (gameEmp?.characterData?.name ?? "RLO Specialist") : name,
                        RoleId = roleId,
                        MappedRole = MapRLORoleToResearcherRole(roleId),
                        MainSkill = Math.Max(10f, Math.Min(100f, mainPts)),
                        HourlyWage = gameEmp != null ? gameEmp.hourlyWage : wage,
                        IsOffGamePayroll = gameEmp == null
                    });
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Error reading RLO People roster for '{addressKey}': {ex.Message}");
            }

            return result;
        }

        /// <summary>
        /// Maps RLO TalentCatalogue.Roles IDs to AdvancedRDLab's ResearcherRole.
        /// </summary>
        public static ResearcherRole MapRLORoleToResearcherRole(int rloRoleId)
        {
            return rloRoleId switch
            {
                // Dedicated RLO R&D Lab roles (37..43)
                38 => ResearcherRole.ResearchDirector,
                39 => ResearcherRole.ProductDesigner,
                40 => ResearcherRole.MaterialEngineer,
                41 or 37 => ResearcherRole.ProductEngineer,
                42 => ResearcherRole.QualityTester,
                43 => ResearcherRole.MarketAnalyst,

                // Research Scientist (34), CTO (14), Engineering Manager (13), Chief Executive (36)
                34 or 14 or 13 or 36 => ResearcherRole.ResearchDirector,

                // UX Designer (18), Graphic Designer (19), Web Designer (20), Product Manager (17), Technical Writer (15)
                18 or 19 or 20 or 17 or 15 => ResearcherRole.ProductDesigner,

                // Architect (31), Civil Engineer (32), Data Engineer (6), Data Scientist (7)
                31 or 32 or 6 or 7 => ResearcherRole.MaterialEngineer,

                // QA Tester (10), Security Analyst (9), SRE (5), Data Protection Officer (33)
                10 or 9 or 5 or 33 => ResearcherRole.QualityTester,

                // Business Analyst (30), Marketing Manager (24), Financial Analyst (29), Accountant (28), Sales/Commercial (16,21,22,23)
                30 or 24 or 29 or 28 or 16 or 21 or 22 or 23 => ResearcherRole.MarketAnalyst,

                // Software/FE/BE/Mobile/DevOps/ML/Network Engineers (0..4, 8, 12) and default
                _ => ResearcherRole.ProductEngineer
            };
        }
    }
}

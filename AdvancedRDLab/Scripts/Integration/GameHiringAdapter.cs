#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using AdvancedRDLab.Models;
using AdvancedRDLab.Utilities;
using BigAmbitions.Characters;
using Entities;
using Helpers;
using UnityEngine;

namespace AdvancedRDLab.Integration
{
    /// <summary>
    /// Creates and hires real Big Ambitions EmployeeInstances for accepted R&D applicants using the exact
    /// same native APIs as RealLifeOverhaul's HiringGame (RecruitmentHelper.GenerateCandidate + EmployeeHelper.HireCandidate).
    /// </summary>
    public sealed class GameHiringAdapter : IRDHiringNativeAdapter
    {
        private const string FullTimeDemand = "ba:jobdemand_fulltime";

        public bool IsAvailable => SaveGameManager.Current != null;

        public bool TryHireApplicantAsNativeEmployee(
            RDApplicantData applicant,
            float agreedHourlyWage,
            out string nativeEmployeeId,
            out string errorMessage)
        {
            nativeEmployeeId = string.Empty;
            errorMessage = string.Empty;

            var game = SaveGameManager.Current;
            if (game == null || game.BuildingRegistrations == null)
            {
                errorMessage = "Game save is not loaded.";
                return false;
            }

            BuildingRegistration? business = FindLabRegistration(game, applicant.LabAddressKey);
            if (business == null || !business.HasValidAddress)
            {
                errorMessage = $"Could not find R&D Lab building at '{applicant.LabAddressKey}'.";
                return false;
            }

            string skillId = MapRoleToSkillId(applicant.Role);
            float skillValue = Mathf.Clamp(applicant.TrueSkill, 1f, 100f);

            EmployeeInstance? candidate = null;
            try
            {
                candidate = RecruitmentHelper.GenerateCandidate(
                    skillId,
                    skillValue,
                    business.Address,
                    new List<string> { FullTimeDemand },
                    Mathf.Clamp(skillValue * 0.7f, 10f, 95f));

                if (candidate == null)
                {
                    errorMessage = "Game failed to generate candidate EmployeeInstance.";
                    return false;
                }

                if (candidate.characterData != null)
                {
                    if (!string.IsNullOrWhiteSpace(applicant.FullName))
                        candidate.characterData.name = applicant.FullName;

                    candidate.characterData.gender = applicant.IsFemale ? Gender.Female : Gender.Male;

                    if (applicant.Age >= 18 && game.gameVariables != null)
                    {
                        int daysPerYear = Math.Max(60, game.gameVariables.daysPerYear);
                        candidate.characterData.ageInDays = Math.Min(applicant.Age, 60) * daysPerYear;
                    }
                }

                EmployeeHelper.HireCandidate(candidate);

                candidate.hourlyWage = Math.Max(10f, (float)Math.Round(agreedHourlyWage, 2));
                candidate.satisfaction = Mathf.Max(candidate.satisfaction, 75f);

                if (candidate.assignedAddress == null || !candidate.assignedAddress.Equals(business.Address))
                    candidate.assignedAddress = business.Address;

                nativeEmployeeId = candidate.id ?? string.Empty;
                ModLogger.Info($"Hired native R&D employee '{applicant.FullName}' (id={nativeEmployeeId}, skill={skillId} {skillValue:F0}%, wage=${candidate.hourlyWage:N2}/hr) at {applicant.LabAddressKey}.");
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    if (candidate != null && candidate.IsCandidate)
                        EmployeeHelper.DiscardCandidate(candidate);
                }
                catch { }

                errorMessage = ex.Message;
                ModLogger.Error($"Failed to hire R&D applicant '{applicant.FullName}' natively", ex);
                return false;
            }
        }

        private static BuildingRegistration? FindLabRegistration(GameInstance game, string addressKey)
        {
            if (string.IsNullOrWhiteSpace(addressKey))
                return null;

            foreach (var reg in game.BuildingRegistrations)
            {
                if (reg == null || !reg.RentedByPlayer || !reg.HasValidAddress)
                    continue;

                string key = $"{reg.Address.streetNumber} {reg.Address.streetName}".Trim();
                if (string.Equals(key, addressKey, StringComparison.OrdinalIgnoreCase))
                    return reg;
            }

            return null;
        }

        public static string MapRoleToSkillId(ResearcherRole role)
        {
            return role switch
            {
                ResearcherRole.ResearchDirector => GameSkillRegistrar.SkillResearchDirector,
                ResearcherRole.ProductDesigner => GameSkillRegistrar.SkillProductDesigner,
                ResearcherRole.MaterialEngineer => GameSkillRegistrar.SkillMaterialEngineer,
                ResearcherRole.ProductEngineer => GameSkillRegistrar.SkillProductEngineer,
                ResearcherRole.QualityTester => GameSkillRegistrar.SkillQualityTester,
                ResearcherRole.MarketAnalyst => GameSkillRegistrar.SkillMarketAnalyst,
                _ => GameSkillRegistrar.SkillResearcher
            };
        }
    }
}

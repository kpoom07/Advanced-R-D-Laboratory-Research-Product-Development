#nullable enable
using AdvancedRDLab.Models;

namespace AdvancedRDLab.Integration
{
    public interface IRDHiringNativeAdapter
    {
        bool IsAvailable { get; }
        bool TryHireApplicantAsNativeEmployee(RDApplicantData applicant, float agreedHourlyWage, out string nativeEmployeeId, out string errorMessage);
    }
}

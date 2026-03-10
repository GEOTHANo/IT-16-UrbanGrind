using IT_15_UrbanGrind.Models;
using IT_15_UrbanGrind.Services;

namespace IT_15_UrbanGrind.ViewModels
{
    public class WeatherCardViewModel
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public WeatherResult? Weather { get; set; }
        public WeatherSuggestion? Suggestion { get; set; }
        public bool IsManager { get; set; }
        public bool IsHighlighted { get; set; }
        public bool ShowForecast { get; set; } = true;
    }

    public class ManagerDashboardViewModel
    {
        public Employee Manager { get; set; } = null!;
        public List<ManagedBranchViewModel> ManagedBranches { get; set; } = new();
        public int BranchCount => ManagedBranches.Count;
        public bool ManagesMultipleBranches => BranchCount > 1;
    }

    public class ManagedBranchViewModel
    {
        public Branch Branch { get; set; } = null!;
        public WeatherResult? Weather { get; set; }
        public bool IsPrimary { get; set; }
    }
}

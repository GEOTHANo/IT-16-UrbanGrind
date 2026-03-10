using IT_15_UrbanGrind.Services;

namespace IT_15_UrbanGrind.Services
{
    public interface IWeatherSuggestionService
    {
        WeatherSuggestion GetSuggestion(WeatherResult weather, string branchName);
        List<WeatherSuggestion> GetAllSuggestions();
    }

    public class WeatherSuggestion
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Emoji { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string PromoText { get; set; } = string.Empty;
        public string BackgroundClass { get; set; } = string.Empty;
        public bool ShowTimer { get; set; }
        public int? DurationMinutes { get; set; }
    }
}

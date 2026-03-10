namespace IT_15_UrbanGrind.Services
{
    public interface IWeatherService
    {
        Task<WeatherResult?> GetWeatherForBranchAsync(int branchId);
        Task<WeatherResult?> GetWeatherForEmployeeAsync(int employeeId);
        Task<Dictionary<string, WeatherResult>> GetWeatherForAllBranchesAsync();
        Task<WeatherResult?> GetCurrentWeatherAsync(double lat, double lon, string locationName);
    }

    public class WeatherResult
    {
        public string LocationName { get; set; } = string.Empty;
        public double Temperature { get; set; }
        public int Humidity { get; set; }
        public double WindSpeed { get; set; }
        public string WeatherDescription { get; set; } = string.Empty;
        public string WeatherIcon { get; set; } = string.Empty;
        public DateTime LastUpdated { get; set; }
    }
}

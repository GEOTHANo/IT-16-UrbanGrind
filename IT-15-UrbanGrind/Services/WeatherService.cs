using System.Text.Json;
using System.Text.Json.Serialization;
using IT_15_UrbanGrind.Data;
using Microsoft.EntityFrameworkCore;

namespace IT_15_UrbanGrind.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _httpClient;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WeatherService> _logger;

        public WeatherService(HttpClient httpClient, ApplicationDbContext context, ILogger<WeatherService> logger)
        {
            _httpClient = httpClient;
            _context = context;
            _logger = logger;
        }

        public async Task<WeatherResult?> GetWeatherForBranchAsync(int branchId)
        {
            try
            {
                var branch = await _context.Branches.FindAsync(branchId);
                if (branch == null || branch.Latitude == null || branch.Longitude == null)
                {
                    _logger.LogWarning("Branch {BranchId} has no coordinates stored.", branchId);
                    return null;
                }
                return await FetchWeatherAsync((double)branch.Latitude, (double)branch.Longitude, branch.BranchName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather for branch {BranchId}", branchId);
                return null;
            }
        }

        public async Task<WeatherResult?> GetWeatherForEmployeeAsync(int employeeId)
        {
            try
            {
                var employee = await _context.Employees
                    .Include(e => e.BranchNavigation)
                    .FirstOrDefaultAsync(e => e.EmployeeID == employeeId);

                var branch = employee?.BranchNavigation;
                if (branch == null || branch.Latitude == null || branch.Longitude == null)
                    return null;

                return await FetchWeatherAsync((double)branch.Latitude, (double)branch.Longitude, branch.BranchName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather for employee {EmployeeId}", employeeId);
                return null;
            }
        }

        public async Task<Dictionary<string, WeatherResult>> GetWeatherForAllBranchesAsync()
        {
            var results = new Dictionary<string, WeatherResult>();
            var branches = await _context.Branches
                .Where(b => b.Status == "Active" && b.Latitude != null && b.Longitude != null)
                .ToListAsync();

            foreach (var branch in branches)
            {
                var weather = await GetCurrentWeatherAsync((double)branch.Latitude!, (double)branch.Longitude!, branch.BranchName);
                if (weather != null)
                {
                    results[branch.BranchName] = weather;
                }
            }

            return results;
        }

        public async Task<WeatherResult?> GetCurrentWeatherAsync(double lat, double lon, string locationName)
        {
            return await FetchWeatherAsync(lat, lon, locationName);
        }

        private async Task<WeatherResult?> FetchWeatherAsync(double lat, double lon, string locationName)
        {
            // Open-Meteo: free, no API key required
            string url = $"https://api.open-meteo.com/v1/forecast" +
                         $"?latitude={lat}&longitude={lon}" +
                         $"&current_weather=true" +
                         $"&hourly=relativehumidity_2m,precipitation_probability" +
                         $"&timezone=Asia%2FManila&windspeed_unit=kmh&forecast_days=1";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<OpenMeteoResponse>(json);

            if (data?.CurrentWeather == null) return null;

            // Pick humidity and precipitation closest to current hour
            int humidity = 65;
            int precipitation = 10;
            if (data.Hourly?.RelativeHumidity != null && data.Hourly.RelativeHumidity.Count > 0)
                humidity = data.Hourly.RelativeHumidity[0];
            if (data.Hourly?.PrecipitationProbability != null && data.Hourly.PrecipitationProbability.Count > 0)
                precipitation = data.Hourly.PrecipitationProbability[0];

            var (desc, icon) = MapWeatherCode(data.CurrentWeather.Weathercode);

            return new WeatherResult
            {
                LocationName = locationName,
                Temperature = Math.Round(data.CurrentWeather.Temperature, 1),
                Humidity = humidity,
                WindSpeed = Math.Round(data.CurrentWeather.Windspeed, 1),
                WeatherDescription = desc,
                WeatherIcon = icon,
                LastUpdated = DateTime.Now
            };
        }

        private static (string Description, string Icon) MapWeatherCode(int code) => code switch
        {
            0             => ("Clear sky",       "☀️"),
            1             => ("Mainly clear",    "🌤️"),
            2             => ("Partly cloudy",   "⛅"),
            3             => ("Overcast",         "☁️"),
            45 or 48      => ("Foggy",            "🌫️"),
            51 or 53 or 55 => ("Drizzle",         "🌦️"),
            61 or 63 or 65 => ("Rain",            "🌧️"),
            80 or 81 or 82 => ("Rain showers",   "☔"),
            95            => ("Thunderstorm",    "⛈️"),
            _             => ("Unknown",         "🌡️")
        };

        // --- Open-Meteo response DTOs ---
        private class OpenMeteoResponse
        {
            [JsonPropertyName("current_weather")] public CurrentWeatherDto? CurrentWeather { get; set; }
            [JsonPropertyName("hourly")]           public HourlyDto? Hourly { get; set; }
        }

        private class CurrentWeatherDto
        {
            [JsonPropertyName("temperature")]  public double Temperature { get; set; }
            [JsonPropertyName("windspeed")]    public double Windspeed { get; set; }
            [JsonPropertyName("weathercode")] public int Weathercode { get; set; }
        }

        private class HourlyDto
        {
            [JsonPropertyName("relativehumidity_2m")]       public List<int>? RelativeHumidity { get; set; }
            [JsonPropertyName("precipitation_probability")] public List<int>? PrecipitationProbability { get; set; }
        }
    }
}

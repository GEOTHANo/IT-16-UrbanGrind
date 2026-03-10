using System.Text.Json;
using System.Text.Json.Serialization;

namespace IT_15_UrbanGrind.Services
{
    public class LocationService : ILocationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<LocationService> _logger;

        public LocationService(HttpClient httpClient, ILogger<LocationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            // Nominatim requires a descriptive User-Agent
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("UrbanGrind/1.0 (school-project)");
        }

        public async Task<LocationResult?> GetCoordinatesFromAddressAsync(string address)
        {
            try
            {
                string encoded = Uri.EscapeDataString(address);
                string url = $"https://nominatim.openstreetmap.org/search?q={encoded}&format=json&limit=1&countrycodes=ph";

                _logger.LogInformation("Geocoding address: {Address}", address);

                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var results = JsonSerializer.Deserialize<List<NominatimResult>>(json);

                if (results == null || results.Count == 0)
                {
                    _logger.LogWarning("No geocoding results for: {Address}", address);
                    return null;
                }

                var r = results[0];
                return new LocationResult
                {
                    Latitude = decimal.Parse(r.Lat, System.Globalization.CultureInfo.InvariantCulture),
                    Longitude = decimal.Parse(r.Lon, System.Globalization.CultureInfo.InvariantCulture),
                    DisplayName = r.DisplayName
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error geocoding address: {Address}", address);
                return null;
            }
        }

        private class NominatimResult
        {
            [JsonPropertyName("lat")] public string Lat { get; set; } = string.Empty;
            [JsonPropertyName("lon")] public string Lon { get; set; } = string.Empty;
            [JsonPropertyName("display_name")] public string DisplayName { get; set; } = string.Empty;
        }
    }
}

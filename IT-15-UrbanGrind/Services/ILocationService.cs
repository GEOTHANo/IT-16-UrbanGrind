namespace IT_15_UrbanGrind.Services
{
    public interface ILocationService
    {
        /// <summary>Get coordinates (latitude, longitude) from a text address via Nominatim.</summary>
        Task<LocationResult?> GetCoordinatesFromAddressAsync(string address);
    }

    public class LocationResult
    {
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }
}

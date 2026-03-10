using IT_15_UrbanGrind.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class LocationController : Controller
    {
        private readonly ILocationService _locationService;
        private readonly ILogger<LocationController> _logger;

        public LocationController(ILocationService locationService, ILogger<LocationController> logger)
        {
            _locationService = locationService;
            _logger = logger;
        }

        /// <summary>
        /// GET /Location/GetCoordinates?address=...
        /// Called via AJAX when admin types a branch address in the Add/Edit store form.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetCoordinates(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                return Json(new { success = false, message = "Address is required." });

            var result = await _locationService.GetCoordinatesFromAddressAsync(address);

            if (result != null)
            {
                return Json(new
                {
                    success = true,
                    latitude = result.Latitude,
                    longitude = result.Longitude,
                    displayName = result.DisplayName
                });
            }

            return Json(new { success = false, message = "Coordinates not found for this address." });
        }
    }
}

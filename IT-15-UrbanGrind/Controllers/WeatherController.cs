using IT_15_UrbanGrind.Services;
using IT_15_UrbanGrind.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using IT_15_UrbanGrind.ViewModels;

namespace IT_15_UrbanGrind.Controllers
{
    [Authorize]
    public class WeatherController : Controller
    {
        private readonly IWeatherService _weatherService;
        private readonly IWeatherSuggestionService _suggestionService;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WeatherController> _logger;

        public WeatherController(IWeatherService weatherService, IWeatherSuggestionService suggestionService, ApplicationDbContext context, ILogger<WeatherController> logger)
        {
            _weatherService = weatherService;
            _suggestionService = suggestionService;
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Admin-only view to check weather API status
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> TestWeatherAPI()
        {
            var results = new Dictionary<string, object>();
            
            try
            {
                // Test 1: Check if service is registered
                results["ServiceRegistered"] = _weatherService != null;
                
                // Test 2: Test with a known coordinate (Davao City)
                var testWeather = await _weatherService.GetCurrentWeatherAsync(7.0722, 125.6077, "Davao City");
                results["API_Connection"] = testWeather != null;
                
                if (testWeather != null)
                {
                    results["Temperature"] = testWeather.Temperature;
                    results["WeatherDescription"] = testWeather.WeatherDescription;
                    results["API_Response_Time"] = DateTime.Now - testWeather.LastUpdated;
                }
                
                // Test 3: Check database coordinates
                var branchesWithCoords = await _context.Branches
                    .CountAsync(b => b.Latitude != null && b.Longitude != null);
                var totalBranches = await _context.Branches.CountAsync();
                
                results["Branches_With_Coordinates"] = $"{branchesWithCoords}/{totalBranches}";
                
                return Json(new { 
                    success = true, 
                    message = "Weather API Test Results",
                    data = results 
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    success = false, 
                    error = ex.Message,
                    stackTrace = ex.StackTrace 
                });
            }
        }

        [Authorize(Roles = "SuperAdmin,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAllBranchesWeather()
        {
            try
            {
                var weatherData = await _weatherService.GetWeatherForAllBranchesAsync();
                
                // Add branch details
                var branches = await _context.Branches
                    .Include(b => b.ManagerNavigation)
                        .ThenInclude(u => u!.Employee)
                    .Where(b => b.Status == "Active")
                    .ToListAsync();

                var result = branches.Select(b => new
                {
                    branch = new {
                        b.BranchID,
                        b.BranchName,
                        b.Address,
                        b.Latitude,
                        b.Longitude,
                        ManagerName = b.ManagerNavigation?.Employee != null ? 
                            $"{b.ManagerNavigation.Employee.FirstName} {b.ManagerNavigation.Employee.LastName}" : "(No Manager)"
                    },
                    weather = weatherData.ContainsKey(b.BranchName) ? weatherData[b.BranchName] : null
                });

                return Json(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all branches weather");
                return Json(new { error = "Unable to fetch weather data" });
            }
        }
        [Authorize(Roles = "SuperAdmin,Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAdminWeatherCards()
        {
            try
            {
                var branches = await _context.Branches
                    .Where(b => b.Status == "Active")
                    .ToListAsync();

                var viewModels = new List<WeatherCardViewModel>();
                
                foreach (var branch in branches)
                {
                    WeatherResult? weather = null;
                    if (branch.Latitude != null && branch.Longitude != null)
                    {
                        weather = await _weatherService.GetCurrentWeatherAsync(
                            (double)branch.Latitude,
                            (double)branch.Longitude,
                            branch.BranchName
                        );
                    }
                    
                    viewModels.Add(new WeatherCardViewModel
                    {
                        BranchId = branch.BranchID,
                        BranchName = branch.BranchName,
                        Address = branch.Address ?? "No address",
                        Weather = weather,
                        Suggestion = weather != null ? _suggestionService.GetSuggestion(weather, branch.BranchName) : null,
                        IsManager = false,
                        IsHighlighted = false,
                        ShowForecast = true
                    });
                }
                
                return PartialView("_WeatherCardGrid", viewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting admin weather cards");
                return Json(new { error = "Unable to load weather data" });
            }
        }


        [Authorize(Roles = "Manager")]
        [HttpGet]
        public async Task<IActionResult> GetManagerBranchWeather()
        {
            try
            {
                // Get current manager's UserID from claims (since b.Manager links to UserID)
                var userIdClaim = User.FindFirst("UserID");
                if (userIdClaim == null)
                    return Json(new { error = "User context missing (no UserID claim)" });

                int userId = int.Parse(userIdClaim.Value);

                // Find the branch managed by this user
                var managedBranch = await _context.Branches
                    .FirstOrDefaultAsync(b => b.Manager == userId);

                if (managedBranch == null)
                    return Json(new { error = "No branch assigned to your user account" });

                // Get weather for this branch
                var weather = await _weatherService.GetWeatherForBranchAsync(managedBranch.BranchID);

                return Json(new
                {
                    branch = new
                    {
                        managedBranch.BranchID,
                        managedBranch.BranchName,
                        managedBranch.Address,
                        managedBranch.Latitude,
                        managedBranch.Longitude
                    },
                    weather = weather
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting manager branch weather");
                return Json(new { error = "Unable to fetch weather data" });
            }
        }
        [Authorize(Roles = "Manager")]
        [HttpGet]
        public async Task<IActionResult> GetManagerWeatherCards()
        {
            try
            {
                var userIdClaim = User.FindFirst("UserID");
                if (userIdClaim == null)
                    return Json(new { error = "User context missing (no UserID claim)" });

                int userId = int.Parse(userIdClaim.Value);

                var managedBranches = await _context.Branches
                    .Where(b => b.Manager == userId && b.Status == "Active")
                    .ToListAsync();

                if (!managedBranches.Any())
                    return PartialView("_NoBranchesMessage");

                var viewModels = new List<WeatherCardViewModel>();
                foreach (var branch in managedBranches)
                {
                    WeatherResult? weather = null;
                    if (branch.Latitude != null && branch.Longitude != null)
                    {
                        weather = await _weatherService.GetCurrentWeatherAsync(
                            (double)branch.Latitude,
                            (double)branch.Longitude,
                            branch.BranchName
                        );
                    }
                    
                    viewModels.Add(new WeatherCardViewModel
                    {
                        BranchId = branch.BranchID,
                        BranchName = branch.BranchName,
                        Address = branch.Address ?? "No address",
                        Weather = weather,
                        Suggestion = weather != null ? _suggestionService.GetSuggestion(weather, branch.BranchName) : null,
                        IsManager = true,
                        IsHighlighted = managedBranches.Count > 1 && branch.BranchID == managedBranches.First().BranchID,
                        ShowForecast = true
                    });
                }
                
                ViewBag.BranchCount = managedBranches.Count;
                ViewBag.ManagesMultiple = managedBranches.Count > 1;
                
                return PartialView("_ManagerWeatherCards", viewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting manager weather cards");
                return Json(new { error = "Unable to load weather data" });
            }
        }


        [Authorize(Roles = "Employee,Staff,Barista")]
        [HttpGet]
        public async Task<IActionResult> GetEmployeeBranchWeather()
        {
            try
            {
                // Get current employee's ID from claims
                var employeeIdClaim = User.FindFirst("EmployeeID");
                if (employeeIdClaim == null)
                    return Json(new { error = "Employee details missing (no EmployeeID claim)" });

                int employeeId = int.Parse(employeeIdClaim.Value);

                // Get employee's branch
                var employee = await _context.Employees
                    .Include(e => e.BranchNavigation)
                    .FirstOrDefaultAsync(e => e.EmployeeID == employeeId);

                if (employee?.BranchNavigation == null)
                    return Json(new { error = "No branch assigned to your employee record" });

                // Get weather for employee's branch
                var weather = await _weatherService.GetWeatherForBranchAsync(employee.BranchNavigation.BranchID);

                return Json(new
                {
                    branch = new
                    {
                        employee.BranchNavigation.BranchID,
                        employee.BranchNavigation.BranchName,
                        employee.BranchNavigation.Address
                    },
                    weather = weather,
                    employee = new
                    {
                        employee.FirstName,
                        employee.LastName,
                        employee.Position
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting employee branch weather");
                return Json(new { error = "Unable to fetch weather data" });
            }
        }

        /// <summary>
        /// GET /Weather/ForBranch?branchId=1
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ForBranch(int branchId)
        {
            var weather = await _weatherService.GetWeatherForBranchAsync(branchId);
            if (weather == null)
                return Json(new { success = false, message = "Weather unavailable — branch has no coordinates." });

            return Json(new
            {
                success = true,
                locationName = weather.LocationName,
                temperature = weather.Temperature,
                humidity = weather.Humidity,
                windSpeed = weather.WindSpeed,
                description = weather.WeatherDescription,
                icon = weather.WeatherIcon,
                lastUpdated = weather.LastUpdated.ToString("hh:mm tt")
            });
        }

        /// <summary>
        /// GET /Weather/ForMe
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ForMe()
        {
            var employeeIdStr = HttpContext.Session.GetString("EmployeeID");
            if (!int.TryParse(employeeIdStr, out int employeeId))
                return Json(new { success = false, message = "Session invalid (no EmployeeID in session)." });

            var weather = await _weatherService.GetWeatherForEmployeeAsync(employeeId);
            if (weather == null)
                return Json(new { success = false, message = "Weather unavailable — no coordinates for your branch." });

            return Json(new
            {
                success = true,
                locationName = weather.LocationName,
                temperature = weather.Temperature,
                humidity = weather.Humidity,
                windSpeed = weather.WindSpeed,
                description = weather.WeatherDescription,
                icon = weather.WeatherIcon,
                lastUpdated = weather.LastUpdated.ToString("hh:mm tt")
            });
        }
    }
}

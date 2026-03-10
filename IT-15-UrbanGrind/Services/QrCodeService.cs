using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IT_15_UrbanGrind.Services
{
    public class QrCodeService : IQrCodeService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<QrCodeService> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly IConfiguration _config;
        private readonly string _apiKey;
        private readonly string _apiHost;
        private readonly int _qrWidth;

        public QrCodeService(
            HttpClient httpClient,
            ILogger<QrCodeService> logger,
            IWebHostEnvironment env,
            IConfiguration config)
        {
            _httpClient = httpClient;
            _logger = logger;
            _env = env;
            _config = config;

            _apiKey = _config["TextToAnythingApi:ApiKey"] ?? "";
            _apiHost = _config["TextToAnythingApi:ApiHost"] ?? "";
            _qrWidth = int.Parse(_config["TextToAnythingApi:QrWidth"] ?? "250");
        }

        public async Task<byte[]> GenerateQrCodeBytesAsync(int employeeId, int width = 250)
        {
            try
            {
                // Using QRServer API (completely free, reliable alternative to deprecated Google Charts)
                string url = $"https://api.qrserver.com/v1/create-qr-code/?size={width}x{width}&data={employeeId}";
                
                _logger.LogInformation("Calling QR API: {Url}", url);
                
                // Note: No special RapidAPI headers needed for this public API
                var response = await _httpClient.GetAsync(url);
                _logger.LogInformation("QR API Response Status: {StatusCode}", response.StatusCode);
                
                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    _logger.LogError("QR API Error: {Error}", errorBody);
                    throw new Exception($"QR API returned {response.StatusCode}");
                }

                return await response.Content.ReadAsByteArrayAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating QR code for employee {EmployeeId}", employeeId);
                throw;
            }
        }

        public async Task<string> GenerateAndSaveQrCodeAsync(int employeeId)
        {
            try
            {
                var qrBytes = await GenerateQrCodeBytesAsync(employeeId, _qrWidth);

                // Ensure directory exists
                var qrFolder = Path.Combine(_env.WebRootPath, "qrcodes");
                if (!Directory.Exists(qrFolder))
                    Directory.CreateDirectory(qrFolder);

                // Save file
                var fileName = $"emp_{employeeId}.png";
                var filePath = Path.Combine(qrFolder, fileName);
                await File.WriteAllBytesAsync(filePath, qrBytes);

                _logger.LogInformation("QR code saved for employee {EmployeeId} at {Path}",
                    employeeId, filePath);

                // Return relative path
                return $"/qrcodes/{fileName}";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving QR code for employee {EmployeeId}", employeeId);
                throw;
            }
        }

        public string GetQrCodePath(int employeeId)
        {
            return $"/qrcodes/emp_{employeeId}.png";
        }

        public async Task<string> GetQrCodeBase64Async(int employeeId)
        {
            try
            {
                // Check if file exists
                var qrFolder = Path.Combine(_env.WebRootPath, "qrcodes");
                var fileName = $"emp_{employeeId}.png";
                var filePath = Path.Combine(qrFolder, fileName);

                if (File.Exists(filePath))
                {
                    var bytes = await File.ReadAllBytesAsync(filePath);
                    return Convert.ToBase64String(bytes);
                }

                // Generate if doesn't exist
                var qrBytes = await GenerateQrCodeBytesAsync(employeeId, _qrWidth);
                
                // Also save it for future use
                if (!Directory.Exists(qrFolder)) Directory.CreateDirectory(qrFolder);
                await File.WriteAllBytesAsync(filePath, qrBytes);
                
                return Convert.ToBase64String(qrBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting Base64 QR code for employee {EmployeeId}", employeeId);
                return string.Empty;
            }
        }
    }
}

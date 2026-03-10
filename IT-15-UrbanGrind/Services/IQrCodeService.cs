using System;
using System.Threading.Tasks;

namespace IT_15_UrbanGrind.Services
{
    public interface IQrCodeService
    {
        Task<byte[]> GenerateQrCodeBytesAsync(int employeeId, int width = 250);
        Task<string> GenerateAndSaveQrCodeAsync(int employeeId);
        string GetQrCodePath(int employeeId);
        Task<string> GetQrCodeBase64Async(int employeeId);
    }
}

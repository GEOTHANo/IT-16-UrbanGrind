using System.Threading.Tasks;

namespace IT_15_UrbanGrind.Services
{
    public interface IEmailService
    {
        Task<bool> SendNewAccountEmail(string toEmail, string firstName, string username, string password);
        Task<bool> SendPasswordResetConfirmation(string toEmail, string firstName);
    }
}

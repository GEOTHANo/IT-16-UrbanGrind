using Resend;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;
using System;

namespace IT_15_UrbanGrind.Services
{
    public class EmailService : IEmailService
    {
        private readonly IResend _resend;

        public EmailService(IResend resend)
        {
            _resend = resend;
        }

        public async Task<bool> SendNewAccountEmail(string toEmail, string firstName, string username, string password)
        {
            var email = new EmailMessage();
            email.From = "UrbanGrind Account Service <onboarding@resend.dev>";
            email.To.Add(toEmail);
            email.Subject = "Your Account Has Been Created";
            email.HtmlBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                    <h2 style='color: #3D4637;'>Hi {firstName},</h2>
                    <p>An account has been created for you in the system.</p>
                    <div style='background-color: #f9f9f9; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                        <h3 style='margin-top: 0;'>LOGIN CREDENTIALS:</h3>
                        <p><strong>Username:</strong> {username}</p>
                        <p><strong>Password:</strong> {password}</p>
                    </div>
                    <p style='font-size: 12px; color: #666;'>Example: If your last name is Santos and birthdate May 15, 1990<br/>
                    Your password would be: <strong>Santos19900515</strong></p>
                    <p><strong>LOGIN LINK:</strong><br/>
                    <a href='#' style='color: #3D4637; font-weight: bold;'>Login to UrbanGrind</a></p>
                    <p style='background-color: #fff9c4; padding: 10px; border-left: 4px solid #fbc02d;'>
                        <strong>IMPORTANT:</strong> Please change your password immediately after logging in.
                    </p>
                    <p>If you have any questions, contact your administrator.</p>
                    <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;' />
                    <p style='color: #999; font-size: 12px;'>Regards,<br/>System Administrator</p>
                </div>";

            var response = await _resend.EmailSendAsync(email);
            return true;
        }

        public async Task<bool> SendPasswordResetConfirmation(string toEmail, string firstName)
        {
            var email = new EmailMessage();
            email.From = "UrbanGrind Security <security@resend.dev>";
            email.To.Add(toEmail);
            email.Subject = "Your Password Has Been Reset";
            email.HtmlBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                    <h2 style='color: #3D4637;'>Hi {firstName},</h2>
                    <p>Your password has been successfully reset.</p>
                    <p>If you did not request this change, please contact your administrator immediately.</p>
                    <p>For security, no one else can access your account with the old password.</p>
                    <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;' />
                    <p style='color: #999; font-size: 12px;'>Regards,<br/>System Administrator</p>
                </div>";

            await _resend.EmailSendAsync(email);
            return true;
        }
    }
}

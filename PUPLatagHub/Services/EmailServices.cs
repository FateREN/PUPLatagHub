using System.Diagnostics;
using System.Net;
using System.Net.Mail;

namespace PUPLatagHub.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendVerificationCodeAsync(string toEmail, string fullName, string code)
        {
            // Prints the OTP in Visual Studio's Debug Output & console for local testing
            Debug.WriteLine($"[PUP LATAG HUB OTP] Email: {toEmail} | Code: {code}");
            Console.WriteLine($"[PUP LATAG HUB OTP] Email: {toEmail} | Code: {code}");

            var senderEmail = _config["EmailSettings:SenderEmail"];
            var appPassword = _config["EmailSettings:AppPassword"];

            // Skips live SMTP sending until EmailSettings are added to appsettings.json
            if (string.IsNullOrEmpty(senderEmail) || string.IsNullOrEmpty(appPassword))
                return;

            using var smtpClient = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                Credentials = new NetworkCredential(senderEmail, appPassword),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, "PUP Latag Hub Verification"),
                Subject = "Your PUP Latag Hub 6-Digit Verification Code",
                Body = $"Hello {fullName},\n\nYour PUP Latag Hub verification code is: {code}\n\nThis code expires in 3 minutes.",
                IsBodyHtml = false
            };
            mailMessage.To.Add(toEmail);

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
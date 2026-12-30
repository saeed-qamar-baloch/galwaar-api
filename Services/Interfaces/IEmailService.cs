namespace RekhtaBalochi.Services.Interfaces;

public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string htmlBody);
    Task SendPasswordResetAsync(string toEmail, string userName, string resetLink);
}

using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using RekhtaBalochi.Services.Interfaces;

namespace RekhtaBalochi.Services.Implementations;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var smtp   = _config.GetSection("EmailSettings");
        var host   = smtp["Host"]     ?? throw new InvalidOperationException("Email Host not configured.");
        var port   = int.Parse(smtp["Port"] ?? "587");
        var user   = smtp["Username"] ?? throw new InvalidOperationException("Email Username not configured.");
        var pass   = smtp["Password"] ?? throw new InvalidOperationException("Email Password not configured.");
        var from   = smtp["FromEmail"]   ?? user;
        var fromName = smtp["FromName"]  ?? "RekhtaBalochi";
        var useSsl = bool.Parse(smtp["UseSsl"] ?? "false");

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, from));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        using var client = new SmtpClient();
        var secureOption = useSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTlsWhenAvailable;

        await client.ConnectAsync(host, port, secureOption);
        await client.AuthenticateAsync(user, pass);
        await client.SendAsync(message);
        await client.DisconnectAsync(quit: true);

        _logger.LogInformation("Email sent to {Email} — subject: {Subject}", toEmail, subject);
    }

    public async Task SendPasswordResetAsync(string toEmail, string userName, string resetLink)
    {
        var html = $"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            </head>
            <body style="margin:0;padding:0;background:#fdf9ec;font-family:Inter,Arial,sans-serif;">
              <table width="100%" cellpadding="0" cellspacing="0" style="background:#fdf9ec;padding:40px 20px;">
                <tr>
                  <td align="center">
                    <table width="520" cellpadding="0" cellspacing="0"
                           style="background:#fff;border-radius:16px;border:1px solid #f0e8d0;overflow:hidden;box-shadow:0 4px 24px rgba(139,26,53,0.08);">

                      <!-- Header -->
                      <tr>
                        <td style="background:linear-gradient(135deg,#6b1228,#8b1a35);padding:32px 40px;text-align:center;">
                          <p style="margin:0;font-size:28px;">🪶</p>
                          <h1 style="margin:8px 0 0;color:#fff;font-size:22px;font-weight:700;letter-spacing:-0.3px;">
                            RekhtaBalochi
                          </h1>
                        </td>
                      </tr>

                      <!-- Body -->
                      <tr>
                        <td style="padding:36px 40px;">
                          <h2 style="margin:0 0 12px;color:#1a1a1a;font-size:20px;font-weight:700;">
                            Reset your password
                          </h2>
                          <p style="margin:0 0 8px;color:#555;font-size:15px;line-height:1.6;">
                            Hi {userName},
                          </p>
                          <p style="margin:0 0 28px;color:#555;font-size:15px;line-height:1.6;">
                            We received a request to reset the password for your account.
                            Click the button below to choose a new password.
                            This link expires in <strong>1 hour</strong>.
                          </p>

                          <div style="text-align:center;margin-bottom:28px;">
                            <a href="{resetLink}"
                               style="display:inline-block;background:#8b1a35;color:#fff;
                                      text-decoration:none;padding:14px 36px;border-radius:10px;
                                      font-size:15px;font-weight:600;letter-spacing:0.2px;">
                              Reset Password
                            </a>
                          </div>

                          <p style="margin:0 0 6px;color:#888;font-size:13px;">
                            Or copy and paste this URL into your browser:
                          </p>
                          <p style="margin:0 0 24px;word-break:break-all;">
                            <a href="{resetLink}" style="color:#8b1a35;font-size:12px;">{resetLink}</a>
                          </p>

                          <hr style="border:none;border-top:1px solid #f0e8d0;margin:0 0 20px;" />

                          <p style="margin:0;color:#aaa;font-size:12px;line-height:1.6;">
                            If you didn't request a password reset, you can safely ignore this email —
                            your password will not be changed.<br />
                            For security, this link expires in 1 hour.
                          </p>
                        </td>
                      </tr>

                      <!-- Footer -->
                      <tr>
                        <td style="background:#fdf9ec;padding:20px 40px;text-align:center;border-top:1px solid #f0e8d0;">
                          <p style="margin:0;color:#bbb;font-size:11px;">
                            © {DateTime.UtcNow.Year} RekhtaBalochi · Preserving Balochi Literature
                          </p>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;

        await SendAsync(toEmail, "Reset your RekhtaBalochi password", html);
    }
}

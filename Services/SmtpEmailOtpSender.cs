using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Whisk_Bliss.Services;

public sealed class SmtpEmailOtpSender(IConfiguration configuration) : IEmailOtpSender
{
    public async Task SendOtpAsync(
        string emailAddress,
        string code,
        CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.To.Add(MailboxAddress.Parse(emailAddress));
        message.Subject = "Your Whisk & Bliss sign-in code";
        message.Body = new TextPart("plain")
        {
            Text = $"Your sign-in code is {code}. It expires in 5 minutes. If you did not request it, you can ignore this email."
        };

        await SendMessageAsync(message, cancellationToken);
    }

    public async Task SendPasswordResetTokenAsync(
        string emailAddress,
        string token,
        CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.To.Add(MailboxAddress.Parse(emailAddress));
        message.Subject = "Reset your Whisk & Bliss staff password";
        message.Body = new TextPart("plain")
        {
            Text = $"Use this one-time password reset token in the Staff Portal: {token}\n\nIt expires in 15 minutes. If you did not request this reset, you can ignore this email."
        };

        await SendMessageAsync(message, cancellationToken);
    }

    private async Task SendMessageAsync(
        MimeMessage message,
        CancellationToken cancellationToken)
    {
        var host = RequiredSetting("Email:SmtpServer");
        var port = configuration.GetValue<int?>("Email:Port")
            ?? throw new InvalidOperationException("Email:Port is not configured.");
        var username = RequiredSetting("Email:Username");
        var password = RequiredSetting("Email:Password");
        var fromAddress = RequiredSetting("Email:FromAddress");
        var fromName = configuration["Email:FromName"] ?? "Whisk & Bliss";
        message.From.Add(new MailboxAddress(fromName, fromAddress));

        using var smtp = new SmtpClient();
        var socketOptions = port == 465
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        await smtp.ConnectAsync(host, port, socketOptions, cancellationToken);
        await smtp.AuthenticateAsync(username, password, cancellationToken);
        await smtp.SendAsync(message, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);
    }

    private string RequiredSetting(string key) =>
        configuration[key] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Configuration value '{key}' is missing.");
}

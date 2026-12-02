namespace Whisk_Bliss.Services;

public interface IEmailOtpSender
{
    Task SendOtpAsync(string emailAddress, string code, CancellationToken cancellationToken = default);
}

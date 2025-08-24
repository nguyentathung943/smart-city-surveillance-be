using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;
using Microsoft.Extensions.Options;
using SmartCitySurveillance.Models.Options;

namespace SmartCitySurveillance.Core.Services;

public interface IEmailService
{
    Task<ErrorOr<Unit>> SendEmailWithHTMLBodyAsync(string email, string subject, string body);
}

public class SESEmailService : IEmailService
{
    private readonly EmailSettingOptions _settings;
    private readonly IAmazonSimpleEmailService _emailService;

    public SESEmailService(IOptions<EmailSettingOptions> opt, IAmazonSimpleEmailService emailService)
    {
        _settings = opt.Value;
        _emailService = emailService;
    }

    public async Task<ErrorOr<Unit>> SendEmailWithHTMLBodyAsync(string email, string subject, string body)
    {
        try
        {
            var request = new SendEmailRequest()
            {
                Source = _settings.SenderEmail,
                Destination = new()
                {
                    ToAddresses = [email]
                },
                Message = new()
                {
                    Subject = new Content(subject),
                    Body = new()
                    {
                        Html = new Content(body)
                    }
                }
            };

            //await _emailService.SendEmailAsync(request);

            return Unit.Value;

        }
        catch (Exception ex) {
            return Error.Failure(description: ex.Message);
        }
    }
}

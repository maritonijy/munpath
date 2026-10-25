using MunPathProject.Models.EmailVerification;

namespace MunPath.Services.Email;

public interface IEmailQueue
{
    void QueueEmail(string to, string subject, string body);


}

public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}



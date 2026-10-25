using System.Threading.Channels;
using MunPathProject.Models.EmailVerification;
using MunPath.Services.Email;

public class EmailQueueService : IEmailQueue
{
    private readonly Channel<EmailJob> _channel =
        Channel.CreateUnbounded<EmailJob>();

    public void QueueEmail(string to, string subject, string body)
    {
        var job = new EmailJob
        {
            To = to,
            Subject = subject,
            Body = body
        };

        if (!_channel.Writer.TryWrite(job))
        {
            throw new InvalidOperationException("Could not add the email to the queue.");
        }
    }

    public IAsyncEnumerable<EmailJob> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
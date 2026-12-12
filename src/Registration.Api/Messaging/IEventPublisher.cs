using Registration.Contracts.Events;

namespace Registration.Api.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(
        RegistrationEvent registrationEvent,
        CancellationToken cancellationToken = default);
}
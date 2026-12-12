namespace Registration.Contracts.Messaging;

public static class RabbitMqTopology
{
    public const string ExchangeName =
        "registration.events";

    public const string ExchangeType = "topic";

    public const string AuditQueue =
        "registration.audit.queue";

    public const string NotificationQueue =
        "registration.notification.queue";

    public const string CreatedRoutingKey =
        "registration.created";

    public const string CancelledRoutingKey =
        "registration.cancelled";

    public const string BindingKey =
        "registration.*";
}
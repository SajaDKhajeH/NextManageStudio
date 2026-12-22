namespace Studio.Domain.Enums;

public enum SupportTicketStatus
{
    New = 1,
    InReview = 2,
    NeedInfo = 3,
    Fixed = 4,
    Released = 5,
    Closed = 6,
    Rejected = 7,
    Duplicate = 8
}

public enum SupportSeverity
{
    Blocking = 1,
    Workaround = 2,
    Cosmetic = 3
}

public enum SupportSender
{
    Reporter = 1,
    Support = 2
}

public enum SupportNotificationChannel
{
    Off = 0,
    Telegram = 1,
    Eitaa = 2
}

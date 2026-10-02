namespace Studio.Domain.Enums;

public enum ProjectStatuses : byte
{
    Undefined = 0,
    ReadyForWorking = 1,//آماده برای طراحی یا تدوین
    SuccessFinished = 2,
    FailedFinished = 3,
    ReadyForAlbum = 4
}

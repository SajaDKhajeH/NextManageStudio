using FluentValidation;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Common;

public class BaseAbstractValidator<T> : AbstractValidator<T>
{
    protected bool CheckTitleEmpty(string title)
    {
        if (string.IsNullOrEmpty(title))
            return false;
        if (title.Trim().Length == 0)
            return false;

        return true;
    }
    protected bool CheckDate(string birthDate)
    {
        if (!string.IsNullOrEmpty(birthDate))
        {
            var BirthDate = new PersianDate(birthDate);
            if (BirthDate.HasDate && !BirthDate.IsValidDate)
            {
                return false;
            }
        }
        return true;
    }
    protected bool CheckMobile(string mobile)
    {
        if (string.IsNullOrEmpty(mobile))
            return true;
        return mobile.IsValidMobile();
    }
}

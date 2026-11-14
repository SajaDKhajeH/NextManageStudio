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
    protected bool CheckNullableDate(string date)
    {
        if (!string.IsNullOrEmpty(date))
        {
            var Date = new PersianDate(date);
            if (Date.HasDate && !Date.IsValidDate)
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
        return mobile.NormalizeMobile() != null; // APP-205: handlers store the canonical form
    }
}

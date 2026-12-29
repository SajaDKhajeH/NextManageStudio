using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Entities.Help;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Help.Faq;

// Platform admin only (the controller's policy).

public sealed record SaveFaqCategoryCommand(int Id, string Title, bool IsActive) : IRequest<Result<int>>;

public sealed class SaveFaqCategoryCommandValidator : AbstractValidator<SaveFaqCategoryCommand>
{
    public SaveFaqCategoryCommandValidator() => RuleFor(x => x.Title).NotEmpty().WithMessage("نام دسته را بنویسید")
        .MaximumLength(FaqCategory.TitleMaxLength).WithMessage("نام دسته بیش از ۶۰ نویسه است");
}

public sealed class SaveFaqCategoryCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveFaqCategoryCommand, Result<int>>
{
    public Task<Result<int>> Handle(SaveFaqCategoryCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync(FaqRules.Lock, tct);
        var title = request.Title.Trim();
        if (await uow.FaqCategories.AnyAsync(x => x.Id != request.Id && x.Title == title, tct))
            return Result<int>.Conflict("دسته‌ای با همین نام هست");

        var category = request.Id == 0
            ? new FaqCategory { SortOrder = (await uow.FaqCategories.MaxAsync(x => (int?)x.SortOrder, tct) ?? 0) + 1 }
            : await uow.FaqCategories.FirstOrDefaultAsync(x => x.Id == request.Id, tct);
        if (category == null)
            return Result<int>.NotFound("دسته پیدا نشد");
        if (request.Id == 0)
            uow.FaqCategories.Add(category);
        category.Title = title;
        category.IsActive = request.IsActive;

        var saved = await uow.SaveChangesAsync(tct);
        return saved.Success ? Result<int>.Ok(category.Id) : saved.Failed<int>();
    }, ct);
}

public sealed record DeleteFaqCategoryCommand(int Id) : IRequest<Result>;

public sealed class DeleteFaqCategoryCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteFaqCategoryCommand, Result>
{
    public Task<Result> Handle(DeleteFaqCategoryCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync(FaqRules.Lock, tct);
        var category = await uow.FaqCategories.FirstOrDefaultAsync(x => x.Id == request.Id, tct);
        if (category == null)
            return Result.NotFound("دسته پیدا نشد");
        if (await uow.FaqItems.AnyAsync(x => x.CategoryId == request.Id, tct))
            return Result.Conflict("این دسته سوال دارد؛ اول سوال‌ها را به دستهٔ دیگری ببرید یا حذف کنید");
        uow.FaqCategories.Remove(category);
        return await uow.SaveChangesAsync(tct);
    }, ct);
}

/// <summary>The whole new order, first to last.</summary>
public sealed record ReorderFaqCategoriesCommand(List<int> Ids) : IRequest<Result>;

public sealed class ReorderFaqCategoriesCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<ReorderFaqCategoriesCommand, Result>
{
    public Task<Result> Handle(ReorderFaqCategoriesCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync(FaqRules.Lock, tct);
        var rows = await uow.FaqCategories.ToListAsync(tct);
        if (!FaqOrder.IsWhole(request.Ids, rows.Select(x => x.Id)))
            return Result.Conflict(FaqOrder.Changed);
        foreach (var row in rows)
            row.SortOrder = request.Ids.IndexOf(row.Id) + 1;
        return await uow.SaveChangesAsync(tct);
    }, ct);
}

/// <summary>The whole new order of one category, first to last.</summary>
public sealed record ReorderFaqItemsCommand(int CategoryId, List<int> Ids) : IRequest<Result>;

public sealed class ReorderFaqItemsCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<ReorderFaqItemsCommand, Result>
{
    public Task<Result> Handle(ReorderFaqItemsCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync(FaqRules.Lock, tct);
        var rows = await uow.FaqItems.Where(x => x.CategoryId == request.CategoryId).ToListAsync(tct);
        if (!FaqOrder.IsWhole(request.Ids, rows.Select(x => x.Id)))
            return Result.Conflict(FaqOrder.Changed);
        foreach (var row in rows)
            row.SortOrder = request.Ids.IndexOf(row.Id) + 1;
        return await uow.SaveChangesAsync(tct);
    }, ct);
}

internal static class FaqOrder
{
    public const string Changed = "فهرست در این فاصله تغییر کرده است؛ صفحه را تازه کنید";

    /// <summary>The list was read before someone else added or deleted a row: refuse instead of guessing.</summary>
    public static bool IsWhole(List<int> ids, IEnumerable<int> rows) => ids != null && ids.Order().SequenceEqual(rows.Order());
}

/// <param name="TicketId">The user's question this entry is made from, if any.</param>
/// <param name="ReplyToAsker">Also sends the answer to the person who asked.</param>
/// <param name="ReplyRequestId">Chosen by the browser, so a retry does not send the answer twice.</param>
public sealed record SaveFaqItemCommand(int Id, int CategoryId, string Question, string Answer, string Keywords, List<FaqLink> Links,
    bool IsPopular, bool IsActive, long? TicketId = null, bool ReplyToAsker = false, Guid ReplyRequestId = default, string SavedBy = null)
    : IRequest<Result<int>>;

public sealed class SaveFaqItemCommandValidator : AbstractValidator<SaveFaqItemCommand>
{
    public SaveFaqItemCommandValidator()
    {
        RuleFor(x => x.Question).NotEmpty().WithMessage("سوال را بنویسید")
            .MaximumLength(FaqItem.QuestionMaxLength).WithMessage("سوال بیش از ۲۰۰ نویسه است");
        RuleFor(x => x.Answer).NotEmpty().WithMessage("جواب را بنویسید")
            .MaximumLength(FaqItem.AnswerMaxLength).WithMessage("جواب بیش از ۲۰۰۰ نویسه است");
        RuleFor(x => x.Keywords).MaximumLength(FaqItem.KeywordsMaxLength).WithMessage("کلمه‌های هم‌معنی بیش از ۵۰۰ نویسه است");
        RuleFor(x => x.Links).Must(x => x == null || x.Count <= FaqRules.MaxLinks).WithMessage("حداکثر ۴ دکمه برای هر سوال");
        RuleForEach(x => x.Links).Must(x => x != null && !string.IsNullOrWhiteSpace(x.Text) && x.Text.Length <= FaqRules.LinkTextMaxLength)
            .WithMessage("نوشتهٔ هر دکمه لازم است (حداکثر ۸۰ نویسه)");
        RuleForEach(x => x.Links).Must(x => x != null && FaqRules.IsPageUrl(x.Url))
            .WithMessage("نشانی دکمه باید صفحه‌ای از پنل باشد، مثل Products.aspx یا BasicData.aspx?type=85");
        RuleFor(x => x.ReplyRequestId).NotEmpty().When(x => x.ReplyToAsker).WithMessage("درخواست نامعتبر است؛ صفحه را تازه کنید");
    }
}

public sealed class SaveFaqItemCommandHandler(IStudioUnitOfWork uow, ISupportTicketStore tickets, TimeProvider time)
    : IRequestHandler<SaveFaqItemCommand, Result<int>>
{
    public Task<Result<int>> Handle(SaveFaqItemCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync(async tct =>
    {
        await uow.AcquireExclusiveLockAsync(FaqRules.Lock, tct);
        var question = request.Question.Trim();
        if (!await uow.FaqCategories.AnyAsync(x => x.Id == request.CategoryId, tct))
            return Result<int>.Invalid("دستهٔ سوال را انتخاب کنید");
        if (await uow.FaqItems.AnyAsync(x => x.Id != request.Id && x.Question == question, tct))
            return Result<int>.Conflict("همین سوال قبلاً ثبت شده است");

        SupportTicket ticket = null;
        if (request.TicketId is { } ticketId)
        {
            await uow.AcquireExclusiveLockAsync(SupportReply.Lock(ticketId), tct);
            ticket = await tickets.FindAnyTenantAsync(ticketId, tct);
            if (ticket is not { Kind: SupportTicketKind.Question })
                return Result<int>.NotFound("سوال کاربر پیدا نشد");
        }

        var item = request.Id == 0 ? new FaqItem() : await uow.FaqItems.FirstOrDefaultAsync(x => x.Id == request.Id, tct);
        if (item == null)
            return Result<int>.NotFound("سوال پیدا نشد");
        if (item.CategoryId != request.CategoryId)
        {
            var last = await uow.FaqItems.Where(x => x.CategoryId == request.CategoryId).MaxAsync(x => (int?)x.SortOrder, tct) ?? 0;
            item.CategoryId = request.CategoryId;
            item.SortOrder = last + 1;
        }
        if (request.Id == 0)
            uow.FaqItems.Add(item);

        var links = (request.Links ?? []).Select(x => new FaqLink(x.Text.Trim(), x.Url)).ToList();
        item.Question = question;
        item.Answer = request.Answer.Trim();
        item.Keywords = string.IsNullOrWhiteSpace(request.Keywords) ? null : request.Keywords.Trim();
        item.LinksJson = FaqRules.LinksJson(links);
        item.IsPopular = request.IsPopular;
        item.IsActive = request.IsActive;
        item.UpdatedUtc = time.GetUtcNow().UtcDateTime;
        item.UpdatedBy = SupportTicketRules.Limit(request.SavedBy, FaqItem.UserNameMaxLength);

        // Saved first: the question then points to a real id.
        var saved = await uow.SaveChangesAsync(tct);
        if (!saved.Success || ticket == null)
            return saved.Success ? Result<int>.Ok(item.Id) : saved.Failed<int>();

        // The admin is signed in on one studio's domain; these writes belong to the asker's studio.
        uow.UseTenant(ticket.TenantId);
        ticket.FaqItemId = item.Id;
        if (request.ReplyToAsker && !await tickets.MessageExistsAnyTenantAsync(ticket.TenantId, ticket.Id, request.ReplyRequestId, tct))
            SupportReply.AddFromSupport(tickets, ticket, ReplyText(item.Answer, links), false, request.ReplyRequestId, request.SavedBy,
                time.GetUtcNow().UtcDateTime);
        saved = await uow.SaveChangesAsync(tct);
        return saved.Success ? Result<int>.Ok(item.Id) : saved.Failed<int>();
    }, ct);

    /// <summary>The conversation shows plain text, so the buttons become page names.</summary>
    private static string ReplyText(string answer, List<FaqLink> links)
        => links.Count == 0 ? answer : $"{answer}\n\nصفحهٔ مربوط: {string.Join("، ", links.Select(x => x.Text))}";
}

public sealed record DeleteFaqItemCommand(int Id) : IRequest<Result>;

public sealed class DeleteFaqItemCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<DeleteFaqItemCommand, Result>
{
    public async Task<Result> Handle(DeleteFaqItemCommand request, CancellationToken ct)
    {
        var item = await uow.FaqItems.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (item == null)
            return Result.NotFound("سوال پیدا نشد");
        uow.FaqItems.Remove(item);
        return await uow.SaveChangesAsync(ct);
    }
}

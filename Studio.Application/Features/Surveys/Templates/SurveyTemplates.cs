using FluentValidation;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Templates;

public class SurveyVersionDto
{
    public long Id { get; set; }
    public int Number { get; set; }
    public string Name { get; set; }
    public long? ProjectStatusId { get; set; }
    public DateTime CreationTime { get; set; }
    public bool IsPublished { get; set; }
    public List<SurveyQuestionDto> Questions { get; set; } = [];
}

public class SurveyTemplateDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public SurveyTemplateType Type { get; set; }
    public long? ProjectStatusId { get; set; }
    public bool IsActive { get; set; }
    public List<SurveyQuestionDto> DraftQuestions { get; set; } = [];
    public SurveyVersionDto PublishedVersion { get; set; }
    public int VersionCount { get; set; }
    /// <summary>True when the draft differs from the published version (or nothing is published yet).</summary>
    public bool HasUnpublishedChanges { get; set; }
}

// ---------------------------------------------------------------- queries

public record GetSurveyTemplatesQuery : IRequest<List<SurveyTemplateDto>>;

public class GetSurveyTemplatesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetSurveyTemplatesQuery, List<SurveyTemplateDto>>
{
    public async Task<List<SurveyTemplateDto>> Handle(GetSurveyTemplatesQuery request, CancellationToken ct)
    {
        var rows = await uow.SurveyTemplates.AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.Type,
                x.ProjectStatusId,
                PublishedStatusId = (long?)x.PublishedVersion.ProjectStatusId,
                x.IsActive,
                x.DraftQuestionsJson,
                PublishedId = (long?)x.PublishedVersion.Id,
                PublishedNumber = (int?)x.PublishedVersion.Number,
                PublishedName = x.PublishedVersion.Name,
                PublishedTime = (DateTime?)x.PublishedVersion.CreationTime,
                PublishedQuestions = x.PublishedVersion.QuestionsJson,
                VersionCount = x.Versions.Count(v => !v.Deleted)
            }).ToListAsync(ct);

        return rows.Select(x =>
        {
            var draft = SurveyQuestionSerializer.Deserialize(x.DraftQuestionsJson);
            var dto = new SurveyTemplateDto
            {
                Id = x.Id,
                Name = x.Name,
                Type = x.Type,
                ProjectStatusId = x.ProjectStatusId,
                IsActive = x.IsActive,
                DraftQuestions = draft,
                VersionCount = x.VersionCount
            };
            if (x.PublishedId is long id)
            {
                dto.PublishedVersion = new SurveyVersionDto
                {
                    Id = id,
                    Number = x.PublishedNumber ?? 0,
                    Name = x.PublishedName,
                    ProjectStatusId = x.PublishedStatusId ?? x.ProjectStatusId,
                    CreationTime = x.PublishedTime ?? default,
                    IsPublished = true,
                    Questions = SurveyQuestionSerializer.Deserialize(x.PublishedQuestions)
                };
            }
            dto.HasUnpublishedChanges = dto.PublishedVersion is null
                || dto.PublishedVersion.Name != x.Name
                || SurveyQuestionSerializer.Serialize(dto.PublishedVersion.Questions) != SurveyQuestionSerializer.Serialize(draft);
            return dto;
        }).ToList();
    }
}

public record GetSurveyTemplateVersionsQuery(long TemplateId) : IRequest<Result<List<SurveyVersionDto>>>;

public class GetSurveyTemplateVersionsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetSurveyTemplateVersionsQuery, Result<List<SurveyVersionDto>>>
{
    public async Task<Result<List<SurveyVersionDto>>> Handle(GetSurveyTemplateVersionsQuery request, CancellationToken ct)
    {
        var template = await uow.SurveyTemplates.AsNoTracking()
            .Where(x => x.Id == request.TemplateId)
            .Select(x => new { x.PublishedVersionId })
            .FirstOrDefaultAsync(ct);
        if (template is null)
            return Result<List<SurveyVersionDto>>.NotFound("پرسشنامه یافت نشد");

        var versions = await uow.SurveyTemplateVersions.AsNoTracking()
            .Where(x => x.TemplateId == request.TemplateId)
            .OrderByDescending(x => x.Number)
            .Select(x => new { x.Id, x.Number, x.Name, x.ProjectStatusId, x.CreationTime, x.QuestionsJson })
            .ToListAsync(ct);

        return Result<List<SurveyVersionDto>>.Ok(versions.Select(v => new SurveyVersionDto
        {
            Id = v.Id,
            Number = v.Number,
            Name = v.Name,
            ProjectStatusId = v.ProjectStatusId,
            CreationTime = v.CreationTime,
            IsPublished = v.Id == template.PublishedVersionId,
            Questions = SurveyQuestionSerializer.Deserialize(v.QuestionsJson)
        }).ToList());
    }
}

// ---------------------------------------------------------------- save draft

public class SaveSurveyTemplateDraftCommand : IRequest<Result<long>>
{
    /// <summary>Null/0 creates a new template.</summary>
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long? Id { get; set; }
    public string Name { get; set; }
    public SurveyTemplateType Type { get; set; }
    /// <summary>The UI posts select values as strings.</summary>
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long? ProjectStatusId { get; set; }

    private List<SurveyQuestionDto> _questions = [];

    /// <summary>Normalized (trimmed, blank options dropped) on assignment so validation and storage agree.</summary>
    public List<SurveyQuestionDto> Questions
    {
        get => _questions;
        set => _questions = SurveyQuestionSerializer.Normalize(value);
    }
}

public class SaveSurveyTemplateDraftCommandValidator : AbstractValidator<SaveSurveyTemplateDraftCommand>
{
    public SaveSurveyTemplateDraftCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("عنوان پرسشنامه الزامی است")
            .MaximumLength(100).WithMessage("عنوان پرسشنامه نباید بیشتر از 100 کاراکتر باشد");
        // V6 clients send no stage type any more (the project status replaced it); 0 = unspecified is accepted.
        RuleFor(x => x.Type).Must(x => x == 0 || Enum.IsDefined(x));
        RuleFor(x => x.ProjectStatusId).NotNull().GreaterThan(0).WithMessage("وضعیت پروژه الزامی است");
        RuleFor(x => x.Questions).MustBeValidQuestionnaire();
    }
}

public class SaveSurveyTemplateDraftCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<SaveSurveyTemplateDraftCommand, Result<long>>
{
    public async Task<Result<long>> Handle(SaveSurveyTemplateDraftCommand request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        var json = SurveyQuestionSerializer.Serialize(request.Questions);

        var statusOk = await uow.ProjectStatuses.AsNoTracking()
            .AnyAsync(s => s.Id == request.ProjectStatusId && s.Active && s.StepKey != Studio.Domain.Enums.ProjectStatuses.FailedFinished, ct);
        if (!statusOk)
            return Result<long>.Invalid("وضعیت پروژه معتبر نیست");

        SurveyTemplate template;
        if (request.Id is long id and > 0)
        {
            template = await uow.SurveyTemplates.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (template is null)
                return Result<long>.NotFound("پرسشنامه یافت نشد");
            // A published template keeps its status (create another template instead).
            if (template.PublishedVersionId is not null && template.ProjectStatusId != request.ProjectStatusId)
                return Result<long>.Invalid("وضعیت پرسشنامهٔ منتشرشده قابل تغییر نیست؛ پرسشنامهٔ جدید بسازید");
        }
        else
        {
            template = new SurveyTemplate { IsActive = false };
            uow.SurveyTemplates.Add(template);
        }

        template.Name = name;
        template.Type = request.Type == 0 ? (template.Type == 0 ? SurveyTemplateType.Shoot : template.Type) : request.Type;
        template.ProjectStatusId = request.ProjectStatusId;
        template.DraftQuestionsJson = json;

        var res = await uow.SaveChangesAsync(ct);
        return res.Success ? Result<long>.Ok(template.Id) : res.Failed<long>();
    }
}

// ---------------------------------------------------------------- publish

public record PublishSurveyTemplateCommand(long Id) : IRequest<Result<int>>;

public class PublishSurveyTemplateCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<PublishSurveyTemplateCommand, Result<int>>
{
    public Task<Result<int>> Handle(PublishSurveyTemplateCommand request, CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async token =>
        {
            // Serialize concurrent publishes of the same template so version numbers stay gap-free;
            // the unique (TenantId, TemplateId, Number) index is the database-level backstop.
            await uow.AcquireExclusiveLockAsync($"survey-publish-{request.Id}", token);

            var template = await uow.SurveyTemplates.FirstOrDefaultAsync(x => x.Id == request.Id, token);
            if (template is null)
                return Result<int>.NotFound("پرسشنامه یافت نشد");

            if (template.ProjectStatusId is null)
                return Result<int>.Invalid("ابتدا وضعیت پروژه پرسشنامه را مشخص کنید");

            var questions = SurveyQuestionSerializer.Deserialize(template.DraftQuestionsJson);
            var invalid = new SurveyQuestionDtoValidator();
            if (questions.Count == 0 || questions.Count > SurveyQuestionListRules.MaxQuestions
                || questions.Count(q => q.IsOverall) > 1
                || questions.Select(q => q.Id).Distinct().Count() != questions.Count
                || questions.Any(q => !invalid.Validate(q).IsValid))
            {
                return Result<int>.Invalid("پرسشنامه برای انتشار معتبر نیست");
            }

            var published = template.PublishedVersionId is long pid
                ? await uow.SurveyTemplateVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == pid, token)
                : null;
            if (published is not null && published.Name == template.Name
                && published.QuestionsJson == template.DraftQuestionsJson)
            {
                return Result<int>.Conflict("پرسشنامه تغییری برای انتشار ندارد");
            }

            var lastNumber = await uow.SurveyTemplateVersions
                .Where(v => v.TemplateId == template.Id)
                .Select(v => (int?)v.Number)
                .MaxAsync(token) ?? 0;

            var version = new SurveyTemplateVersion
            {
                TemplateId = template.Id,
                Number = lastNumber + 1,
                Name = template.Name,
                ProjectStatusId = template.ProjectStatusId,
                QuestionsJson = template.DraftQuestionsJson
            };
            uow.SurveyTemplateVersions.Add(version);

            // The template row already exists, so EF inserts the version first and then updates the pointer: one save.
            template.PublishedVersion = version;
            template.IsActive = true;

            var res = await uow.SaveChangesAsync(token);
            return res.Success ? Result<int>.Ok(version.Number) : res.Failed<int>();
        }, ct);
}

// ---------------------------------------------------------------- activate / deactivate

public record SetSurveyTemplateActiveCommand(long Id, bool IsActive) : IRequest<Result>;

public class SetSurveyTemplateActiveCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<SetSurveyTemplateActiveCommand, Result>
{
    public async Task<Result> Handle(SetSurveyTemplateActiveCommand request, CancellationToken ct)
    {
        var template = await uow.SurveyTemplates.FirstOrDefaultAsync(x => x.Id == request.Id, ct);
        if (template is null)
            return Result.NotFound("پرسشنامه یافت نشد");

        if (request.IsActive && template.PublishedVersionId is null)
            return Result.Invalid("ابتدا پرسشنامه را منتشر کنید");

        template.IsActive = request.IsActive;
        return await uow.SaveChangesAsync(ct);
    }
}

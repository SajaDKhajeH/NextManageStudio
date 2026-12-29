namespace Studio.Domain.Entities.Help;

// Platform-wide like HelpPage: every studio reads the same questions, only a platform admin edits them.

public class FaqCategory
{
    public const int TitleMaxLength = 60;

    public int Id { get; set; }
    public string Title { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>One "how do I …" question in the user's own words, a short plain-text answer and the pages it leads to.</summary>
public class FaqItem
{
    public const int QuestionMaxLength = 200;
    public const int AnswerMaxLength = 2000;
    public const int KeywordsMaxLength = 500;
    public const int LinksMaxLength = 2000;
    public const int UserNameMaxLength = 200;

    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Question { get; set; }

    /// <summary>Plain text, shown with its line breaks.</summary>
    public string Answer { get; set; }

    /// <summary>Other words users may search with; never shown to them.</summary>
    public string Keywords { get; set; }

    /// <summary>JSON list of {text, url}; url is a page of the staff panel.</summary>
    public string LinksJson { get; set; }

    /// <summary>Shown before the user types anything.</summary>
    public bool IsPopular { get; set; }

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public string UpdatedBy { get; set; }
}

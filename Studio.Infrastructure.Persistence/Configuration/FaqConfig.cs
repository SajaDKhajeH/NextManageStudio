using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Studio.Domain.Entities.Help;

namespace Studio.Infrastructure.Persistence.Configuration;

public class FaqCategoryConfig : IEntityTypeConfiguration<FaqCategory>
{
    public void Configure(EntityTypeBuilder<FaqCategory> entity)
    {
        entity.ToTable("FaqCategory");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Title).HasMaxLength(FaqCategory.TitleMaxLength).IsRequired();
    }
}

public class FaqItemConfig : IEntityTypeConfiguration<FaqItem>
{
    public void Configure(EntityTypeBuilder<FaqItem> entity)
    {
        entity.ToTable("FaqItem");
        entity.HasKey(x => x.Id);
        entity.Property(x => x.Question).HasMaxLength(FaqItem.QuestionMaxLength).IsRequired();
        entity.Property(x => x.Answer).HasMaxLength(FaqItem.AnswerMaxLength).IsRequired();
        entity.Property(x => x.Keywords).HasMaxLength(FaqItem.KeywordsMaxLength);
        entity.Property(x => x.LinksJson).HasMaxLength(FaqItem.LinksMaxLength);
        entity.Property(x => x.UpdatedBy).HasMaxLength(FaqItem.UserNameMaxLength);
        entity.Property(x => x.UpdatedUtc).HasColumnType("datetime2(0)");
        // Not cascading: a category is deleted only once it is empty.
        entity.HasOne<FaqCategory>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

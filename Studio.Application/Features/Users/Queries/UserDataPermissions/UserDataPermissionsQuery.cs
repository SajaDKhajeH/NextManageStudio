using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Queries.UserDataPermissions;

public class UserDataPermissionsQuery : IRequest<Result<List<UserDataPermissionsDto>>>
{
    public long? UserRoleId { get; set; }
    public DataPermissionCategories? PermissionCategory { get; set; }
    public Categories DataCategory
    {
        get
        {
            if (!PermissionCategory.HasValue)
                return Categories.NoCategory;

            switch (PermissionCategory)
            {
                case DataPermissionCategories.ProjectType:
                    return Categories.ProjectType;
                case DataPermissionCategories.ProjectStatus:
                    return Categories.NoCategory;
                case DataPermissionCategories.DesignerSteps:
                    return Categories.DesignerSteps;
                case DataPermissionCategories.EditorSteps:
                    return Categories.EditorSteps;
            case DataPermissionCategories.AlbumSteps:
                return Categories.AlbumSteps;
            default:
                    return Categories.NoCategory;
            }
        }
    }
}


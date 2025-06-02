using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandHandler(IStudioUnitOfWork uow,
    ITenantService tenantService,
    ICurrentUserService currentUserService)
    : IRequestHandler<CreateUserCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateUserCommand request, CancellationToken cancellationToken = default)
    {
        using var transaction = await uow.BeginTransactionAsync();
        try
        {
            var role = await uow.Roles.SingleOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);
            if (role == null)
            {
                await transaction.RollbackAsync();
                return Result<Guid>.Failed("نقش کاربر نامعتبر است!");
            }

            if (!string.IsNullOrEmpty(request.Mobile))
            {
                var isDuplicateMobile = await uow.Users
                    .Where(x => x.Mobile == request.Mobile)
                    .AnyAsync(cancellationToken);

                if (isDuplicateMobile)
                {
                    await transaction.RollbackAsync();
                    return Result<Guid>.Failed("شماره موبایل برای شخصی دیگر در سیستم ذخیره شده!");
                }
            }

            if (!string.IsNullOrEmpty(request.UserName))
            {
                var isDuplicateUserName = await uow.Users
                    .Where(x => x.UserName == request.UserName)
                    .AnyAsync(cancellationToken);

                if (isDuplicateUserName)
                {
                    await transaction.RollbackAsync();
                    return Result<Guid>.Failed("نام کاربری برای شخصی دیگر در سیستم ذخیره شده!");
                }
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                FirstName = request.FirstName,
                LastName = request.LastName,
                Gender = request.Gender,
                UserName = request.UserName,
                Password = request.Password,
                Active = request.Active,
                Address = request.Address,
                Description = request.Desc,
                Mobile = request.Mobile,
                MaxDiscountPriceAllow = request.MaxDiscount,
                Phone = request.Phone
            };
            user.Roles = new List<Role>()
            {
                role
            };
            uow.Users.Add(user);

            if (request.RoleId == (int)Domain.Enums.Roles.Secretary)
            {
                short[] secretaryDefaultRoles =
                {
                    ((short)Domain.Enums.Pages.Dashboard),
                    ((short)Domain.Enums.Pages.Family),
                    ((short)Domain.Enums.Pages.ManageInvoice),
                    ((short)Domain.Enums.Pages.InvoiceStatus),
                    ((short)Domain.Enums.Pages.AddEditInvoice)
                };
                var tenantId = tenantService.CurrentTenant.TenantId;
                var userId = currentUserService.UserId;
                var pages = uow.Pages.Where(x => secretaryDefaultRoles.Contains(x.Id));
                uow.Permissions.AddRange(pages.Select(x => new Domain.Entities.Permissions.Permission
                {
                    TenantId = tenantId,
                    CreationBy = userId,
                    CreationTime = DateTime.Now,
                    PageId = x.Id,
                    UserId = user.Id
                }));
            }

            var res = await uow.SaveChangesAsync(cancellationToken);
            if (!res.Success)
            {
                await transaction.RollbackAsync();
                return res.Failed<Guid>();
            }

            await transaction.CommitAsync();
            return Result<Guid>.Ok(user.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return Result<Guid>.Failed(ex.Message);
        }
    }
}
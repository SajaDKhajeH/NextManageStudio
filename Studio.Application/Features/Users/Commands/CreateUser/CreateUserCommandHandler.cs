using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Users.Commands.CreateUser;

public class CreateUserCommandHandler(IStudioUnitOfWork uow, IPasswordHasher passwordHasher)
    : IRequestHandler<CreateUserCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CreateUserCommand request, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(request.Password)
            && PasswordPolicy.Check(request.Password, request.UserName) is { } rejected)
            return Result<long>.Invalid(rejected);

        await using var transaction = await uow.BeginTransactionAsync(ct);
        try
        {
            if (!string.IsNullOrEmpty(request.Mobile))
            {
                var isDuplicateMobile = await uow.Users
                    .Where(x => x.Mobile == request.Mobile)
                    .AnyAsync(ct);

                if (isDuplicateMobile)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Failed("شماره موبایل برای شخصی دیگر در سیستم ذخیره شده!");
                }
            }

            if (!string.IsNullOrEmpty(request.UserName))
            {
                var isDuplicateUserName = await uow.Users
                    .Where(x => x.UserName == request.UserName)
                    .AnyAsync(ct);

                if (isDuplicateUserName)
                {
                    await transaction.RollbackAsync(ct);
                    return Result<long>.Failed("نام کاربری برای شخصی دیگر در سیستم ذخیره شده!");
                }
            }

            var user = new User
            {
                Id = 0,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Gender = request.Gender,
                UserName = request.UserName,
                // Hashed; a user created without a password gets an unguessable one (cannot log in until it is set).
                Password = passwordHasher.Hash(string.IsNullOrEmpty(request.Password) ? Guid.NewGuid().ToString("N") : request.Password),
                MustChangePassword = !string.IsNullOrEmpty(request.Password),
                Active = request.Active,
                Address = request.Address,
                Description = request.Desc,
                Mobile = request.Mobile,
                MaxDiscountPriceAllow = request.MaxDiscount,
                Phone = request.Phone
            };
            uow.Users.Add(user);

            //if (request.RoleId == (int)Domain.Enums.Roles.Secretary)
            //{
            //    short[] secretaryDefaultRoles =
            //    {
            //        ((short)Domain.Enums.Pages.Dashboard),
            //        ((short)Domain.Enums.Pages.Family),
            //        ((short)Domain.Enums.Pages.ManageInvoice),
            //        ((short)Domain.Enums.Pages.InvoiceStatus),
            //        ((short)Domain.Enums.Pages.AddEditInvoice)
            //    };
            //    var tenantId = tenantService.CurrentTenant.TenantId;
            //    var userId = currentUserService.UserId;
            //    var pages = uow.Pages.Where(x => secretaryDefaultRoles.Contains(x.Id));
            //    uow.Permissions.AddRange(pages.Select(x => new Domain.Entities.Permissions.Permission
            //    {
            //        TenantId = tenantId,
            //        CreationBy = userId,
            //        CreationTime = DateTime.Now,
            //        PageId = x.Id,
            //        UserId = user.Id
            //    }));
            //}

            var res = await uow.SaveChangesAsync(ct);
            if (!res.Success)
            {
                await transaction.RollbackAsync(ct);
                return res.Failed<long>();
            }

            await transaction.CommitAsync(ct);
            return Result<long>.Ok(user.Id);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            return Result<long>.Failed(ex.Message);
        }
    }
}
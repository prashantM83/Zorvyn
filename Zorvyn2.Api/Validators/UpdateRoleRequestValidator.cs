using FluentValidation;
using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.Api.Validators;

public class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("Role must be a valid value (1 = Viewer, 2 = Analyst, 3 = Admin).");
    }
}

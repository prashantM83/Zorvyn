using FluentValidation;
using Zorvyn2.DataContract.DTOs.Users;

namespace Zorvyn2.Api.Validators;

public class UpdateStatusRequestValidator : AbstractValidator<UpdateStatusRequest>
{
    public UpdateStatusRequestValidator()
    {
        RuleFor(x => x.IsActive)
            .NotNull().WithMessage("IsActive is required.");
    }
}

using FluentValidation;
using Zorvyn2.DataContract.DTOs.Records;

namespace Zorvyn2.Api.Validators;

public class RecordFilterRequestValidator : AbstractValidator<RecordFilterRequest>
{
    public RecordFilterRequestValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0).WithMessage("Page must be greater than zero.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("Page size must be between 1 and 100.");

        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate)
            .WithMessage("Start date must be before or equal to end date.")
            .When(x => x.StartDate.HasValue && x.EndDate.HasValue);

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Type must be a valid value (1 = Income, 2 = Expense).")
            .When(x => x.Type.HasValue);
    }
}

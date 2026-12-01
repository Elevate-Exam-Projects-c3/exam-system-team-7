using exam_system.Features.Diplomas.BrowseDiplomas.Orchestrators;
using FluentValidation;

namespace exam_system.Features.Diplomas.BrowseDiplomas.Validators
{
    public class BrowseDiplomasQueryValidator
        : AbstractValidator<BrowseDiplomasOrchestrator>
    {
        public BrowseDiplomasQueryValidator()
        {
            RuleFor(x => x.RequestDto.PageIndex)
                .GreaterThanOrEqualTo(1)
                .WithMessage("Page index must be at least 1.");

            RuleFor(x => x.RequestDto.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("Page size must be between 1 and 100.");
        }
    }
}

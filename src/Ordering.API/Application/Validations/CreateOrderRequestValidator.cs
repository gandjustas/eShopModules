using eShop.Contracts.Ordering;

namespace eShop.Ordering.API.Application.Validations;

internal class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(request => request.UserId).NotEmpty();
        RuleFor(request => request.UserName).NotEmpty();
        RuleFor(request => request.City).NotEmpty();
        RuleFor(request => request.Street).NotEmpty();
        RuleFor(request => request.State).NotEmpty();
        RuleFor(request => request.Country).NotEmpty();
        RuleFor(request => request.ZipCode).NotEmpty();
        RuleFor(request => request.CardNumber).NotEmpty().Length(12, 19);
        RuleFor(request => request.CardHolderName).NotEmpty();
        RuleFor(request => request.CardExpiration).NotEmpty().Must(expiration => expiration >= DateTime.UtcNow).WithMessage("Please specify a valid card expiration date");
        RuleFor(request => request.CardSecurityNumber).NotEmpty().Length(3);
        RuleFor(request => request.CardTypeId).NotEmpty();
        RuleFor(request => request.Items).Must(items => items is { Count: > 0 }).WithMessage("No order items found");
    }
}

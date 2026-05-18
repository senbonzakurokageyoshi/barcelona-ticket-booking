using BookingService.Application.DTOs;
using FluentValidation;

namespace BookingService.Application.Validators;

public class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.EventId)
            .NotEmpty().WithMessage("EventId is required.");

        RuleFor(x => x.Quantity)
            .InclusiveBetween(1, 10).WithMessage("Quantity must be between 1 and 10.");

        RuleFor(x => x.TicketPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Ticket price must be non-negative.");
    }
}

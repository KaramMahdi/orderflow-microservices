using Mapster;
using OrderFlow.Application.Contracts.Payments.Dtos;
using OrderFlow.Domain.Payments;

namespace OrderFlow.Application.Mappings;

/// <summary>The mappings of Payments.</summary>
public sealed class PaymentsMappings : IRegister
{
    /// <inheritdoc />
    public void Register(TypeAdapterConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        // Payment.Amount is a Money built from two columns; AmountValue is the column.
        config.NewConfig<Payment, PaymentDto>()
            .Map(dto => dto.Amount, payment => payment.AmountValue);
        config.NewConfig<PaymentAttempt, PaymentAttemptAdminDto>();
        config.NewConfig<Payment, PaymentAdminDto>()
            .Map(dto => dto.Amount, payment => payment.AmountValue)
            .Map(dto => dto.Attempts, payment => payment.Attempts.OrderBy(attempt => attempt.CreationTime));
    }
}

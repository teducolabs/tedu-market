using Microsoft.Extensions.Options;
using TeduMarket.Application.Payment;

namespace TeduMarket.Infrastructure.Payment;

internal sealed class ConfiguredPaymentAccountProvider(IOptions<PaymentOptions> options) : IPaymentAccountProvider
{
    public PaymentAccount GetAccount()
    {
        var value = options.Value;
        if (string.IsNullOrWhiteSpace(value.BankBin) || string.IsNullOrWhiteSpace(value.AccountNumber))
        {
            throw new InvalidOperationException("Thiếu cấu hình Payment:BankBin hoặc Payment:AccountNumber");
        }

        return new PaymentAccount(value.BankBin, value.AccountNumber, value.AccountName);
    }
}

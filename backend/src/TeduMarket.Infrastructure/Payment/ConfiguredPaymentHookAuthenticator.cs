using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using TeduMarket.Application.Payment;

namespace TeduMarket.Infrastructure.Payment;

internal sealed class ConfiguredPaymentHookAuthenticator(IOptions<PaymentHookOptions> options) : IPaymentHookAuthenticator
{
    public bool IsValid(string? token)
    {
        var expected = options.Value.ApiToken;
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(token))
        {
            return false;
        }

        // Băm cùng độ dài rồi so sánh thời gian cố định để không lộ độ dài hay tiền tố đúng của token.
        return CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(token)), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
    }
}

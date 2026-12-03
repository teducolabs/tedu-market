using Microsoft.Extensions.Options;
using TeduMarket.Application.Revenue;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class ConfiguredDefaultShareRateProvider(IOptions<RevenueOptions> options) : IDefaultShareRateProvider
{
    public int DefaultShareRate => options.Value.DefaultShareRate;
}

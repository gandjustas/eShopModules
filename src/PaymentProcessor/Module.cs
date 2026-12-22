using eShop.Contracts.Payment;
using eShop.PaymentProcessor;
using FusionModules;

[assembly: HostingStartup(typeof(PaymentProcessor.Module))]

namespace PaymentProcessor;

internal sealed class Module : ModuleBase
{
    protected override void ConfigureServices(IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<PaymentOptions>()
            .BindConfiguration(nameof(PaymentOptions));
        builder.Services.AddSingleton<IPaymentService, PaymentService>();
    }
}

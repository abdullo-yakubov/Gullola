using FlowerShop.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace FlowerShop.Tests.Security;

public class OtpCodeTests
{
    [Theory]
    [InlineData("Development", "Mock", true)]
    [InlineData("Production", "Mock", false)]
    [InlineData("Staging", "mock", false)]
    [InlineData("Development", "Eskiz", false)]
    public async Task Fixed_code_is_used_only_for_mock_provider_in_development(string environment, string provider, bool fixedCode)
    {
        using var testDb = new TestDb();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Sms:Provider"] = provider })
            .Build();
        var sms = new CapturingSms();

        await new AuthService(testDb.Db, sms, config, new FakeEnv(environment))
            .SendOtpAsync("+992900000123", CancellationToken.None);

        Assert.Equal(fixedCode, sms.Code == "123456");
        Assert.Matches(@"^\d{6}$", sms.Code);
    }

    private sealed class CapturingSms : ISmsService
    {
        public string Code { get; private set; } = "";

        public Task SendOtpAsync(string phone, string code, CancellationToken ct = default)
        {
            Code = code;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEnv(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

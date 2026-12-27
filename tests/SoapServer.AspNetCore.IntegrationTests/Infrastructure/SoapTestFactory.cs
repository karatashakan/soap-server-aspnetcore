using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SoapServer.AspNetCore.Extensions;
using SoapServer.AspNetCore.IntegrationTests.Services;
using System.ServiceModel;
using System.ServiceModel.Channels;

namespace SoapServer.AspNetCore.IntegrationTests.Infrastructure;

public sealed class SoapTestFactory : IDisposable
{
    private readonly TestServer server;

    public HttpClient Client { get; }

    public SoapTestFactory(SoapEncoderOptions? encoderOptions = null)
    {
        encoderOptions ??= new SoapEncoderOptions
        {
            MessageVersion = MessageVersion.Soap12WSAddressingAugust2004
        };

        var builder = new WebHostBuilder()
            .ConfigureServices(services =>
            {
                services.AddTransient<ITestSoapService, TestSoapService>();
            })
            .Configure(app =>
            {
                app.UseSoapMiddleware<ITestSoapService>(
                    "/soap",
                    encoderOptions);
            });

        server = new TestServer(builder);
        Client = server.CreateClient();
    }

    public void Dispose()
    {
        Client.Dispose();
        server.Dispose();
    }
}

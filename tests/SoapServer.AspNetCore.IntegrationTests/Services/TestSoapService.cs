
using SoapServer.AspNetCore.IntegrationTests.Models;

namespace SoapServer.AspNetCore.IntegrationTests.Services;

public class TestSoapService : ITestSoapService
{
    private static readonly byte[] BinaryPayload =
    [
        0x00, 0x01, 0x02, 0x03,
        0x10, 0x20, 0x30,
        0xFE, 0xFF
    ];

    public Task<TestResponse> SayHello(TestRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Name);

        var response = new TestResponse
        {
            Name = new TestResponseBody
            {
                Value = $"Hello, {request.Name.Value}!"
            }
        };

        return Task.FromResult(response);
    }

    public Task<TestResponse> UploadDocument(TestMtomRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Document);
        ArgumentNullException.ThrowIfNull(request.Document.BinaryData);

        var response = new TestResponse
        {
            Name = new TestResponseBody
            {
                Value = Convert.ToBase64String(request.Document.BinaryData)
            }
        };

        return Task.FromResult(response);
    }

    public Task<TestMtomResponse> DownloadDocument(TestRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = new TestMtomResponse
        {
            Document = new TestMtomDocument
            {
                BinaryData = CreateBinaryPayload()
            }
        };

        return Task.FromResult(response);
    }

    internal static byte[] CreateBinaryPayload()
    {
        return (byte[])BinaryPayload.Clone();
    }
}

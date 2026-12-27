using SoapServer.AspNetCore.IntegrationTests.Models;
using System.ServiceModel;

namespace SoapServer.AspNetCore.IntegrationTests.Services;

[ServiceContract(Namespace = "http://tempuri.org/")]
public interface ITestSoapService
{
    [OperationContract(
        Action = "http://tempuri.org/ITestSoapService/SayHello",
        ReplyAction = "*")]
    Task<TestResponse> SayHello(TestRequest request);

    [OperationContract(
        Action = "http://tempuri.org/ITestSoapService/UploadDocument",
        ReplyAction = "*")]
    Task<TestResponse> UploadDocument(TestMtomRequest request);


    [OperationContract(
        Action = "http://tempuri.org/ITestSoapService/DownloadDocument",
        ReplyAction = "*")]
    Task<TestMtomResponse> DownloadDocument(TestRequest request);

}
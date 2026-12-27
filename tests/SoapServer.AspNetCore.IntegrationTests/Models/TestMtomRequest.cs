
using System.ServiceModel;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.IntegrationTests.Models;

[MessageContract(IsWrapped = false)]
public class TestMtomRequest
{
    [MessageBodyMember(
        Name = "Document",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public TestMtomDocument Document = new();

    public TestMtomRequest()
    {
    }

    public TestMtomRequest(TestMtomDocument document)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
    }
}

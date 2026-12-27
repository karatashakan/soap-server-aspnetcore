
using System.ServiceModel;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.IntegrationTests.Models;

[MessageContract(IsWrapped = false)]
public class TestResponse
{
    [MessageBodyMember(
        Name = "Name",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public TestResponseBody Name = new();

    public TestResponse()
    {
    }

    public TestResponse(TestResponseBody name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
}

[XmlType(Namespace = "http://tempuri.org/")]
public class TestResponseBody
{
    [XmlElement(
        "Value",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public string Value { get; set; } = string.Empty;
}

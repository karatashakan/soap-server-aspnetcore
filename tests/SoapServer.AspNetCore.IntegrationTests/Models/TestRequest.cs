
using System.ServiceModel;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.IntegrationTests.Models;

[MessageContract(IsWrapped = false)]
public class TestRequest
{
    [MessageBodyMember(
        Name = "Name",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public TestRequestBody Name = new();

    public TestRequest()
    {
    }

    public TestRequest(TestRequestBody name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
    }
}

[XmlType(Namespace = "http://tempuri.org/")]
public class TestRequestBody
{
    [XmlElement(
        "Value",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public string Value { get; set; } = string.Empty;
}

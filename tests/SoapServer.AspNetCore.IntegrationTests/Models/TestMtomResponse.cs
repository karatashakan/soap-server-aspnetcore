
using System.ServiceModel;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.IntegrationTests.Models;

[MessageContract(IsWrapped = false)]
public class TestMtomResponse
{
    [MessageBodyMember(
        Name = "Document",
        Namespace = "http://tempuri.org/",
        Order = 0)]
    public TestMtomDocument Document = new();

    public TestMtomResponse()
    {
    }

    public TestMtomResponse(TestMtomDocument document)
    {
        Document = document ?? throw new ArgumentNullException(nameof(document));
    }
}

[XmlType(Namespace = "http://tempuri.org/")]
public class TestMtomDocument
{
    [XmlElement(
        "BinaryData",
        Namespace = "http://tempuri.org/",
        DataType = "base64Binary",
        Order = 0)]
    public byte[] BinaryData { get; set; } = [];
}

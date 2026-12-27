using System.Globalization;
using System.Xml;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.MessageBodyWriter;

public sealed class FaultSoapBodyWriter : BodyWriter
{
    private readonly Exception exception;
    private readonly MessageVersion messageVersion;
    private readonly bool isBuffered;
    private readonly bool includeExceptionDetails;

    /* consts */
    public const string SOAP_12_NS = "http://schemas.xmlsoap.org/wsdl/soap12/";
    public const string SOAP12_ENVELOPE_NS = "http://www.w3.org/2003/05/soap-envelope";

    public FaultSoapBodyWriter(Exception exception, MessageVersion messageVersion, bool isBuffered, bool includeExceptionDetails) 
        : base(isBuffered)
    {
        this.exception = exception;
        this.messageVersion = messageVersion;
        this.includeExceptionDetails = includeExceptionDetails;
    }

    protected override void OnWriteBodyContents(XmlDictionaryWriter writer)
    {
        var faultString = exception.InnerException != null ? exception.InnerException.Message : exception.Message;
        var faultDetail = ExtractFaultDetailsAsXmlElement(exception);
        var defaultCulture = CultureInfo.CurrentCulture;
        var prefix = writer.LookupPrefix(SOAP12_ENVELOPE_NS) ?? "s";

        writer.WriteStartElement(prefix, "Fault", SOAP12_ENVELOPE_NS);

        writer.WriteStartElement(prefix, "Code", SOAP12_ENVELOPE_NS);
        writer.WriteStartElement(prefix, "Value", SOAP12_ENVELOPE_NS);
        writer.WriteString(prefix + ":Receiver");
        writer.WriteEndElement();
        writer.WriteEndElement();

        writer.WriteStartElement(prefix, "Reason", SOAP12_ENVELOPE_NS);
        writer.WriteStartElement(prefix, "Text", SOAP12_ENVELOPE_NS);

        writer.WriteAttributeString("xml", "lang", null, defaultCulture.IetfLanguageTag);
        writer.WriteString(faultString);

        writer.WriteEndElement();
        writer.WriteEndElement();

        if (faultDetail != null)
        {
            writer.WriteStartElement(prefix, "Detail", SOAP12_ENVELOPE_NS);
            faultDetail.WriteTo(writer);
            writer.WriteEndElement();
        }

        writer.WriteEndElement();
    }

    private XmlElement ExtractFaultDetailsAsXmlElement(Exception ex)
    {
        var detailObject = ExtractFaultDetail(ex);

        if (detailObject == null)
        {
            return null;
        }

        using (var ms = new MemoryStream())
        {
            //var memberName = memberInfo.MessageBodyMemberAttribute?.Name ?? memberInfo.Member.Name;
            //var memberNamespace = memberInfo.MessageBodyMemberAttribute?.Namespace ?? serviceNamespace;

            var rootName = detailObject.GetType().Name;
            var xmlNamespace = detailObject.GetType().GetCustomAttribute<XmlTypeAttribute>();

            var _ = new XmlSerializerNamespaces();
            _.Add("ns3", xmlNamespace.Namespace);
            _.Add("xmime", "http://www.w3.org/2005/05/xmlmime");

            var serializer = GetXmlSerializerInstance(detailObject.GetType(), rootName, null);
            //var serializer = new DataContractSerializer(detailObject.GetType());
            serializer.Serialize(ms, detailObject, _);
            //serializer.WriteObject(ms, detailObject);
            ms.Position = 0;

            var nt = new NameTable();
            var imp = new XmlImplementation(nt);

            var doc = new XmlDocument(nt);
            doc.Load(ms);
            //doc.DocumentElement.RemoveAttribute("xsi", "http://www.w3.org/2001/XMLSchema-instance");
            //doc.DocumentElement.RemoveAttribute("xsd", "http://www.w3.org/2001/XMLSchema");
            //doc.DocumentElement.SetAttribute("ns3", "xmlns:ns3", xmlNamespace.Namespace);
            //doc.DocumentElement.SetAttribute("ns3", "xmlns", xmlNamespace.Namespace);
            return doc.DocumentElement;
        }
    }

    private object ExtractFaultDetail(Exception exception)
    {
        try
        {
            var currentException = exception;

            while (currentException != null)
            {
                var type = currentException.GetType();

                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(FaultException<>))
                {
                    var detailInfo = type.GetProperty("Detail");
                    var value = detailInfo?.GetValue(currentException);

                    if (value != null)
                    {
                        return value;
                    }
                }

                currentException = currentException.InnerException;
            }
        }
        catch
        {
            return null;
        }

        return null;
    }

    private XmlSerializer GetXmlSerializerInstance(Type objectType, string? rootName = null, string? rootNamespace = null)
    {
        return new XmlSerializer(
            objectType,
            null,
            null,
            rootName != null ? new XmlRootAttribute(rootName) : null,
            rootNamespace
            );
    }
}

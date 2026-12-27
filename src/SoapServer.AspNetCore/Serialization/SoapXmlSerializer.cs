using System.Xml;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.Serialization;

public class SoapXmlSerializer
{
    public Type ObjectType { get; set; }

    public string RootName { get; set; }

    public string RootNamespace { get; set; } = string.Empty;

    public Stream RequestStream { get; set; }
    public MessageVersion MessageVersion = MessageVersion.Soap12WSAddressingAugust2004;

    private Message? CreatedMessage { get; set; }

    private XmlDictionaryReader? reader { get; set; }

    public SoapXmlSerializer()
    {
    }

    public async Task<object> Deserialize()
    {
        reader = CreateReader();

        CreateMessage();

        RootNamespace = reader.NamespaceURI;

        var _bodyReader = CreatedMessage.GetReaderAtBodyContents();

        RootName = _bodyReader.LocalName;

        XmlSerializer serializer = GetXmlSerializerInstance();

        var result = await Task.Run(() =>
        {
            return serializer.Deserialize(_bodyReader);
        });

        if (result == null)
        {
            throw new InvalidDataException();
        }

        return result;
    }

    private XmlSerializer GetXmlSerializerInstance()
    {
        return new XmlSerializer(
            ObjectType,
            null,
            null,
            new XmlRootAttribute(RootName),
            RootNamespace
            );
    }

    private void CreateMessage()
    {
        CreatedMessage = Message.CreateMessage(reader, int.MaxValue, MessageVersion);
    }

    private XmlDictionaryReader CreateReader()
    {
        return XmlDictionaryReader.CreateTextReader(RequestStream, new XmlDictionaryReaderQuotas() { MaxStringContentLength = int.MaxValue });
    }
}

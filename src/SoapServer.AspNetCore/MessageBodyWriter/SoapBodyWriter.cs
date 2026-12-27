using SoapServer.AspNetCore.Extensions;
using System.Xml;
using System.Xml.Serialization;

namespace SoapServer.AspNetCore.MessageBodyWriter;

internal class SoapBodyWriter : BodyWriter
{
    private readonly string serviceNamespace;
    private readonly object responseObject;

    public SoapBodyWriter(object responseObject, string serviceNamespace) : base(isBuffered: true)
    {
        this.serviceNamespace = serviceNamespace;
        this.responseObject = responseObject;
    }

    private static void WriteStream(XmlDictionaryWriter writer, object value)
    {
        int blockSize = 256;
        int bytesRead = 0;
        byte[] block = new byte[blockSize];
        var stream = (Stream)value;
        stream.Position = 0;

        while (true)
        {
            bytesRead = stream.Read(block, 0, blockSize);
            if (bytesRead > 0)
            {
                writer.WriteBase64(block, 0, bytesRead);
            }
            else
            {
                break;
            }

            if (blockSize < 65536 && bytesRead == blockSize)
            {
                blockSize = blockSize * 16;
                block = new byte[blockSize];
            }
        }
    }

    protected override void OnWriteBodyContents(XmlDictionaryWriter writer)
    {
        Type resultType = responseObject.GetType();
        var xmlRootAttr = resultType.GetTypeInfo().GetCustomAttributes<XmlRootAttribute>().FirstOrDefault();
        var messageContractAttribute = resultType.GetTypeInfo().GetCustomAttribute<MessageContractAttribute>();

        //var xmlName = "sendDocumentResponse";
        //var xmlNs = "http://gib.gov.tr/vedop3/eFatura";

        var memberInformation = resultType.GetMembersWithAttribute<MessageBodyMemberAttribute>().Select(mi => new
        {
            Member = mi,
            MessageBodyMemberAttribute = mi.GetCustomAttribute<MessageBodyMemberAttribute>()
        }).OrderBy(x => x.MessageBodyMemberAttribute?.Order ?? 0);

        foreach (var memberInfo in memberInformation)
        {
            var memberType = memberInfo.Member.GetPropertyOrFieldType();
            var memberValue = memberInfo.Member.GetPropertyOrFieldValue(responseObject);

            var memberName = memberInfo.MessageBodyMemberAttribute?.Name ?? memberInfo.Member.Name;
            var memberNamespace = memberInfo.MessageBodyMemberAttribute?.Namespace ?? serviceNamespace;

            var serializer = GetXmlSerializerInstance(memberType, memberName, memberNamespace);

            if (memberValue is Stream)
            {
                writer.WriteStartElement(memberName, serviceNamespace);

                WriteStream(writer, memberValue);

                writer.WriteEndElement();
            }
            else
            {
                serializer.Serialize(writer, memberValue);
            }
        }


        //var serializer = GetXmlSerializerInstance(resultType, "sendDocumentResponse", "http://gib.gov.tr/vedop3/eFatura");
        //serializer.Serialize(writer, responseObject);
    }

    private XmlSerializer GetXmlSerializerInstance(Type objectType, string rootName, string rootNamespace)
    {
        return new XmlSerializer(
            objectType,
            null,
            null,
            new XmlRootAttribute(rootName),
            rootNamespace
            );
    }
}

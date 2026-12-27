using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SoapServer.AspNetCore.Description;
using System.Net;
using System.Net.Http.Headers;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;

namespace SoapServer.AspNetCore;

public class SoapMiddleware<T> where T : class
{
    private readonly ILogger<SoapMiddleware<T>> logger;
    private readonly RequestDelegate _next;
    private readonly string url;
    private readonly SoapEncoderOptions encoderOptions;
    private readonly ServiceDescription _service;

    public SoapMiddleware(ILogger<SoapMiddleware<T>> logger, RequestDelegate next, string url, SoapEncoderOptions encoderOptions)
    {
        this.logger = logger;
        _next = next;
        this.url = url;
        this.encoderOptions = encoderOptions;
        _service = new ServiceDescription(typeof(T));
    }

    public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        if (!context.Request.Path.Equals(url))
        {
            await _next(context);
            return;
        }

        if (HttpMethods.IsGet(context.Request.Method))
        {
            // Output WSDL file
            context.Response.StatusCode = (int)HttpStatusCode.OK;
            context.Response.ContentType = "application/json";
            //await context.Response.WriteAsync(JsonSerializer.Serialize(new string[] { "Test 1", "Test 2" }));

            using var ms = new MemoryStream();
            XmlWriter writer = XmlWriter.Create(ms, new XmlWriterSettings() { Encoding = Encoding.UTF8 });
            XmlDictionaryWriter dictionaryWriter = XmlDictionaryWriter.CreateDictionaryWriter(writer);

            dictionaryWriter.Flush();

            await context.Response.WriteAsync(Encoding.UTF8.GetString(ms.ToArray()));
            return;
        }

        if (!HttpMethods.IsPost(context.Request.Method))
        {
            await _next(context);
            return;
        }

        // Process post operation
        Message responseMessage;

        try
        {
            // Prepare OperationDescription object
            MediaTypeHeaderValue contentType = MediaTypeHeaderValue.Parse(context.Request.ContentType);

            var action = encoderOptions.MessageVersion.Envelope == EnvelopeVersion.Soap12 ? GetParameter(contentType, "action")
                : GetSoap11Action(context);

            OperationDescription operation = ResolveOperation(action);

            var result = await ProcessOperation(context, operation, contentType, serviceProvider);

            var bodyWriter = new SoapBodyWriter(result, operation.Contract.Namespace);
            responseMessage = Message.CreateMessage(encoderOptions.MessageVersion, GetReplyAction(operation), bodyWriter);

            //context.Response.ContentType = "application/soap+xml;charset=UTF-8";
            //context.Response.Headers["SOAPAction"] = responseMessage.Headers.Action;
        }
        catch (Exception exception)
        {

            logger.LogError("An error occurred while processing the SOAP request.");

            responseMessage = Message.CreateMessage(
                encoderOptions.MessageVersion, 
                null, 
                new FaultSoapBodyWriter(exception, encoderOptions.MessageVersion, true, encoderOptions.IncludeExceptionDetailsInFaults));

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/soap+xml;charset=UTF-8";
            context.Response.Headers["SOAPAction"] = responseMessage.Headers.Action;


            // Get stack trace for the exception with source file information
            //var st = new System.Diagnostics.StackTrace(exception, true);
            //var frame = st.GetFrame(0);

            //string msg = "An error occurred while processing the SOAP request. \n";

            //msg += exception.Message;
            //if (exception.InnerException != null)
            //{
            //    msg += "Inner exception message: ";
            //    msg += exception.InnerException.Message;
            //}

            //msg += "File: " + frame.GetFileName();
            //msg += "Line: " + frame.GetFileLineNumber();

            //logger.LogCritical(msg);
        }

        using (responseMessage)
        {
            await WriteMessageAsync(context, responseMessage);
        }

        return;
    }

    public void CreateErrorMessage()
    {
    }

    public async Task WriteMessageAsync(HttpContext context, Message message)
    {
        await using var buffer = new MemoryStream();
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true, //can only omit if utf-8,
            Indent = true,
            Encoding = Encoding.UTF8,
            CloseOutput = false,
            CheckCharacters = true
        };

        using (var xmlWriter = XmlWriter.Create(buffer, settings))
        using (var dictionaryWriter = XmlDictionaryWriter.CreateDictionaryWriter(xmlWriter))
        {
            message.WriteMessage(dictionaryWriter);
            dictionaryWriter.Flush();
        }

        var soapBytes = buffer.ToArray();
        context.Response.ContentType = GetSoapContentType(message.Headers.Action);
        context.Response.ContentLength = soapBytes.Length;
        await context.Response.Body.WriteAsync(soapBytes, context.RequestAborted);

        await context.Response.Body.FlushAsync(context.RequestAborted);
        

        //using (var stringWriter = new StringWriter())
        //{
        //    using (var xmlTextWriter = XmlWriter.Create(stringWriter, settings))
        //    {
        //        using var xmlWriter = XmlDictionaryWriter.CreateDictionaryWriter(xmlTextWriter);
        //        message.WriteMessage(xmlWriter);
        //        xmlWriter.WriteEndDocument();
        //        xmlWriter.Flush();
        //    }

        //    var data = stringWriter.ToString();
        //    var soapMessage = Encoding.UTF8.GetBytes(data);

        //    context.Response.ContentLength = soapMessage.Length;

        //    await context.Response.Body.WriteAsync(soapMessage);
        //    await context.Response.Body.FlushAsync();
        //}
    }

    private async Task<object> ProcessOperation(HttpContext context, OperationDescription operation, MediaTypeHeaderValue mainHeaderContentType, IServiceProvider serviceProvider)
    {
        //throw new InvalidDataException("UYUMSUZ DATA");

        if (mainHeaderContentType.MediaType == "multipart/related")
        {
            // TODO: Checking whether content type is a valid content type
        }

        var boundaryValue = GetMultipartBoundary(context.Request);

        if (!string.IsNullOrWhiteSpace(boundaryValue))
        {
            return await ProcessMultipartRequest(context, boundaryValue, operation, serviceProvider);
        }
        else
        {
            return await ProcessRequest(context, operation, serviceProvider);
        }
    }

    public async Task<object> ProcessMultipartRequest(HttpContext context, string boundaryValue, OperationDescription operation, IServiceProvider serviceProvider)
    {
        var testBody = context.Request.Body;

        var multipartReader = new MultipartReader(boundaryValue, context.Request.Body);

        XmlReader mainContent = XmlReader.Create(new MemoryStream());
        XDocument envelopeXmlDocument = new XDocument();

        var soapService = context.RequestServices.GetRequiredService<T>();
        //var soapService = serviceProvider.GetRequiredService(typeof(T));

        while (true)
        {
            var multipartSection = await multipartReader.ReadNextSectionAsync();

            if (multipartSection == null)
            {
                throw new InvalidDataException("Section was null...");
            }

            // TODO: Extract SOAP envelope and reference base64 contents with cid:<xop-filename>

            if (multipartSection.ContentType == null)
            {
                throw new InvalidDataException("Section ContentType was null...");
            }

            var headerValue = MediaTypeHeaderValue.Parse(multipartSection.ContentType.Trim(';'));

            if (headerValue == null)
            {
                throw new InvalidDataException("Header parse error...");
            }

            if (multipartSection.Headers == null)
            {
                throw new InvalidDataException("Invalid headers in multipart section...");
            }

            multipartSection.Headers.TryGetValue("Content-Transfer-Encoding", out var sectionContentTransferEncodingValues);
            var sectionContentTransferEncoding = sectionContentTransferEncodingValues.FirstOrDefault();

            multipartSection.Headers.TryGetValue("Content-ID", out var sectionContentIdValues);
            var sectionContentId = sectionContentIdValues.FirstOrDefault();

            if (headerValue.MediaType == "application/xop+xml")
            {
                XmlReaderSettings xmlReaderSettings = new XmlReaderSettings();
                xmlReaderSettings.Async = true;
                mainContent = XmlReader.Create(multipartSection.Body, xmlReaderSettings);

                envelopeXmlDocument = await XDocument.LoadAsync(mainContent, LoadOptions.None, new CancellationToken());
            }
            else
            {
                logger.LogWarning("Content-ID: " + sectionContentId);

                if (sectionContentId.StartsWith("<") && sectionContentId.EndsWith(">"))
                {
                    sectionContentId = sectionContentId.TrimStart('<');
                    sectionContentId = sectionContentId.TrimEnd('>');
                }

                if (envelopeXmlDocument == null)
                {
                    throw new InvalidDataException("Envelope content was null...");
                }

                var filterIncludeElement = envelopeXmlDocument.Root.XPathSelectElement("//*[local-name()='Include' and @href='cid:" + sectionContentId + "']");

                if (filterIncludeElement == null)
                {
                    throw new ArgumentNullException();
                }

                var ms = new MemoryStream();
                await multipartSection.Body.CopyToAsync(ms);
                ms.Position = 0;
                ms.Seek(0, SeekOrigin.Begin);

                filterIncludeElement.Parent.Value = Convert.ToBase64String(ms.ToArray());
                var serviceType = soapService.GetType();

                //var method = typeof(T).GetMethods().FirstOrDefault(m => m.GetCustomAttribute<OperationContractAttribute>(true)?.Action == operation.SoapAction);

                // Parent class
                var interfaceActionParameter = operation.DispatchMethod.GetParameters().FirstOrDefault();

                // Concrete class of service interface
                Type mainParameterType = interfaceActionParameter.ParameterType;

                // of parent class
                var messageContractAttribute = mainParameterType.GetCustomAttribute<MessageContractAttribute>();

                Type deserializingClass;
                object? unwrappedClassInstance;

                if (messageContractAttribute.IsWrapped == false)
                {
                    List<ConstructorInfo> constructors = mainParameterType.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Where(c => c.GetParameters().Length > 0).ToList();
                    Type wrappedClassType = constructors[0].GetParameters()[0].ParameterType;

                    deserializingClass = wrappedClassType;

                    unwrappedClassInstance = Activator.CreateInstance(
                        wrappedClassType,
                        new object[] { }
                        );
                }
                else
                {
                    deserializingClass = interfaceActionParameter.ParameterType;
                }

                ParameterInfo actionParameter = operation.DispatchMethod.GetParameters().FirstOrDefault();
                string inputParameter = actionParameter.ParameterType.AssemblyQualifiedName;

                var actionParameterName = Type.GetType(inputParameter);

                var envelopeStream = XDocumentToStream(envelopeXmlDocument);

                // XmlSerializer
                var serializer = new SoapXmlSerializer
                {
                    ObjectType = deserializingClass,
                    RequestStream = envelopeStream
                };

                var deserializedObject = await serializer.Deserialize();

                var rootName = serializer.RootName;

                var parentObject = Activator.CreateInstance(mainParameterType);
                FieldInfo field = parentObject.GetType().GetField(serializer.RootName);

                field.SetValue(parentObject, deserializedObject);

                var taskResult = (Task)operation.DispatchMethod.Invoke(soapService, new object[] { parentObject });

                await taskResult;

                var actualTaskResult = taskResult.GetType().GetProperty("Result").GetValue(taskResult);

                return actualTaskResult;
            }
        }
    }

    public async Task<object> ProcessRequest(HttpContext context, OperationDescription operation, IServiceProvider serviceProvider)
    {
        XmlReader mainContent = XmlReader.Create(new MemoryStream());
        XDocument envelopeXmlDocument = new XDocument();

        XmlReaderSettings xmlReaderSettings = new XmlReaderSettings();
        xmlReaderSettings.Async = true;
        mainContent = XmlReader.Create(context.Request.Body, xmlReaderSettings);

        envelopeXmlDocument = await XDocument.LoadAsync(mainContent, LoadOptions.None, new CancellationToken());

        var soapService = serviceProvider.GetRequiredService(typeof(T));

        var serviceType = soapService.GetType();
        var method = typeof(T).GetMethods().FirstOrDefault(m => m.GetCustomAttribute<OperationContractAttribute>(true)?.Action == operation.SoapAction);

        // Parent class
        var interfaceActionParameter = method.GetParameters().FirstOrDefault();

        // Concrete class of service interface
        Type mainParameterType = interfaceActionParameter.ParameterType;

        // of parent class
        var messageContractAttribute = mainParameterType.GetCustomAttribute<MessageContractAttribute>();

        Type deserializingClass;
        object? unwrappedClassInstance;

        if (messageContractAttribute.IsWrapped == false)
        {
            List<ConstructorInfo> constructors = mainParameterType.GetConstructors(BindingFlags.Public | BindingFlags.Instance).Where(c => c.GetParameters().Length > 0).ToList();
            Type wrappedClassType = constructors[0].GetParameters()[0].ParameterType;

            deserializingClass = wrappedClassType;

            unwrappedClassInstance = Activator.CreateInstance(
                wrappedClassType,
                new object[] { }
                );
        }
        else
        {
            deserializingClass = interfaceActionParameter.ParameterType;
        }

        ParameterInfo actionParameter = method.GetParameters().FirstOrDefault();
        string inputParameter = actionParameter.ParameterType.AssemblyQualifiedName;

        var actionParameterName = Type.GetType(inputParameter);

        var defaultNamespace = envelopeXmlDocument.Root.GetDefaultNamespace();

        var envelopeStream = XDocumentToStream(envelopeXmlDocument);

        // XmlSerializer
        var serializer = new SoapXmlSerializer
        {
            ObjectType = deserializingClass,
            RequestStream = envelopeStream,
            MessageVersion = encoderOptions.MessageVersion
        };

        var deserializedObject = await serializer.Deserialize();

        var rootName = serializer.RootName;

        var parentObject = Activator.CreateInstance(mainParameterType);
        FieldInfo field = parentObject.GetType().GetField(serializer.RootName);

        field.SetValue(parentObject, deserializedObject);

        if (method != null)
        {
            var taskResult = (Task)method.Invoke(soapService, new object[] { parentObject });

            await taskResult;

            var actualTaskResult = taskResult.GetType().GetProperty("Result").GetValue(taskResult);

            return actualTaskResult;
        }

        return new object { };
    }

    protected Stream XDocumentToStream(XDocument value)
    {
        MemoryStream sb = new MemoryStream();
        XmlWriterSettings xws = new XmlWriterSettings();
        xws.OmitXmlDeclaration = true;
        xws.Indent = true;

        using (XmlWriter xw = XmlWriter.Create(sb, xws))
        {
            value.Save(xw);
        }

        sb.Position = 0;

        return sb;
    }

    protected Stream XDocumentToFile(XDocument value)
    {
        MemoryStream sb = new MemoryStream();
        XmlWriterSettings xws = new XmlWriterSettings();
        xws.OmitXmlDeclaration = true;
        xws.Indent = true;

        using (XmlWriter xw = XmlWriter.Create(sb, xws))
        {
            value.Save(xw);
        }

        sb.Position = 0;

        return sb;
    }

    private bool IsContentTypeSupported()
    {
        return true;
    }

    private string? GetMultipartBoundary(HttpRequest request)
    {
        if (request.ContentType == null)
        {
            return null;
        }

        var parsedContentType = MediaTypeHeaderValue.Parse(request.ContentType);
        if (parsedContentType.MediaType != "multipart/related")
        {
            return null;
        }

        var boundaryValue = parsedContentType.Parameters.FirstOrDefault(p => p.Name.Equals("boundary", StringComparison.OrdinalIgnoreCase))?.Value;

        if (string.IsNullOrWhiteSpace(boundaryValue))
        {
            return null;
        }

        return boundaryValue.Trim('"');
    }

    private string? GetSoap11Action(HttpContext context) => NormalizeAction(context.Request.Headers["SOAPAction"].FirstOrDefault());

    private static string? GetReplyAction(OperationDescription operation) =>
        string.IsNullOrWhiteSpace(operation.ReplyAction) || operation.ReplyAction == "*"
            ? null : operation.ReplyAction;

    private static string? GetParameter(MediaTypeHeaderValue contentType, string name) =>
        contentType.Parameters.FirstOrDefault(parameter =>
            string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase))?.Value;

    private string? NormalizeAction(string? action)
    {
        if (string.IsNullOrWhiteSpace(action))
            return null;

        action = action.Trim();
        if (action.Length >= 2 && action[0] == '"' && action[^1] == '"')
        {
            action = action[1..^1];
        }

        return action;
    }

    private OperationDescription ResolveOperation(string? action)
    {
        action = NormalizeAction(action);
        if (string.IsNullOrWhiteSpace(action))
            throw new InvalidDataException("SOAP action is missing.");

        return _service.Operations.FirstOrDefault(operation =>
            string.Equals(operation.SoapAction, action, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("No SOAP operation was found for the specified action.");
    }

    private string GetSoapContentType(string? action)
    {
        if (encoderOptions.MessageVersion.Envelope != EnvelopeVersion.Soap12)
            return "text/xml; charset=utf-8";

        var contentType = "application/soap+xml; charset=utf-8";
        if (!string.IsNullOrWhiteSpace(action))
        {
            if (action.Any(char.IsControl))
                throw new InvalidOperationException("SOAP action contains invalid characters.");
            contentType += $"; action=\"{action.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
        }

        return contentType;
    }
}


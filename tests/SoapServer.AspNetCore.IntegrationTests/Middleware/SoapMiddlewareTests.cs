using Microsoft.AspNetCore.WebUtilities;
using SoapServer.AspNetCore.IntegrationTests.Infrastructure;
using SoapServer.AspNetCore.IntegrationTests.Services;
using System.Net;
using System.Net.Http.Headers;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace SoapServer.AspNetCore.IntegrationTests.Middleware;

public class SoapMiddlewareTests
{
    private const string SoapActionPrefix =
        "http://tempuri.org/ITestSoapService/";

    private const string ServiceNamespace =
        "http://tempuri.org/";

    private const string AddressingNamespace =
        "http://www.w3.org/2005/08/addressing";

    private const string Soap12Namespace =
        "http://www.w3.org/2003/05/soap-envelope";

    private const string Soap11Namespace =
        "http://schemas.xmlsoap.org/soap/envelope/";

    private const string XopNamespace =
        "http://www.w3.org/2004/08/xop/include";

    private static SoapEncoderOptions CreateSoap12TextOptions()
    {
        return new SoapEncoderOptions
        {
            MessageVersion = MessageVersion.Soap12WSAddressingAugust2004
        };
    }

    private static SoapEncoderOptions CreateSoap11TextOptions()
    {
        return new SoapEncoderOptions
        {
            MessageVersion = MessageVersion.Soap11
        };
    }

    [Fact]
    public async Task Post_ShouldReturnSuccessfulSoapResponse()
    {
        // Arrange
        using var factory = new SoapTestFactory(
            CreateSoap12TextOptions());

        var action = SoapActionPrefix + "SayHello";

        var soapRequest = $$"""
            <s:Envelope
                xmlns:s="{{Soap12Namespace}}"
                xmlns:a="{{AddressingNamespace}}">
                <s:Header>
                    <a:Action>{{action}}</a:Action>
                </s:Header>
                <s:Body>
                    <Name xmlns="{{ServiceNamespace}}">
                        <Value>Hakan</Value>
                    </Name>
                </s:Body>
            </s:Envelope>
            """;

        using var content = new StringContent(
            soapRequest,
            Encoding.UTF8,
            "application/soap+xml");

        content.Headers.ContentType!.Parameters.Add(
            new NameValueHeaderValue(
                "action",
                $"\"{action}\""));

        // Act
        var response = await factory.Client.PostAsync("/soap", content);
        var responseXml = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.True(
            response.IsSuccessStatusCode,
            $"Status: {(int)response.StatusCode}\nResponse: {responseXml}");

        AssertSoapResponseValue(
            responseXml,
            Soap12Namespace,
            "Hello, Hakan!");
    }

    [Fact]
    public async Task Post_ShouldReturnSuccessfulSoap11Response()
    {
        // Arrange
        using var factory = new SoapTestFactory(
            CreateSoap11TextOptions());

        var action = SoapActionPrefix + "SayHello";

        var soapRequest = $$"""
            <s:Envelope xmlns:s="{{Soap11Namespace}}">
                <s:Body>
                    <Name xmlns="{{ServiceNamespace}}">
                        <Value>Hakan</Value>
                    </Name>
                </s:Body>
            </s:Envelope>
            """;

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/soap");

        request.Content = new StringContent(
            soapRequest,
            Encoding.UTF8,
            "text/xml");

        request.Headers.TryAddWithoutValidation(
            "SOAPAction",
            $"\"{action}\"");

        // Act
        var response = await factory.Client.SendAsync(request);
        var responseXml = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.True(
            response.IsSuccessStatusCode,
            $"Status: {(int)response.StatusCode}\nResponse: {responseXml}");

        AssertSoapResponseValue(
            responseXml,
            Soap11Namespace,
            "Hello, Hakan!");
    }

    private static void AssertSoapResponseValue(
        string responseXml,
        string expectedEnvelopeNamespace,
        string expectedValue)
    {
        var document = XDocument.Parse(responseXml);

        var envelope = document.Root;

        Assert.NotNull(envelope);

        Assert.Equal(
            expectedEnvelopeNamespace,
            envelope.Name.NamespaceName);

        var valueElement = envelope
            .Element(XName.Get("Body", expectedEnvelopeNamespace))?
            .Element(XName.Get("Name", ServiceNamespace))?
            .Element(XName.Get("Value", ServiceNamespace));

        Assert.NotNull(valueElement);
        Assert.Equal(expectedValue, valueElement.Value);
    }
}

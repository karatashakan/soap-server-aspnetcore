# SoapServer.AspNetCore

[![License](https://img.shields.io/github/license/karatashakan/soap-server-aspnetcore?style=flat-square)](https://github.com/karatashakan/soap-server-aspnetcore/blob/main/LICENSE)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)
[![GitHub Stars](https://img.shields.io/github/stars/karatashakan/soap-server-aspnetcore?style=flat-square&logo=github)](https://github.com/karatashakan/soap-server-aspnetcore/stargazers)
[![GitHub Forks](https://img.shields.io/github/forks/karatashakan/soap-server-aspnetcore?style=flat-square&logo=github)](https://github.com/karatashakan/soap-server-aspnetcore/forks)
[![GitHub Issues](https://img.shields.io/github/issues/karatashakan/soap-server-aspnetcore?style=flat-square)](https://github.com/karatashakan/soap-server-aspnetcore/issues)
[![GitHub Last Commit](https://img.shields.io/github/last-commit/karatashakan/soap-server-aspnetcore?style=flat-square)](https://github.com/karatashakan/soap-server-aspnetcore/commits/main)
[![GitHub Repo Size](https://img.shields.io/github/repo-size/karatashakan/soap-server-aspnetcore?style=flat-square)](https://github.com/karatashakan/soap-server-aspnetcore)

**A lightweight SOAP server middleware for ASP.NET Core with SOAP 1.1, SOAP 1.2, WS-Addressing, and MTOM/XOP support.**

SoapServer.AspNetCore enables ASP.NET Core applications to expose SOAP-based web services without requiring a separate WCF server.

It provides SOAP message processing, operation dispatching, XML serialization, and MTOM/XOP message encoding directly through the ASP.NET Core middleware pipeline.

## Features

- **SOAP 1.1 and SOAP 1.2** – Support for both SOAP envelope versions.
- **WS-Addressing** – Support for WCF message addressing versions.
- **MTOM/XOP** – Support for binary attachments using multipart MIME messages and XOP references.
- **ASP.NET Core Middleware** – Integrates directly into the ASP.NET Core request pipeline.
- **WCF Contracts** – Uses familiar service and message contract attributes.
- **XML Serialization** – Supports XML-based SOAP message serialization.
- **Dependency Injection** – Resolves service implementations through ASP.NET Core dependency injection.

## Requirements

- .NET 8.0 or later

## Getting Started

### 1. Register the SOAP Service

Register your service implementation using ASP.NET Core dependency injection.

```csharp
builder.Services.AddScoped<IExampleService, ExampleService>();
```

### 2. Configure the SOAP Middleware

Register the SOAP middleware in the ASP.NET Core request pipeline.

```csharp
app.UseSoapMiddleware<IExampleService>(
    "/api/soap",
    new SoapEncoderOptions
    {
        MessageVersion = MessageVersion.Soap11,
        IncludeExceptionDetailsInFaults = false
    });
```

The middleware resolves the service implementation through dependency injection and dispatches incoming SOAP requests to the corresponding operation.

### 3. Configuration Options

`SoapEncoderOptions` provides the following configuration options:

| Property | Description | Default |
|---|---|---|
| `MessageVersion` | Specifies the SOAP envelope and WS-Addressing version. | `MessageVersion.Soap11` |
| `IncludeExceptionDetailsInFaults` | Controls whether exception details are included in SOAP fault responses. | `false` |

### 4. Define a SOAP Service Contract

Define your service using standard WCF contract attributes.

```csharp
[ServiceContract(Namespace = "http://example.com/service")]
public interface IExampleService
{
    [OperationContract]
    Task<ExampleResponse> Execute(ExampleRequest request);
}
```

Implement the service and register it with the dependency injection container.

### 5. MTOM/XOP Support

SoapServer.AspNetCore supports MTOM/XOP message encoding for SOAP services.

MTOM allows binary data to be transmitted as MIME attachments instead of embedding large binary payloads directly as Base64-encoded XML content.

Supported capabilities include:

- Receiving MTOM-encoded SOAP requests.
- Processing multipart MIME messages.
- Resolving `xop:Include` references.
- Handling binary MIME attachments.
- Generating MTOM-encoded SOAP responses when binary attachments are present.

## Testing

The project includes integration tests covering the basic SOAP request and response flow.

Current test coverage includes:

- Successful SOAP 1.1 request and response.
- Successful SOAP 1.2 request and response.
- SOAP 1.1 `SOAPAction` HTTP header handling.
- SOAP 1.2 `action` Content-Type parameter handling.
- SOAP 1.2 with WS-Addressing August 2004.

Run the integration tests using:

```bash
dotnet test
```

Additional integration tests will be added as the project evolves.

## License

This project is licensed under the [MIT License](LICENSE).
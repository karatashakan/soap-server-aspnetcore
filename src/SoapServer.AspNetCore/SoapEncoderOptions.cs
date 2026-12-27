namespace SoapServer.AspNetCore;

public class SoapEncoderOptions
{
    public MessageVersion MessageVersion { get; set; } = MessageVersion.Soap11;
    public bool IncludeExceptionDetailsInFaults { get; set; }
}

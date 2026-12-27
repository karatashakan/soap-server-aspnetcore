namespace SoapServer.AspNetCore.Description;

public class OperationDescription
{
    public ContractDescription Contract { get; private set; }
    public string SoapAction { get; private set; }
    public string ReplyAction { get; private set; }
    public string Name { get; private set; }
    public MethodInfo DispatchMethod { get; private set; }
    public bool IsOneWay { get; private set; }

    public OperationDescription(ContractDescription contract, MethodInfo operationMethod, OperationContractAttribute contractAttribute)
    {
        Contract = contract;
        SoapAction = contractAttribute.Action ?? $"{contract.Namespace.TrimEnd('/')}/{contract.Name}/{Name}";
        ReplyAction = contractAttribute.ReplyAction;
        Name = contractAttribute.Name ?? operationMethod.Name;
        DispatchMethod = operationMethod;
        IsOneWay = contractAttribute.IsOneWay;
    }
}

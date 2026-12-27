namespace SoapServer.AspNetCore.Description;

public class ServiceDescription
{
    public Type ServiceType { get; private set; }
    public IEnumerable<ContractDescription> Contracts { get; private set; }
    public IEnumerable<OperationDescription> Operations => Contracts.SelectMany(c => c.Operations);

    public ServiceDescription(Type serviceType)
    {
        ServiceType = serviceType;
        var contracts = new List<ContractDescription>();

        foreach (var serviceContract in serviceType.GetTypeInfo().GetCustomAttributes<ServiceContractAttribute>())
        {
            contracts.Add(new ContractDescription(this, serviceType, serviceContract));
        }

        Contracts = contracts;
    }
}

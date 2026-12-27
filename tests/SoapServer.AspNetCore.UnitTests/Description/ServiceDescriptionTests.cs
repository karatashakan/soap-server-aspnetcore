using SoapServer.AspNetCore.Description;
using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Text;
using System.Threading.Tasks;

namespace SoapServer.AspNetCore.UnitTests.Description;
public class ServiceDescriptionTests
{
    [Fact]
    public void Constructor_ShouldSetServiceType()
    {
        // Arrange
        var serviceType = typeof(TestService);

        // Act
        var description = new ServiceDescription(serviceType);

        // Assert
        Assert.Equal(serviceType, description.ServiceType);
    }

    [Fact]
    public void Constructor_ShouldDiscoverServiceContract()
    {
        // Arrange
        var serviceType = typeof(TestService);

        // Act
        var description = new ServiceDescription(serviceType);

        // Assert
        var contract = Assert.Single(description.Contracts);

        Assert.Equal("TestService", contract.Name);
        Assert.Equal("http://tempuri.org/", contract.Namespace);
        Assert.Equal(serviceType, contract.ContractType);
    }

    [ServiceContract]
    private class TestService
    {
        [OperationContract]
        public void TestOperation()
        {
        }
    }
}
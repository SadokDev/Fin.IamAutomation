using Fintech.IamAutomation.Configuration;

namespace Fintech.IamAutomation.Tests.Infrastructure;

public sealed class FakeKeycloakClientSecretProvider
    : IKeycloakClientSecretProvider
{
    private readonly string _secret;

    public FakeKeycloakClientSecretProvider(string secret)
    {
        _secret = secret;
    }

    public string GetClientSecret()
    {
        return _secret;
    }
}
namespace Fintech.IamAutomation.Configuration;

public interface IKeycloakClientSecretProvider
{
    string GetClientSecret();
}
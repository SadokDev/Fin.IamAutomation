namespace Fintech.IamAutomation.Configuration;

public sealed class FileKeycloakClientSecretProvider
    : IKeycloakClientSecretProvider
{
    private readonly string _filePath;

    public FileKeycloakClientSecretProvider(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException(
                "Secret file path is required.",
                nameof(filePath));

        _filePath = filePath;
    }

    public string GetClientSecret()
    {
        if (!File.Exists(_filePath))
            throw new FileNotFoundException(
                "Keycloak ClientSecret file was not found.",
                _filePath);

        var secret = File.ReadAllText(_filePath)
            .TrimEnd('\r', '\n');

        if (string.IsNullOrWhiteSpace(secret))
            throw new InvalidOperationException(
                "Keycloak ClientSecret file is empty.");

        return secret;
    }
}
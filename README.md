# Fintech.IamAutomation

**A .NET 10-based Identity and Access Management automation service.**

## Overview

Fintech.IamAutomation is a containerized Identity and Access Management automation service built with .NET 10.

It integrates Keycloak for OAuth 2.0 machine-to-machine authentication and administration operations, while HashiCorp Vault and Vault Agent support secure client credential management.

The application also implements access token lifecycle management and periodic background monitoring of Keycloak administration endpoints.

## Key Features

- **OAuth 2.0 Client Credentials:** Machine-to-machine authentication with Keycloak.
- **Access Token Management:** In-memory token caching, expiration handling, and automatic renewal.
- **Concurrent Access Protection:** SemaphoreSlim-based synchronization to prevent redundant token requests.
- **Keycloak Administration:** Authenticated access to the Keycloak Admin REST API.
- **Background Monitoring:** Periodic monitoring using .NET BackgroundService.
- **Secure Secrets Management:** Integration with HashiCorp Vault and Vault Agent.
- **Dependency Injection:** Modular service registration and separation of responsibilities.
- **Unit Testing:** Automated tests using xUnit and test doubles.
- **Containerization:** Docker-based application deployment.

## Architecture

Fintech.IamAutomation follows a modular architecture based on separation of responsibilities and dependency injection.

The application is organized into the following components:

- **Authentication:** Handles OAuth 2.0 token acquisition, in-memory caching, expiration, and renewal.
- **Administration:** Provides authenticated communication with the Keycloak Admin REST API.
- **Configuration:** Manages application options and client secret retrieval through an abstraction layer.
- **Monitoring:** Implements periodic background monitoring using .NET BackgroundService.
- **Tests:** Validates authentication, administration, and monitoring behavior through automated unit tests.

The application interacts with Keycloak for identity and access management operations, while HashiCorp Vault and Vault Agent support secure client credential management.

### High-Level Architecture

The following diagram illustrates the main application components and the logical flow of secret delivery and authentication.

```mermaid
flowchart TB
    subgraph APP["Fintech.IamAutomation — .NET 10"]
        MON["KeycloakMonitoringService<br/>BackgroundService"]
        ADMIN["KeycloakAdminClient<br/>Administration"]
        TOKEN["KeycloakTokenProvider<br/>Authentication"]
        SECRET["FileKeycloakClientSecretProvider<br/>Secret Provider"]

        MON --> ADMIN
        ADMIN --> TOKEN
        TOKEN --> SECRET
    end

    subgraph INFRA["Infrastructure"]
        KC["Keycloak<br/>Identity and Access Management"]
        VAULT["HashiCorp Vault"]
        AGENT["Vault Agent"]

        VAULT --> AGENT
    end

    AGENT -->|"Rendered client secret"| SECRET
    TOKEN -->|"OAuth2 Client Credentials"| KC
    ADMIN -->|"Authenticated Admin REST API"| KC
```
## Technology Stack

### Core Technologies

| Technology | Purpose |
|---|---|
| C# / .NET 10 | Application development and background processing |
| Keycloak 26.4.0 | Identity and Access Management |
| HashiCorp Vault | Secure secrets management |
| Vault Agent | Secret rendering and delivery |
| Docker / Docker Compose | Containerization and infrastructure orchestration |
| Colima | Local container runtime |

### Development and Testing

| Technology | Purpose |
|---|---|
| JetBrains Rider | Development environment |
| xUnit | Unit testing |
| Coverlet | Code coverage collection |
| Git / GitHub | Version control and repository hosting |

### Security and Code Quality

| Tool | Purpose |
|---|---|
| SonarQube | Static code analysis and quality assessment |
| OWASP ZAP | Passive application security analysis |
| Trivy | Container image and dependency vulnerability scanning |
| Gitleaks | Secret detection in source code and Git history |

## Prerequisites

The following tools and components are required to build and run the application:

- **.NET 10 SDK** — Application development and execution.
- **Docker** — Container runtime.
- **Docker Compose** — Application and infrastructure orchestration.
- **Keycloak** — Identity and Access Management server.
- **HashiCorp Vault** — Secure client credential management.
- **Vault Agent** — Client secret delivery to the application.

For local container execution, Colima can be used as the Docker-compatible container runtime.

A configured Keycloak realm and confidential client are required for OAuth 2.0 Client Credentials authentication.

Vault and Vault Agent must be configured to make the required client secret available to the application.

## Build and Deployment

### Docker Image

The application uses a multi-stage Docker build:

- **Build stage:** Restores NuGet dependencies and publishes the application using the .NET 10 SDK.
- **Runtime stage:** Executes the published application using the lightweight .NET 10 runtime image.

The final container runs under a non-root user to reduce its execution privileges.

### Docker Compose

Docker Compose is used to build and deploy the application container.

Before starting the application, the required external Docker network and secrets volume must be available. The secrets infrastructure must also make the client credential accessible to the application.

Build the application image:

```bash
docker-compose build
```

Start the application:

```bash
docker-compose up -d
```

Check the container status:

```bash
docker ps
```

View application logs:

```bash
docker-compose logs -f fintech-iamautomation
```

The application retrieves its Keycloak client credential from a read-only Docker volume populated by the secrets infrastructure.

## OAuth 2.0 Authentication

The application uses the OAuth 2.0 Client Credentials grant to authenticate with Keycloak.

This flow is designed for machine-to-machine communication, where the application authenticates using its client credentials rather than an end-user identity.

The authentication process involves the following steps:

1. The application retrieves the client secret through the secret provider.
2. The application sends an OAuth 2.0 Client Credentials request to Keycloak.
3. Keycloak validates the client authentication request.
4. Keycloak returns an access token and its expiration information.
5. The application uses the access token to authenticate subsequent administration requests.

### Authentication Flow

```mermaid
sequenceDiagram
    autonumber
    participant App as .NET Application
    participant Admin as KeycloakAdminClient
    participant Token as KeycloakTokenProvider
    participant Secret as Secret Provider
    participant KC as Keycloak

    App->>Admin: GetUsersAsync()
    Admin->>Token: GetAccessTokenAsync()
    Token->>Secret: GetClientSecret()
    Secret-->>Token: Client Secret

    Token->>KC: POST /realms/{realm}/protocol/openid-connect/token
    KC-->>Token: Access Token + expires_in
    Token-->>Admin: Access Token

    Admin->>KC: GET /admin/realms/{realm}/users
    KC-->>Admin: Users Response
    Admin-->>App: User Information
```
> Note: The diagram illustrates the token acquisition path when no valid cached token is available. Subsequent requests reuse the cached access token until it approaches expiration.

## Access Token Lifecycle Management

The application implements an in-memory access token caching mechanism to minimize unnecessary authentication requests to Keycloak.

The token provider manages the token lifecycle through:

- **Token Caching:** Reuse of previously acquired access tokens.
- **Expiration Management:** Validation based on the expiration information returned by Keycloak.
- **Automatic Renewal:** Acquisition of a new token when the cached token is missing or approaching expiration.
- **Concurrent Access Protection:** Synchronization of token acquisition operations to prevent redundant authentication requests.
- **Shared Token Management:** A singleton token provider makes the cached token available across application services.

A 30-second safety margin is applied before token expiration to reduce the risk of using an expired access token.

## Keycloak Administration API

The application integrates with the Keycloak Admin REST API to retrieve user information from a configured realm.

The `KeycloakAdminClient` component is responsible for:

- Obtaining an access token from the token provider.
- Sending authenticated HTTP requests using Bearer token authentication.
- Communicating with Keycloak administration endpoints.
- Processing API responses and returning user information.

The implementation uses `IHttpClientFactory` to manage HTTP client instances and integrates with the application's dependency injection container.

Authentication and administration responsibilities are kept separate to improve modularity and maintainability.

## Background Monitoring

The application uses .NET BackgroundService to periodically monitor Keycloak administration operations.

The monitoring service:

- Retrieves user information through the Keycloak Admin API.
- Logs successful operations and the number of retrieved users.
- Handles operational exceptions without terminating the monitoring loop.
- Supports graceful cancellation during application shutdown.

The monitoring interval is configurable through application settings.

## Unit Testing

The project includes automated unit tests using xUnit.

The test suite covers the main application components:

- Keycloak authentication and token management.
- Keycloak administration API interactions.
- Background monitoring behavior.
- Error handling and token lifecycle scenarios.

Test dependencies are isolated using test doubles, including fake HTTP handlers and service implementations.

**Test Results:** 25 unit tests passed.

## Code Quality and Security Analysis

Several complementary tools were used to assess code quality and identify potential security issues.

### SonarQube

SonarQube was used to perform static code analysis and evaluate code quality.

**Results:**
- Quality Gate: Passed.
- Code Coverage: 67.3%.
- Security Issues: 0.
- Reliability Issues: 0.
- Maintainability Issues: 1.

### OWASP ZAP

OWASP ZAP 2.17.1 was used to perform passive security analysis against the Keycloak environment.

The historical analysis reported:

- High: 0.
- Medium: 4.
- Low: 13.
- Informational: 1.

The Medium alerts primarily concerned Content Security Policy headers in the Keycloak administration console, while the Low alerts related to timestamp disclosures in JavaScript resources.

These findings were reviewed as security observations and were not interpreted as confirmed vulnerabilities in the application itself.

The results represent the historical scan. A subsequent empty ZAP session did not establish that the original findings had been resolved.

### Trivy

Trivy was used to assess the application Docker image for known vulnerabilities.

The scan identified vulnerabilities in operating system packages from the Ubuntu 24.04 base environment.

**Results:**
- 40 vulnerability occurrences.
- 35 Medium.
- 5 Low.
- 0 High.
- 0 Critical.
- No vulnerabilities detected in the two scanned .NET dependency targets.

The findings concern operating system packages rather than the scanned .NET dependency targets. Operating system packages and application dependencies have different maintenance and update lifecycles.

The results represent a snapshot of the image and vulnerability database at the time of analysis. The reported occurrences do not necessarily represent distinct CVEs.

## Security Considerations

Security is considered throughout the application architecture and deployment process.

The project incorporates several security practices:

- **OAuth 2.0:** Machine-to-machine authentication through Keycloak.
- **Secret Management:** Client credentials are provided through HashiCorp Vault and Vault Agent.
- **Restricted Container Privileges:** The application container runs as a non-root user.
- **Read-Only Secret Access:** The application accesses the rendered client secret through a read-only Docker volume.
- **Token Handling:** Access tokens are cached in memory and managed according to their expiration.
- **Configuration Validation:** Application options are validated during startup.
- **Error Handling:** Authentication failures and invalid token responses are handled through dedicated exception types, while operational failures are logged.

These measures contribute to reducing credential exposure and improving the security and maintainability of the application.

## Known Limitations and Future Improvements

The current implementation focuses on a lightweight, single-instance IAM automation service.

Potential areas for future improvement include:

- **Distributed Token Management:** Evaluate distributed caching if the application evolves towards a multi-instance deployment.
- **Observability:** Extend monitoring with metrics and centralized observability solutions.
- **Automated Security Validation:** Integrate security analysis tools into a continuous integration pipeline.
- **Container Security:** Regularly review and update base images and operating system dependencies.
- **Integration Testing:** Extend automated testing with dedicated Keycloak integration test scenarios.

These improvements represent potential evolution paths rather than features currently implemented.

## Conclusion

Fintech.IamAutomation demonstrates the integration of .NET 10, Keycloak, and HashiCorp Vault in a containerized Identity and Access Management automation solution.

The project combines secure machine-to-machine authentication, automated token management, Keycloak administration, and background monitoring while applying software engineering and security best practices.

It also provides a practical foundation for exploring IAM architecture, secrets management, and DevSecOps practices in a modern .NET environment.
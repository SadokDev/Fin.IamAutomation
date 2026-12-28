# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Fintech.IamAutomation.sln ./
COPY src/Fintech.IamAutomation/Fintech.IamAutomation.csproj src/Fintech.IamAutomation/

RUN dotnet restore src/Fintech.IamAutomation/Fintech.IamAutomation.csproj

COPY . .

RUN dotnet publish src/Fintech.IamAutomation/Fintech.IamAutomation.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

USER 100:1000

ENTRYPOINT ["dotnet", "Fintech.IamAutomation.dll"]

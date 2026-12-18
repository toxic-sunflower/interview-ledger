FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY source/Ledger.Backend.Api/Ledger.Backend.Api.csproj source/Ledger.Backend.Api/
COPY source/Ledger.Backend.Core/Ledger.Backend.Core.csproj source/Ledger.Backend.Core/
COPY source/Ledger.Backend.Domain/Ledger.Backend.Domain.csproj source/Ledger.Backend.Domain/
RUN dotnet restore source/Ledger.Backend.Api/Ledger.Backend.Api.csproj
COPY . .
RUN dotnet publish source/Ledger.Backend.Api/Ledger.Backend.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ledger.Backend.Api.dll"]

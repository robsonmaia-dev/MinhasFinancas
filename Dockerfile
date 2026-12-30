FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["MinhasFinancas.Dominio/MinhasFinancas.Dominio.csproj", "MinhasFinancas.Dominio/"]
COPY ["MinhasFinancas.Aplicacao/MinhasFinancas.Aplicacao.csproj", "MinhasFinancas.Aplicacao/"]
COPY ["MinhasFinancas.Infraestrutura/MinhasFinancas.Infraestrutura.csproj", "MinhasFinancas.Infraestrutura/"]
COPY ["MinhasFinancas.Api/MinhasFinancas.Api.csproj", "MinhasFinancas.Api/"]

RUN dotnet restore "MinhasFinancas.Api/MinhasFinancas.Api.csproj"

COPY ["MinhasFinancas.Dominio/", "MinhasFinancas.Dominio/"]
COPY ["MinhasFinancas.Aplicacao/", "MinhasFinancas.Aplicacao/"]
COPY ["MinhasFinancas.Infraestrutura/", "MinhasFinancas.Infraestrutura/"]
COPY ["MinhasFinancas.Api/", "MinhasFinancas.Api/"]

RUN dotnet publish "MinhasFinancas.Api/MinhasFinancas.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV ASPNETCORE_HTTP_PORTS=

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet MinhasFinancas.Api.dll --urls \"http://0.0.0.0:${PORT:-8080}\""]

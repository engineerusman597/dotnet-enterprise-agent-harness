FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:aff8e56307cc2389d1b07d60a2d9512402361d445be6e24630e1edf89ae50bcd AS build
WORKDIR /source
COPY global.json Directory.*.props NuGet.Config ./
COPY src/ src/

FROM build AS publish-api
RUN dotnet publish src/AgentHarness.Api -c Release -o /publish

FROM build AS publish-mcp
RUN dotnet publish src/AgentHarness.McpServer -c Release -o /publish

FROM build AS publish-catalog
RUN dotnet publish src/AgentHarness.Catalog -c Release -o /publish

FROM build AS publish-web
RUN dotnet publish src/AgentHarness.Web -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:e4f02c02f087efd118ac2d279306df7ef2c686945dd9e42e53a5666564830cd7 AS runtime
WORKDIR /app
COPY scripts/http-health.sh .
USER $APP_UID
EXPOSE 8080

FROM runtime AS catalog
COPY --from=publish-catalog /publish .
ENTRYPOINT ["dotnet", "AgentHarness.Catalog.dll"]

FROM runtime AS api
COPY --from=publish-mcp /publish /opt/mcp
COPY --from=publish-api /publish .
ENTRYPOINT ["dotnet", "AgentHarness.Api.dll"]

FROM runtime AS web
COPY --from=publish-web /publish .
ENTRYPOINT ["dotnet", "AgentHarness.Web.dll"]

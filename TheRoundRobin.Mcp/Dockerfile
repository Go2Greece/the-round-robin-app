# TheRoundRobin.Mcp, for a Cloudflare Container, serving the HTTP (Streamable HTTP) transport.
#
# Build context is the REPOSITORY ROOT: see build_context in deploy/rr-mcp/wrangler.jsonc.
#
# linux/amd64 is required by Cloudflare (/containers/concepts/architecture/).
#
# The project packs as a self-contained, single-file dotnet tool for local use. None of that
# belongs in a container image, so the publish below turns all three off: the runtime is already
# in the base image, and a single-file bundle would only make it bigger and slower to start.

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY TheRoundRobin.Mcp/TheRoundRobin.Mcp.csproj TheRoundRobin.Mcp/
RUN dotnet restore TheRoundRobin.Mcp/TheRoundRobin.Mcp.csproj

COPY . .
RUN dotnet publish TheRoundRobin.Mcp/TheRoundRobin.Mcp.csproj -c Release -o /app/publish --no-restore \
    /p:UseAppHost=false /p:SelfContained=false /p:PublishSelfContained=false /p:PublishSingleFile=false

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    ASPNETCORE_ENVIRONMENT=Production \
    RoundRobin__Transport=http
EXPOSE 8080

USER $APP_UID

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TheRoundRobin.Mcp.dll"]

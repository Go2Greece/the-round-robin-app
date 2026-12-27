# TheRoundRobin.Admin, for a Cloudflare Container.
#
# Build context is the REPOSITORY ROOT, not this folder: see build_context in
# deploy/admin/wrangler.jsonc. That is needed because the Admin copies the renderer out of the
# MAUI project at build time, and it is kept the same for all three so the three Dockerfiles
# read alike.
#
# linux/amd64 is required by Cloudflare: "Containers should be built for the linux/amd64
# architecture" (/containers/concepts/architecture/). It is pinned rather than left to the
# builder, because a build on an Apple machine would otherwise produce arm64 and fail at deploy.

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore before the rest of the source is copied, so a change to a .cs file does not throw
# away the restore layer.
COPY TheRoundRobin.Admin/TheRoundRobin.Admin.csproj TheRoundRobin.Admin/
RUN dotnet restore TheRoundRobin.Admin/TheRoundRobin.Admin.csproj

COPY . .
RUN dotnet publish TheRoundRobin.Admin/TheRoundRobin.Admin.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# 8080 is the port the Durable Object forwards to. ASP.NET Core on .NET 8 and later already
# defaults to 8080 in a container, but it is set here so the Worker and the app cannot drift.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# The aspnet image already carries a non-root user. Nothing here writes to disk.
USER $APP_UID

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TheRoundRobin.Admin.dll"]

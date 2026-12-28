# OrderFlow.DbMigrator image: applies the migrations, seeds the data and exits.
# Build context: the repository root (docker-compose.yml sets it).
#   docker build -f src/OrderFlow.DbMigrator/Dockerfile .

ARG DOTNET_SDK_IMAGE
ARG DOTNET_RUNTIME_IMAGE

# ---------------------------------------------------------------
# Build stage
# ---------------------------------------------------------------
FROM ${DOTNET_SDK_IMAGE} AS build
WORKDIR /src

# Central build settings first: restore needs them, and they are cached with it.
# .editorconfig carries the analyzer settings that the Release build enforces.
COPY Directory.Build.props Directory.Packages.props nuget.config global.json .editorconfig ./

# Then only the project files of the migrator and every project it references,
# so the restore layer stays cached until a project file changes.
COPY src/Domain.Shared.Layer/*.csproj src/Domain.Shared.Layer/
COPY src/OrderFlow.Domain.Shared/*.csproj src/OrderFlow.Domain.Shared/
COPY src/OrderFlow.Domain/*.csproj src/OrderFlow.Domain/
COPY src/OrderFlow.EntityFrameworkCore/*.csproj src/OrderFlow.EntityFrameworkCore/
COPY src/OrderFlow.DbMigrator/*.csproj src/OrderFlow.DbMigrator/
# The packages live in a cache of the builder, outside the layers: a restore that a bad connection stops goes on where it ended,
# and the other image finds them there too. Locked: the two images are built at the same time.
RUN --mount=type=cache,id=orderflow-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet restore src/OrderFlow.DbMigrator/OrderFlow.DbMigrator.csproj -p:Configuration=Release

# Now the sources. Publish finds the restore of the same configuration up to date and needs no network. It restores again only
# when Docker has cleaned the cache and kept the layer above.
COPY src/ src/
RUN --mount=type=cache,id=orderflow-nuget,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/OrderFlow.DbMigrator/OrderFlow.DbMigrator.csproj \
    --configuration Release \
    --output /app/publish \
    -p:UseAppHost=false

# ---------------------------------------------------------------
# Runtime stage
# ---------------------------------------------------------------
# A console app: the .NET runtime is enough, without ASP.NET Core.
FROM ${DOTNET_RUNTIME_IMAGE} AS final

WORKDIR /app
# Files stay owned by root, so the app user can read them but not change them.
COPY --from=build /app/publish .

# The .NET images ship a non-root user; APP_UID is its id.
USER $APP_UID

ENTRYPOINT ["dotnet", "OrderFlow.DbMigrator.dll"]

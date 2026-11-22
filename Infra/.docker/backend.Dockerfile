FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.100-resolute AS restore
ARG TARGETARCH
WORKDIR /src
COPY Backend/global.json Backend/Directory.Build.props Backend/Directory.Packages.props Backend/
COPY Backend/src/Backend.Domain/*.csproj Backend/src/Backend.Domain/packages.lock.json Backend/src/Backend.Domain/
COPY Backend/src/Backend.Application/*.csproj Backend/src/Backend.Application/packages.lock.json Backend/src/Backend.Application/
COPY Backend/src/Backend.Infrastructure/*.csproj Backend/src/Backend.Infrastructure/packages.lock.json Backend/src/Backend.Infrastructure/
COPY Backend/src/Backend.Api/*.csproj Backend/src/Backend.Api/packages.lock.json Backend/src/Backend.Api/
RUN dotnet restore Backend/src/Backend.Api -a $TARGETARCH --locked-mode

FROM restore AS build
ARG GIT_SHA
COPY Backend/.editorconfig Backend/BannedSymbols.txt Backend/BannedSymbols.QueryFilters.txt Backend/
COPY Backend/src/ Backend/src/
RUN dotnet publish Backend/src/Backend.Api -a $TARGETARCH -c Release --no-restore -o /out/api \
      -p:SourceRevisionId=$GIT_SHA -p:OpenApiGenerateDocuments=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-resolute-chiseled-extra AS api
USER $APP_UID
WORKDIR /app
COPY --from=build /out/api /app
ENTRYPOINT ["dotnet", "/app/Backend.Api.dll"]

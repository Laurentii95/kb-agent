# Development image shared by the backend containers of compose.yml: the repository is bind-mounted at /src,
# so nothing is copied here. Production images are built by separate Dockerfiles.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-resolute

ARG DOTNET_EF_VERSION=11.0.0

RUN dotnet tool install --global dotnet-ef --version "${DOTNET_EF_VERSION}"
ENV PATH="${PATH}:/root/.dotnet/tools"

# The install script no longer accepts exact version numbers, only meta versions: "latest" is accepted because this
# image never leaves the developer machine.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends unzip \
    && rm -rf /var/lib/apt/lists/* \
    && curl -sSL https://aka.ms/getvsdbgsh | bash /dev/stdin -v latest -l /vsdbg

ENV DOTNET_CLI_TELEMETRY_OPTOUT=true \
    DOTNET_NOLOGO=true \
    DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true

WORKDIR /src/Backend

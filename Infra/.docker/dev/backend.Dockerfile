FROM mcr.microsoft.com/dotnet/sdk:11.0.100-resolute

# vsdbg is installed as "latest" despite the exact-version rule, because its install script no longer accepts
# version numbers; this image never leaves the developer machine.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends unzip \
    && rm -rf /var/lib/apt/lists/* \
    && curl -sSL https://aka.ms/getvsdbgsh | bash /dev/stdin -v latest -l /vsdbg

ENV DOTNET_CLI_TELEMETRY_OPTOUT=true \
    DOTNET_NOLOGO=true \
    DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true

WORKDIR /src/Backend

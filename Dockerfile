# Auth Test Servers in a container, for CI and for teams. For testing only.
#   docker build -t auth-test-servers .
#   docker run --rm -p 127.0.0.1:8001:8001 auth-test-servers jwt_refresh
#   docker run --rm -p 127.0.0.1:8001:8001 -v "$PWD/servers.json:/servers.json:ro" auth-test-servers --project /servers.json
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /src
COPY . .
RUN dotnet publish cli/authserver/authserver.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app .
ENV FDT_LANG=en
# Not root. The ports of the servers are above 1024.
USER app
EXPOSE 8001-8008
# Inside a container the server must listen on every address. Which computers reach it is decided by "docker run -p".
ENTRYPOINT ["./authserver", "--lan"]

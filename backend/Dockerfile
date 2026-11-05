# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Publish for the target architecture only. Without this, Magick.NET ships native binaries for every
# OS, making the publish layer too big to push through Cloudflare's 100 MB upload limit.
ARG TARGETARCH

COPY src/Bluewater.Api/Bluewater.Api.csproj src/Bluewater.Api/
COPY src/Bluewater.Core/Bluewater.Core.csproj src/Bluewater.Core/
COPY src/Bluewater.Domain/Bluewater.Domain.csproj src/Bluewater.Domain/
COPY src/Bluewater.Infra/Bluewater.Infra.csproj src/Bluewater.Infra/
RUN dotnet restore src/Bluewater.Api/Bluewater.Api.csproj -a $TARGETARCH

COPY . .
RUN dotnet publish src/Bluewater.Api/Bluewater.Api.csproj -c Release -a $TARGETARCH --self-contained false -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Bluewater.Api.dll"]

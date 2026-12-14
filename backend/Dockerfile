FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY HarbourOps.sln ./
COPY src/HarbourOps.Api/HarbourOps.Api.csproj src/HarbourOps.Api/
COPY tests/HarbourOps.Tests/HarbourOps.Tests.csproj tests/HarbourOps.Tests/
RUN dotnet restore
COPY . .
RUN dotnet test --no-restore -c Release \
 && dotnet publish src/HarbourOps.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# Folder for the cookie encryption keys (mounted as a volume), owned by the non-root user.
RUN mkdir /keys && chown app:app /keys
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080
# Run as a normal user, not root: if the app is ever compromised, the attacker isn't root.
USER app
ENTRYPOINT ["dotnet", "HarbourOps.Api.dll"]

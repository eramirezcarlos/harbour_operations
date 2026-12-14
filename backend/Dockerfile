FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY HarbourOps.sln ./
COPY src/HarbourOps.Api/HarbourOps.Api.csproj src/HarbourOps.Api/
COPY tests/HarbourOps.Tests/HarbourOps.Tests.csproj tests/HarbourOps.Tests/
RUN dotnet restore
COPY . .
RUN dotnet test --no-restore -c Release \
 && dotnet publish src/HarbourOps.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "HarbourOps.Api.dll"]

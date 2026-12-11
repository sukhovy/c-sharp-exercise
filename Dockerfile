FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore from the project files alone, so this layer is rebuilt only when a dependency changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY CSharpApp.Core/CSharpApp.Core.csproj CSharpApp.Core/
COPY CSharpApp.Application/CSharpApp.Application.csproj CSharpApp.Application/
COPY CSharpApp.Infrastructure/CSharpApp.Infrastructure.csproj CSharpApp.Infrastructure/
COPY CSharpApp.Api/CSharpApp.Api.csproj CSharpApp.Api/
RUN dotnet restore CSharpApp.Api

COPY . .
RUN dotnet publish CSharpApp.Api --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The base image provides this non-root user.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CSharpApp.Api.dll"]

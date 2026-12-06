FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
#USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

RUN mkdir -p /app/wwwroot && chmod -R 777 /app/wwwroot

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["PersonalEngineeringPortfolio.csproj","."]
RUN dotnet restore "./PersonalEngineeringPortfolio.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "./PersonalEngineeringPortfolio.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./PersonalEngineeringPortfolio.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
RUN mkdir -p /app/wwwroot && chmod -R 777 /app/wwwroot
ENTRYPOINT ["dotnet", "PersonalEngineeringPortfolio.dll"]
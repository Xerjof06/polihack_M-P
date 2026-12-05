FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["api/Directory.Build.props", "api/"]
COPY ["api/.editorconfig", "api/"]
COPY ["api/src/CozyNest.Domain/CozyNest.Domain.csproj", "api/src/CozyNest.Domain/"]
COPY ["api/src/CozyNest.Application/CozyNest.Application.csproj", "api/src/CozyNest.Application/"]
COPY ["api/src/CozyNest.Infrastructure/CozyNest.Infrastructure.csproj", "api/src/CozyNest.Infrastructure/"]
COPY ["api/src/CozyNest.Api/CozyNest.Api.csproj", "api/src/CozyNest.Api/"]
RUN dotnet restore "api/src/CozyNest.Api/CozyNest.Api.csproj"

COPY ["api/src/", "api/src/"]
COPY ["shared/datasets/", "shared/datasets/"]
RUN dotnet publish "api/src/CozyNest.Api/CozyNest.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
COPY --from=build /src/shared/datasets ./shared/datasets
ENTRYPOINT ["dotnet", "CozyNest.Api.dll"]

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["api/Directory.Build.props", "api/"]
COPY ["api/.editorconfig", "api/"]
COPY ["api/src/Bmw.Domain/Bmw.Domain.csproj", "api/src/Bmw.Domain/"]
COPY ["api/src/Bmw.Application/Bmw.Application.csproj", "api/src/Bmw.Application/"]
COPY ["api/src/Bmw.Infrastructure/Bmw.Infrastructure.csproj", "api/src/Bmw.Infrastructure/"]
COPY ["api/src/Bmw.Api/Bmw.Api.csproj", "api/src/Bmw.Api/"]
RUN dotnet restore "api/src/Bmw.Api/Bmw.Api.csproj"

COPY ["api/src/", "api/src/"]
COPY ["shared/datasets/", "shared/datasets/"]
RUN dotnet publish "api/src/Bmw.Api/Bmw.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080

COPY --from=build /app/publish .
COPY --from=build /src/shared/datasets ./shared/datasets
ENTRYPOINT ["dotnet", "Bmw.Api.dll"]

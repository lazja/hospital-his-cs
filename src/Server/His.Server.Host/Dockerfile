FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Packages.props .
COPY nuget.config .
COPY src/Shared/His.Contracts/His.Contracts.csproj src/Shared/His.Contracts/
COPY src/Server/His.Server.Core/His.Server.Core.csproj src/Server/His.Server.Core/
COPY src/Server/His.Server.Host/His.Server.Host.csproj src/Server/His.Server.Host/
RUN dotnet restore src/Server/His.Server.Host/His.Server.Host.csproj

COPY src/Shared/ src/Shared/
COPY src/Server/ src/Server/
RUN dotnet publish src/Server/His.Server.Host/His.Server.Host.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV TZ=Asia/Shanghai
ENV ASPNETCORE_URLS=http://+:5080
EXPOSE 5080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "His.Server.Host.dll"]

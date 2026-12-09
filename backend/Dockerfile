FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SaborDaVila.Api.csproj ./
RUN dotnet restore SaborDaVila.Api.csproj

COPY . ./
RUN dotnet publish SaborDaVila.Api.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
CMD ["dotnet", "SaborDaVila.Api.dll"]

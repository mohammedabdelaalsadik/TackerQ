FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY TickerQDemo.slnx ./
COPY src/TickerQDemo.Api/TickerQDemo.Api.csproj src/TickerQDemo.Api/
COPY src/TickerQDemo.Application/TickerQDemo.Application.csproj src/TickerQDemo.Application/
COPY src/TickerQDemo.Domain/TickerQDemo.Domain.csproj src/TickerQDemo.Domain/
COPY src/TickerQDemo.Infrastructure/TickerQDemo.Infrastructure.csproj src/TickerQDemo.Infrastructure/
RUN dotnet restore TickerQDemo.slnx

COPY . .
RUN dotnet publish src/TickerQDemo.Api/TickerQDemo.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TickerQDemo.Api.dll"]

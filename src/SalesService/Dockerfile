FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["SalesService.csproj", "."]
RUN dotnet restore "SalesService.csproj"
COPY . .
RUN dotnet build "SalesService.csproj" -c Release -o /app/build
RUN dotnet publish "SalesService.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SalesService.dll"]
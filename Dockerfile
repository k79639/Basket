FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Basket/Basket.csproj", "Basket/"]
COPY ["Basket.Core/Basket.Core.csproj", "Basket.Core/"]
RUN dotnet restore "Basket/Basket.csproj"
COPY . .
RUN dotnet publish "Basket/Basket.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /app/publish .
ENV PORT=8080
ENV DOTNET_EnableDiagnostics=0
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
ENTRYPOINT ["dotnet", "Basket.dll"]

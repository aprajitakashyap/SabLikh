FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY SabLikh.sln ./
COPY global.json ./
COPY src/SabLikh.Api/SabLikh.Api.csproj src/SabLikh.Api/
COPY src/SabLikh.Application/SabLikh.Application.csproj src/SabLikh.Application/
COPY src/SabLikh.Domain/SabLikh.Domain.csproj src/SabLikh.Domain/
COPY src/SabLikh.Infrastructure/SabLikh.Infrastructure.csproj src/SabLikh.Infrastructure/

RUN dotnet restore src/SabLikh.Api/SabLikh.Api.csproj

COPY src ./src
RUN dotnet publish src/SabLikh.Api/SabLikh.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "SabLikh.Api.dll"]

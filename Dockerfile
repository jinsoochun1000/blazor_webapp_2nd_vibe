# Build Stage (.NET 10 SDK on Linux)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["BlazorTutorial.slnx", "./"]
COPY ["BlazorTutorial.Domain/BlazorTutorial.Domain.csproj", "BlazorTutorial.Domain/"]
COPY ["BlazorTutorial.Application/BlazorTutorial.Application.csproj", "BlazorTutorial.Application/"]
COPY ["BlazorTutorial.Infrastructure/BlazorTutorial.Infrastructure.csproj", "BlazorTutorial.Infrastructure/"]
COPY ["BlazorTutorial.Web/BlazorTutorial.Web.csproj", "BlazorTutorial.Web/"]

RUN dotnet restore "BlazorTutorial.slnx"

COPY . .
WORKDIR "/src/BlazorTutorial.Web"
RUN dotnet publish "BlazorTutorial.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage (.NET 10 ASP.NET Runtime on Linux)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
ENV LANG=ko_KR.UTF-8

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlazorTutorial.Web.dll"]

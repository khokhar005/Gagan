# ==============================================================================
# PFC PIEP (4-Layer ASP.NET Core MVC) - Multi-Stage Dockerfile for Render
# TargetFramework: net10.0
# ==============================================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for Docker layer caching
COPY PIEP.sln ./
COPY PIEP.Models/PIEP.Models.csproj PIEP.Models/
COPY PIEP.DAL/PIEP.DAL.csproj PIEP.DAL/
COPY PIEP.BLL/PIEP.BLL.csproj PIEP.BLL/
COPY PIEP.Web/PIEP.Web.csproj PIEP.Web/

RUN dotnet restore PIEP.Web/PIEP.Web.csproj

# Copy remaining source files and publish
COPY PIEP.Models/ PIEP.Models/
COPY PIEP.DAL/ PIEP.DAL/
COPY PIEP.BLL/ PIEP.BLL/
COPY PIEP.Web/ PIEP.Web/

RUN dotnet publish PIEP.Web/PIEP.Web.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Ensure JSON data & document upload directories exist with write permissions
RUN mkdir -p /app/App_Data/Uploads \
    && chmod -R 777 /app/App_Data

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:10000
ENV DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 10000

ENTRYPOINT ["dotnet", "PIEP.Web.dll"]

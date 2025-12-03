# =======================================================
# STAGE 1: BUILD - Creating binary files
# =======================================================
# Use the SDK image to compile the project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

# Set the working directory inside the container
WORKDIR /src

# Copy project files (.csproj) for dependency restoration.
# This allows Docker to cache the 'restore' step if .csproj files haven't changed.
COPY ["MembershipService/MembershipService.csproj", "MembershipService/"]
COPY ["Shared/Shared.csproj", "Shared/"]

# Copy solution files and restore dependencies
RUN dotnet restore "MembershipService/MembershipService.csproj"

# Copy all project source files
COPY . .

# Change to the project directory
WORKDIR /src/MembershipService

# Publish (compile) the project in Release configuration
# The result is stored in /app/publish
RUN dotnet publish "MembershipService.csproj" -c Release -o /app/publish --no-restore

# =======================================================
# STAGE 2: FINAL - Creating a minimal image for runtime
# =======================================================
# Use the minimal ASP.NET Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

# Set the working directory
WORKDIR /app

# Copy only the published files from STAGE 1 (build)
COPY --from=build /app/publish .

# Set environment variable for the URL Kestrel will listen on
ENV ASPNETCORE_URLS=http://+:5001

# Port to be exposed for access outside the container
EXPOSE 5001

# Entry point: run the compiled application
ENTRYPOINT ["dotnet", "MembershipService.dll"]
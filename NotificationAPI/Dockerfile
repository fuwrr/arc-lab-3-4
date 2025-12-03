FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["NotificationAPI/NotificationAPI.csproj", "NotificationAPI/"]
COPY ["Shared/Shared.csproj", "Shared/"]
RUN dotnet restore "NotificationAPI/NotificationAPI.csproj"
COPY . .
WORKDIR /src/NotificationAPI
RUN dotnet publish "NotificationAPI.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:5003
EXPOSE 5003
ENTRYPOINT ["dotnet", "NotificationAPI.dll"]
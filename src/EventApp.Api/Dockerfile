FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["src/EventApp.Api/EventApp.Api.csproj", "EventApp.Api/"]
COPY ["src/BuildingBlocks/EventApp.SharedKernel/EventApp.SharedKernel.csproj", "BuildingBlocks/EventApp.SharedKernel/"]
COPY ["src/BuildingBlocks/EventApp.Contracts/EventApp.Contracts.csproj", "BuildingBlocks/EventApp.Contracts/"]
COPY ["src/BuildingBlocks/EventApp.Infrastructure/EventApp.Infrastructure.csproj", "BuildingBlocks/EventApp.Infrastructure/"]
COPY ["src/Modules/Identity/Identity.Domain/Identity.Domain.csproj", "Modules/Identity/Identity.Domain/"]
COPY ["src/Modules/Identity/Identity.Application/Identity.Application.csproj", "Modules/Identity/Identity.Application/"]
COPY ["src/Modules/Identity/Identity.Infrastructure/Identity.Infrastructure.csproj", "Modules/Identity/Identity.Infrastructure/"]
COPY ["src/Modules/Identity/Identity.Api/Identity.Api.csproj", "Modules/Identity/Identity.Api/"]
COPY ["src/Modules/Events/Events.Domain/Events.Domain.csproj", "Modules/Events/Events.Domain/"]
COPY ["src/Modules/Events/Events.Application/Events.Application.csproj", "Modules/Events/Events.Application/"]
COPY ["src/Modules/Events/Events.Infrastructure/Events.Infrastructure.csproj", "Modules/Events/Events.Infrastructure/"]
COPY ["src/Modules/Events/Events.Api/Events.Api.csproj", "Modules/Events/Events.Api/"]
COPY ["src/Modules/Venues/Venues.Domain/Venues.Domain.csproj", "Modules/Venues/Venues.Domain/"]
COPY ["src/Modules/Venues/Venues.Application/Venues.Application.csproj", "Modules/Venues/Venues.Application/"]
COPY ["src/Modules/Venues/Venues.Infrastructure/Venues.Infrastructure.csproj", "Modules/Venues/Venues.Infrastructure/"]
COPY ["src/Modules/Venues/Venues.Api/Venues.Api.csproj", "Modules/Venues/Venues.Api/"]
COPY ["src/Modules/Bookings/Bookings.Domain/Bookings.Domain.csproj", "Modules/Bookings/Bookings.Domain/"]
COPY ["src/Modules/Bookings/Bookings.Application/Bookings.Application.csproj", "Modules/Bookings/Bookings.Application/"]
COPY ["src/Modules/Bookings/Bookings.Infrastructure/Bookings.Infrastructure.csproj", "Modules/Bookings/Bookings.Infrastructure/"]
COPY ["src/Modules/Bookings/Bookings.Api/Bookings.Api.csproj", "Modules/Bookings/Bookings.Api/"]
COPY ["src/Modules/Payments/Payments.Domain/Payments.Domain.csproj", "Modules/Payments/Payments.Domain/"]
COPY ["src/Modules/Payments/Payments.Application/Payments.Application.csproj", "Modules/Payments/Payments.Application/"]
COPY ["src/Modules/Payments/Payments.Infrastructure/Payments.Infrastructure.csproj", "Modules/Payments/Payments.Infrastructure/"]
COPY ["src/Modules/Payments/Payments.Api/Payments.Api.csproj", "Modules/Payments/Payments.Api/"]
COPY ["src/Modules/Notifications/Notifications.Domain/Notifications.Domain.csproj", "Modules/Notifications/Notifications.Domain/"]
COPY ["src/Modules/Notifications/Notifications.Application/Notifications.Application.csproj", "Modules/Notifications/Notifications.Application/"]
COPY ["src/Modules/Notifications/Notifications.Infrastructure/Notifications.Infrastructure.csproj", "Modules/Notifications/Notifications.Infrastructure/"]
COPY ["src/Modules/Notifications/Notifications.Api/Notifications.Api.csproj", "Modules/Notifications/Notifications.Api/"]

RUN dotnet restore "EventApp.Api/EventApp.Api.csproj"

COPY src/ .
WORKDIR "/src/EventApp.Api"
RUN dotnet build "EventApp.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "EventApp.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EventApp.Api.dll"]

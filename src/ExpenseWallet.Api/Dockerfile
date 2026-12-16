# Stage 1: Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy .csproj files first to cache NuGet layer
COPY src/ExpenseWallet.Domain/ExpenseWallet.Domain.csproj src/ExpenseWallet.Domain/
COPY src/ExpenseWallet.Application/ExpenseWallet.Application.csproj src/ExpenseWallet.Application/
COPY src/ExpenseWallet.Infrastructure/ExpenseWallet.Infrastructure.csproj src/ExpenseWallet.Infrastructure/
COPY src/ExpenseWallet.Api/ExpenseWallet.Api.csproj src/ExpenseWallet.Api/
RUN dotnet restore src/ExpenseWallet.Api/ExpenseWallet.Api.csproj

# Copy remaining source code and publish
COPY src/ src/
RUN dotnet publish src/ExpenseWallet.Api/ExpenseWallet.Api.csproj -c Release -o /app/publish --no-restore

# Stage 2: Lightweight Runtime Image
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ExpenseWallet.Api.dll"]
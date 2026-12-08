# Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/MyBlog.Web/MyBlog.Web.csproj -c Release -o /out

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Volumes mounted here inherit this ownership, so the non-root app user can write uploads and keys.
RUN mkdir -p /app/uploads /app/keys && chown -R $APP_UID /app/uploads /app/keys
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Uploads__Path=/app/uploads \
    DataProtection__KeysPath=/app/keys
EXPOSE 8080
ENTRYPOINT ["dotnet", "MyBlog.Web.dll"]

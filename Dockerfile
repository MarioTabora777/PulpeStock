FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacion
WORKDIR /src
COPY src/PulpeStock.Web/PulpeStock.Web.csproj src/PulpeStock.Web/
RUN dotnet restore src/PulpeStock.Web/PulpeStock.Web.csproj
COPY src/PulpeStock.Web/ src/PulpeStock.Web/
RUN dotnet publish src/PulpeStock.Web/PulpeStock.Web.csproj --no-restore -c Release -p:UseAppHost=false -o /publicado

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS ejecucion
WORKDIR /app
COPY --from=compilacion /publicado .
RUN mkdir -p /app/data/keys && chown -R app:app /app/data
ENV ASPNETCORE_HTTP_PORTS=10000 \
    ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__Inventario="Data Source=/app/data/pulpestock.db;Foreign Keys=True" \
    Acceso__DirectorioClaves=/app/data/keys
USER app
EXPOSE 10000
ENTRYPOINT ["dotnet", "PulpeStock.Web.dll"]

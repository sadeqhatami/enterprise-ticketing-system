FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/Ticketing/Ticketing.csproj src/Ticketing/
RUN dotnet restore src/Ticketing/Ticketing.csproj
COPY src/Ticketing/ src/Ticketing/
RUN dotnet publish src/Ticketing/Ticketing.csproj -c Release --no-restore -o /out
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir /data && chown app:app /data
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet","Ticketing.dll"]

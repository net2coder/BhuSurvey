FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY licenses/ licenses/
COPY src/BhuSurvey.Contracts/ src/BhuSurvey.Contracts/
COPY server/BhuSurvey.Server/ server/BhuSurvey.Server/
RUN dotnet publish server/BhuSurvey.Server -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
USER root
RUN mkdir /data && chown app:app /data
USER app
ENV Storage__Root=/data
EXPOSE 8443
ENTRYPOINT ["dotnet","BhuSurvey.Server.dll"]

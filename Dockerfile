FROM node:24-bookworm-slim AS node

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
COPY --from=node /usr/local/ /usr/local/
WORKDIR /src
COPY fitnessanalytics.client/package*.json fitnessanalytics.client/
RUN npm ci --prefix fitnessanalytics.client
COPY FitnessAnalytics.Server/ FitnessAnalytics.Server/
COPY fitnessanalytics.client/ fitnessanalytics.client/
RUN dotnet publish FitnessAnalytics.Server/FitnessAnalytics.Server.csproj -c Release -r linux-x64 \
    --self-contained true -p:RuntimeFrameworkVersion=10.0.16 -o /publish \
    && test -s /publish/wwwroot/index.html

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble
WORKDIR /app
COPY --from=build /publish/ ./
COPY --chmod=0755 deploy/railway-start.sh /usr/local/bin/railway-start
RUN command -v setpriv
ENV ASPNETCORE_ENVIRONMENT=Production
CMD ["/usr/local/bin/railway-start"]

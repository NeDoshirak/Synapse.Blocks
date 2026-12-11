FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY backend/Synapse.Blocks.Evaluator/*.csproj backend/Synapse.Blocks.Evaluator/
COPY shared/Synapse.Blocks.Core/*.csproj shared/Synapse.Blocks.Core/
RUN dotnet restore backend/Synapse.Blocks.Evaluator/Synapse.Blocks.Evaluator.csproj
COPY backend/Synapse.Blocks.Evaluator/ backend/Synapse.Blocks.Evaluator/
COPY shared/Synapse.Blocks.Core/ shared/Synapse.Blocks.Core/
RUN dotnet publish backend/Synapse.Blocks.Evaluator -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Synapse.Blocks.Evaluator.dll"]

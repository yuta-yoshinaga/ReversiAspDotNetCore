FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src/ReversiAspDotNetCore
COPY ReversiAspDotNetCore/ReversiAspDotNetCore.csproj ./
RUN dotnet restore
COPY ReversiAspDotNetCore/ ./
RUN dotnet publish -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV PORT=8080
EXPOSE 8080
USER $APP_UID
# exec がないと sh が停止の合図を受け取り、サーバーは強制終了される
CMD ["sh", "-c", "ASPNETCORE_URLS=http://*:$PORT exec dotnet ReversiAspDotNetCore.dll"]

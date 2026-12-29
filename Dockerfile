#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
#-- For heroku-container modification -- START
#COPY ReversiAspDotNetCore/ReversiAspDotNetCore.csproj ReversiAspDotNetCore/
#RUN dotnet restore "ReversiAspDotNetCore/ReversiAspDotNetCore.csproj"
#COPY . .
#WORKDIR "/src/ReversiAspDotNetCore"
COPY ["ReversiAspDotNetCore/ReversiAspDotNetCore.csproj", "ReversiAspDotNetCore/"]
RUN dotnet restore "ReversiAspDotNetCore/ReversiAspDotNetCore.csproj"
WORKDIR "/src/ReversiAspDotNetCore"
COPY ReversiAspDotNetCore .
#-- For heroku-container modification -- END
RUN dotnet build "ReversiAspDotNetCore.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ReversiAspDotNetCore.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
USER $APP_UID
#-- For heroku-container modification -- START
#ENTRYPOINT ["dotnet", "ReversiAspDotNetCore.dll"]
CMD ASPNETCORE_URLS=http://*:$PORT dotnet ReversiAspDotNetCore.dll
#-- For heroku-container modification -- END
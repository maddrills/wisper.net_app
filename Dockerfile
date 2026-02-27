FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy the csproj from the nested folder
COPY WhisperVoiceApp/WhisperVoiceApp/WhisperVoiceApp.csproj ./WhisperVoiceApp/
RUN dotnet restore ./WhisperVoiceApp/WhisperVoiceApp.csproj

# Copy everything from the nested project folder
COPY WhisperVoiceApp/WhisperVoiceApp/ ./WhisperVoiceApp/
WORKDIR /src/WhisperVoiceApp
RUN dotnet publish WhisperVoiceApp.csproj -c Release -o /app/publish

# Runtime stage - also .NET 10 runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
COPY --from=build /app/publish ./
ENTRYPOINT ["dotnet", "WhisperVoiceApp.dll"]

@echo off
echo Building and running ADB Controller...
dotnet build
if %ERRORLEVEL% EQU 0 (
    echo Build successful! Starting application...
    start dotnet run
) else (
    echo Build failed!
    pause
)
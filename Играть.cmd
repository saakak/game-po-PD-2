@echo off
setlocal
pushd "%~dp0" || exit /b 1
if exist ".\LabyrinthOfAncients.exe" (
  start "" ".\LabyrinthOfAncients.exe"
) else if exist ".\artifacts\windows-x64\LabyrinthOfAncients.exe" (
  start "" ".\artifacts\windows-x64\LabyrinthOfAncients.exe"
) else (
  dotnet run -c Release --project ".\LabyrinthOfAncients.csproj"
  if errorlevel 1 pause
)
popd

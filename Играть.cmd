@echo off
setlocal
pushd "%~dp0Game" || exit /b 1
start "" ".\LabyrinthOfAncients.exe"
popd

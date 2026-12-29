@echo off
rem Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
if "%~1"=="" (
  echo Drag the pack, its folder or its .zip, onto this file.
  pause
  exit /b 1
)
where py >nul 2>nul
if %errorlevel%==0 (py -3 "%~dp0cut_pack.py" "%~1" --uploaded) else (python "%~dp0cut_pack.py" "%~1" --uploaded)
pause

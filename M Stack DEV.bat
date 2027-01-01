@echo off
title M Stack DEV
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0dev.ps1" || pause & exit /b

@echo off
rem Starts the local PostgreSQL 18 Windows service. Run as Administrator (right click - "Run as administrator").
rem To start it automatically with Windows: services.msc - postgresql-x64-18 - Startup type: Automatic.
echo === PostgreSQL ise salinir ===
net start postgresql-x64-18
echo.
echo === Yoxlama ===
"C:\Program Files\PostgreSQL\18\bin\pg_isready.exe" -h localhost -p 5432
echo.
pause

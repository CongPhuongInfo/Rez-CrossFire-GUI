@echo off
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe ^
/target:winexe ^
/optimize ^
/r:System.dll ^
/r:System.Windows.Forms.dll ^
/r:System.Drawing.dll ^
/r:System.Security.dll ^
/out:%cd%\RezToolGUI.exe ^
%cd%\RezToolGUI.cs
pause

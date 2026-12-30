@echo off
setlocal
if not defined UNITY_EDITOR set "UNITY_EDITOR=D:\Unity Shit\2019.3.15f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
    echo Set UNITY_EDITOR to the full path of Unity.exe ^(2019.3.15f1^).
    exit /b 1
)

set "project=%~dp0..\obj\ShaderBundle"
set "assets=%project%\Assets"
for %%D in ("%assets%\Editor" "%project%\Packages" "%project%\ProjectSettings") do (
    if not exist "%%~D" mkdir "%%~D" || exit /b 1
)
echo {"dependencies":{}}> "%project%\Packages\manifest.json"
> "%project%\ProjectSettings\ProjectVersion.txt" echo m_EditorVersion: 2019.3.15f1
for %%S in (BuildBundle CameraModel) do (
    copy /y "%~dp0%%S.cs.txt" "%assets%\Editor\%%S.cs" >nul || exit /b 1
)
for %%S in (VolumetricBlit LuminanceKey TexOuline CameraHandle DepthComparison Composite CatmullRom) do (
    copy /y "%~dp0%%S.shader" "%assets%\" >nul || exit /b 1
)

copy /y "%~dp0SceneDepth.cginc" "%assets%\" >nul || exit /b 1
echo Building camera2utils...
"%UNITY_EDITOR%" -batchmode -quit -projectPath "%project%" -executeMethod BuildBundle.Run -logFile "%project%\build.log"
if errorlevel 1 (
    echo Build failed. See "%project%\build.log"
    exit /b 1
)
copy /y "%project%\Output\camera2utils" "%~dp0camera2utils"

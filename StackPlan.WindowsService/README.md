# StackPlan Windows Service

This project hosts the existing StackPlan auto-run workflow as a Windows Service.

Build from the repository root:

```powershell
& 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe' `
  'StackPlan.WindowsService\StackPlan.WindowsService.csproj' `
  /p:Configuration=Release `
  /p:Platform='AnyCPU' `
  /p:GenerateManifests=false
```

Install after building with `InstallUtil.exe`:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe" `
  "C:\Path\To\StackPlan.WindowsService.exe"
Start-Service StackPlanWindowsService
```

Uninstall:

```powershell
Stop-Service StackPlanWindowsService
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\InstallUtil.exe" `
  /u `
  "C:\Path\To\StackPlan.WindowsService.exe"
```

Alternative install with `sc.exe`:

```powershell
sc.exe create StackPlanWindowsService binPath= "C:\Path\To\StackPlan.WindowsService.exe" start= auto
sc.exe start StackPlanWindowsService
```

Alternative remove with `sc.exe`:

```powershell
sc.exe stop StackPlanWindowsService
sc.exe delete StackPlanWindowsService
```

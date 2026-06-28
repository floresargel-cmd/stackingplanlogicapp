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

Install after building:

```powershell
sc.exe create StackPlanWindowsService binPath= "C:\Path\To\StackPlan.WindowsService.exe" start= auto
sc.exe start StackPlanWindowsService
```

Stop and remove:

```powershell
sc.exe stop StackPlanWindowsService
sc.exe delete StackPlanWindowsService
```

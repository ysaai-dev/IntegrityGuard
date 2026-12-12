# IntegrityGuard

IntegrityGuard for Windows compares monitored files against trusted baselines, runs security scans, and supports scheduled checks and file restoration. Ask yAI offers built-in product help and optional local model analysis.

## Build from source

On Windows with the .NET SDK specified in global.json, run:

    dotnet build src/IntegrityGuard.Desktop/IntegrityGuard.Desktop.csproj -c Release
    dotnet build src/IntegrityGuard.Agent/IntegrityGuard.Agent.csproj -c Release

The public source is licensed under the MIT license. See THIRD_PARTY.md for dependency notices.

## Run the Desktop app

From the repository root on Windows, run:

```powershell
dotnet run --project src/IntegrityGuard.Desktop/IntegrityGuard.Desktop.csproj -c Release
```

To debug in Visual Studio, open `src/IntegrityGuard.Desktop/IntegrityGuard.Desktop.csproj` and press **F5**. To launch an existing Release build, open `src/IntegrityGuard.Desktop/bin/Release/net10.0-windows/IntegrityGuard.exe`.

If you just want to use IntegrityGuard, get the signed Windows installer from the [download page](https://integrityguard.ysaai.com/Download).

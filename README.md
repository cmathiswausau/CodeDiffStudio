# CodeDiffStudio

CodeDiffStudio is a Windows desktop application for comparing two text files side by side. It is built with C#, .NET 10, and WPF. The interface highlights line differences, and the comparison logic lives in a separate library with MSTest coverage.

## Run locally

Install the .NET 10 SDK on Windows. From the repository root, run:

```powershell
dotnet run --project CodeDiffStudio/CodeDiffStudio.csproj
```

Use **Open Left** and **Open Right** to select two files. Select **Refresh** or press **F5** to reload the selected files after editing them on disk.

## Run tests

```powershell
dotnet test CodeDiffStudio.Tests/CodeDiffStudio.Tests.csproj
```

## Repository layout

- [CodeDiffStudio](CodeDiffStudio) contains the WPF application.
- [CodeDiffStudio.Core](CodeDiffStudio.Core) contains the text comparison logic.
- [CodeDiffStudio.Tests](CodeDiffStudio.Tests) contains the comparison tests.
- [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) contains third-party notices.

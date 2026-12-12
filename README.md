# CodeDiffStudio

CodeDiffStudio is a Windows desktop application for comparing two text files side by side. It uses C#, .NET 10, and WPF.

## Comparison preview

![CodeDiffStudio comparing before.txt and after.txt in two panes, with four line differences highlighted](docs/images/comparison-preview.jpg)

The development build shows changed lines in yellow, a removed line in pink on the left, and an added line in green on the right. This example compares two sample configuration files.

## Run locally

Install the .NET 10 SDK on Windows and run this from the repository root:

```powershell
dotnet run --project CodeDiffStudio/CodeDiffStudio.csproj
```

Use **Open Left** and **Open Right** to select the files to compare.

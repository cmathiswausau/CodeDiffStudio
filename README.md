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

## Supported text encodings

- UTF-8 with or without a byte-order mark (BOM).
- UTF-16 and UTF-32, little-endian or big-endian, when the file has a matching BOM.

Files without a recognized BOM are decoded as UTF-8. Open and Refresh reject malformed or incomplete text and identify the file. If a comparison was already visible, it stays on screen. To retry, save a copy as valid UTF-8 in a text editor or choose a different file.

CodeDiffStudio compares text. It does not detect binary formats or guess legacy encodings. A binary file whose bytes happen to be valid UTF-8 can still appear as text.

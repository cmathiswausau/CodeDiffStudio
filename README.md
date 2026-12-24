# CodeDiffStudio

CodeDiffStudio is a Windows desktop application for comparing two text files side by side. It uses C#, .NET 10, and WPF.

## Comparison preview

![CodeDiffStudio comparing before.txt and after.txt in two panes, with changed, removed and added lines highlighted](docs/images/comparison-preview.jpg)

Development preview: the window uses the CodeDiff Studio design system colors (navy and slate controls on a light gray background). Changed lines are yellow, a removed line is pink on the left, and an added line is green on the right. This example compares two sample configuration files.

## Run locally

Install the .NET 10 SDK on Windows and run this from the repository root:

```powershell
dotnet run --project CodeDiffStudio/CodeDiffStudio.csproj
```

## Using the app

- **Open files:** use **File → Open Left** (**Ctrl+O**) or **File → Open Right** (**Ctrl+Shift+O**), or the **...** button beside each path.
- **Refresh:** **File → Refresh**, the refresh button between the paths, or **F5** reloads both files from disk.
- **Swap sides:** **Tools → Swap Left/Right** (**Alt+T**, **S**) or the **⇄** button exchanges the panes and compares again in the new direction. With only one file open, Swap moves it to the other side. Files on disk are never changed.
- **Move between differences:** **F7** for the next difference and **Shift+F7** for the previous one, or the arrow buttons below the panes.
- **Resize the panes:** drag the bar between them, or select it with the keyboard and press the left or right arrow key.
- **Cancel:** press **Escape** while a file is opening, refreshing, or comparing.

## Supported text encodings

- UTF-8 with or without a byte-order mark (BOM).
- UTF-16 and UTF-32, little-endian or big-endian, when the file has a matching BOM.

Files without a recognized BOM are decoded as UTF-8. Open and Refresh reject malformed or incomplete text and identify the file. If a comparison was already visible, it stays on screen. To retry, save a copy as valid UTF-8 in a text editor or choose a different file.

CodeDiffStudio compares text. It does not detect binary formats or guess legacy encodings. A binary file whose bytes happen to be valid UTF-8 can still appear as text.

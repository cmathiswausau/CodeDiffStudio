# CodeDiffStudio

CodeDiffStudio is a Windows desktop application for comparing two text files side by side. It uses C#, .NET 10, and WPF. The files are only read, never changed.

## Comparison preview

![CodeDiffStudio comparing before.txt and after.txt in two panes, with changed, removed and added lines highlighted and marked with symbols](docs/images/comparison-preview.jpg)

Version 0.1 comparing two sample configuration files. Changed lines are yellow (**~**) with the changed text in orange, a removed line is pink (**−**), and an added line is green (**+**). A gray gap keeps matching lines level where only the other file has a line.

## Download

Get **CodeDiffStudio.exe** from the [Releases page](https://github.com/cmathiswausau/CodeDiffStudio/releases) and run it. It needs 64-bit Windows and nothing else; .NET is included.

The file isn't signed, so Windows may show "Windows protected your PC" the first time. If you downloaded it from the Releases page above, choose **More info**, then **Run anyway**.

## Run from source

Install the .NET 10 SDK on Windows and run this from the repository root:

```powershell
dotnet run --project CodeDiffStudio/CodeDiffStudio.csproj
```

## Using the app

- **Open files:** use **File → Open Left** (**Ctrl+O**) or **File → Open Right** (**Ctrl+Shift+O**), or the **...** button beside each path. You can also type or paste a full path into the box above a pane and press **Enter**; the quotes that Explorer's **Copy as path** adds are fine. A folder's path opens the file picker in that folder, and **Escape** brings back the open file's path.
- **Refresh:** **File → Refresh**, the refresh button between the paths, or **F5** reloads the open files from disk. It works with one file open or two.
- **Swap sides:** **Tools → Swap Left/Right** (**Alt+T**, **S**) or the **⇄** button exchanges the panes and compares again in the new direction. With only one file open, Swap moves it to the other side. Files on disk are never changed.
- **Ignore differences:** in the **Options** menu (**Alt+O**), choose how to treat whitespace: compare all of it, ignore it at the start and end of lines, or ignore all of it. You can also ignore case, line endings, and a missing final line ending, in any combination. Changing a rule compares the open files again. The line above the result lists the active rules, and the result says when text is equal only because of them. **Options → Reset to Exact Comparison** (**Alt+O**, **X**) turns every rule off.
- **Keep your settings:** the app remembers its window, the splitter, the active rules and the last folders you used. **Options → Save Settings Automatically** is on by default; turn it off to save only with **Save Settings Now**. **Save Settings As** and **Load Settings** keep comparison rules in a file you choose.
- **Check how a file is stored:** the line under each path shows the file's encoding, whether it starts with a byte-order mark (BOM), and its line endings, such as `UTF-8 · No BOM · CRLF line endings`. Files with identical text can still be stored differently, and the result says so when their encoding or BOM is different.
- **Spot line-ending differences:** **↵** beside a line number means that only the line ending differs. An orange **↵** at the end of a line marks the line ending itself, so it is not mistaken for a changed space.
- **Move between differences:** **F7** for the next difference and **Shift+F7** for the previous one, or the arrow buttons below the panes. After the last difference it starts again at the first.
- **Scroll together:** both panes scroll as one. Turn this off or on with **View → Synchronized Scrolling**.
- **Resize the panes:** drag the bar between them, or select it with the keyboard and press the left or right arrow key.
- **Cancel:** press **Escape** while a file is opening, refreshing, or comparing.

## Limits

- Each file can be up to 1 MiB, with up to 65,536 characters on a line.
- Two different files can have up to 5,000 lines each. If one is shorter, the other can be longer.

A file or pair over a limit is not compared, and a message says which limit was reached. [Comparison limits](docs/COMPARISON_LIMITS_VERIFICATION.md) has the details and timings.

## Supported text encodings

- UTF-8 with or without a byte-order mark (BOM).
- UTF-16 and UTF-32, little-endian or big-endian, when the file has a matching BOM.

Files without a recognized BOM are decoded as UTF-8. Open and Refresh reject malformed or incomplete text and identify the file. If a comparison was already visible, it stays on screen. To retry, save a copy as valid UTF-8 in a text editor or choose a different file.

CodeDiffStudio compares text. It does not detect binary formats or guess legacy encodings. A binary file whose bytes happen to be valid UTF-8 can still appear as text.

## Run tests

```powershell
dotnet test CodeDiffStudio.slnx
```

The interface tests open windows outside the visible screen, so they need a Windows desktop session.

## Repository layout

- [CodeDiffStudio](CodeDiffStudio): the WPF application.
- [CodeDiffStudio.Core](CodeDiffStudio.Core): file reading and text comparison.
- [CodeDiffStudio.Tests](CodeDiffStudio.Tests): tests for file reading and comparison.
- [CodeDiffStudio.UiTests](CodeDiffStudio.UiTests): tests that run the real window.
- [docs](docs): architecture, requirements, workflow and verification notes.
- [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt): third-party notices.

## Contributing

Contributions are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to send a change and the terms for contributions.

## License

Copyright 2026 Chris Mathis. CodeDiffStudio uses the [PolyForm Noncommercial License 1.0.0](LICENSE). The source is public, but the license is not an open-source one.

- **Personal and other noncommercial use:** free. You may copy, change and share it, as long as the license goes with it. Nobody may sell it.
- **Business use:** free for internal work through June 30, 2027. After that, a business needs a paid license. [Business use](BUSINESS-USE.md) has the details.

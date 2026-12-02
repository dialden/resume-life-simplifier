using System.Diagnostics;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

public sealed class SingleColumnResume
{
    private static readonly XNamespace Word = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private readonly List<(string Title, string Content)> _sections = [];
    private string _header = "Alex Example";
    private string _footer = "alex@example.com";
    private ResumeFormat _format = ResumeFormat.Docx;

    public SingleColumnResume WithHeader(string header)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(header);
        _header = header;
        return this;
    }

    public SingleColumnResume AddSection(string title, string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        _sections.Add((title, content));
        return this;
    }

    public SingleColumnResume WithFooter(string footer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(footer);
        _footer = footer;
        return this;
    }

    public SingleColumnResume As(ResumeFormat format)
    {
        if (!Enum.IsDefined(format))
            throw new ArgumentOutOfRangeException(nameof(format));
        _format = format;
        return this;
    }

    internal async Task<byte[]> Render()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "SampleResumes", "Templates", "single-column.docx");
        var template = await File.ReadAllBytesAsync(path);
        using var output = new MemoryStream();
        await output.WriteAsync(template);
        using (var archive = new ZipArchive(output, ZipArchiveMode.Update, leaveOpen: true))
        {
            var entry = archive.GetEntry("word/document.xml")
                ?? throw new InvalidDataException("The single-column resume template has no document body.");
            XDocument document;
            using (var input = entry.Open())
                document = XDocument.Load(input, LoadOptions.PreserveWhitespace);

            var header = Placeholder(document, "{{header}}");
            var title = Placeholder(document, "{{section-title}}");
            var content = Placeholder(document, "{{section-content}}");
            var footer = Placeholder(document, "{{footer}}");
            if (title.Parent != content.Parent || title.ElementsAfterSelf().FirstOrDefault() != content)
                throw new InvalidDataException("The section placeholders must be adjacent paragraphs.");
            var remainingText = string.Concat(document.Descendants(Word + "p").Select(paragraph =>
                string.Concat(paragraph.Descendants(Word + "t").Select(text => text.Value))
                    .Replace("{{header}}", "", StringComparison.Ordinal)
                    .Replace("{{section-title}}", "", StringComparison.Ordinal)
                    .Replace("{{section-content}}", "", StringComparison.Ordinal)
                    .Replace("{{footer}}", "", StringComparison.Ordinal)));
            if (remainingText.Contains("{{", StringComparison.Ordinal)
                || remainingText.Contains("}}", StringComparison.Ordinal))
                throw new InvalidDataException("The resume template contains an unexpected placeholder.");
            SetText(header, _header);
            foreach (var section in _sections)
            {
                var heading = new XElement(title);
                var body = new XElement(content);
                SetText(heading, section.Title);
                SetText(body, section.Content);
                title.AddBeforeSelf(heading, body);
            }
            title.Remove();
            content.Remove();
            SetText(footer, _footer);
            entry.Delete();
            using var destination = archive.CreateEntry("word/document.xml").Open();
            document.Save(destination);
        }

        var docx = output.ToArray();
        return _format == ResumeFormat.Docx ? docx : await ConvertToPdf(docx);
    }

    private static XElement Placeholder(XDocument document, string marker)
    {
        var paragraphs = document.Descendants(Word + "p")
            .Where(paragraph => string.Concat(paragraph.Descendants(Word + "t").Select(text => text.Value))
                .Contains(marker, StringComparison.Ordinal))
            .ToArray();
        if (paragraphs.Length != 1
            || string.Concat(paragraphs[0].Descendants(Word + "t").Select(text => text.Value)) != marker)
            throw new InvalidDataException($"The resume template must contain one separate {marker} paragraph.");
        return paragraphs[0];
    }

    private static void SetText(XElement paragraph, string value)
    {
        XmlConvert.VerifyXmlChars(value);
        var textNodes = paragraph.Descendants(Word + "t").ToArray();
        var first = textNodes[0];
        var lines = value.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        first.Value = lines[0];
        first.SetAttributeValue(XNamespace.Xml + "space", "preserve");
        XElement previous = first;
        foreach (var line in lines.Skip(1))
        {
            var lineBreak = new XElement(Word + "br");
            var text = new XElement(Word + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), line);
            previous.AddAfterSelf(lineBreak, text);
            previous = text;
        }
        foreach (var text in textNodes.Skip(1))
            text.Remove();
    }

    private static async Task<byte[]> ConvertToPdf(byte[] docx)
    {
        var directory = Directory.CreateTempSubdirectory("rls-resume-template-");
        try
        {
            var inputPath = Path.Combine(directory.FullName, "resume.docx");
            await File.WriteAllBytesAsync(inputPath, docx);
            var profile = new Uri(Path.Combine(directory.FullName, "office-profile")).AbsoluteUri;
            var start = new ProcessStartInfo("libreoffice")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            foreach (var argument in new[] { $"-env:UserInstallation={profile}", "--headless", "--norestore",
                "--convert-to", "pdf:writer_pdf_Export", "--outdir", directory.FullName, inputPath })
                start.ArgumentList.Add(argument);
            using var process = Process.Start(start)
                ?? throw new InvalidOperationException("Could not start LibreOffice for the resume template.");
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
                throw new TimeoutException("Converting the resume template to PDF exceeded its time limit.");
            }
            var message = await stdout + Environment.NewLine + await stderr;
            var pdfPath = Path.Combine(directory.FullName, "resume.pdf");
            if (process.ExitCode != 0 || !File.Exists(pdfPath))
                throw new InvalidOperationException($"Resume PDF conversion failed (exit {process.ExitCode}): {message}");
            return await File.ReadAllBytesAsync(pdfPath);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}

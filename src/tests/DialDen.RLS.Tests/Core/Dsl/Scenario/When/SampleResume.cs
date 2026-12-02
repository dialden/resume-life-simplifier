using System.Globalization;
using System.Text;
using System.IO.Compression;

namespace DialDen.RLS.Tests.Core.Dsl.Scenario.When;

internal static class SampleResume
{
    public static Task<byte[]> LoadNamed(string fileName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        if (fileName.Contains('/') || fileName.Contains('\\') || Path.GetFileName(fileName) != fileName)
            throw new ArgumentException("A sample resume must be specified by file name only.", nameof(fileName));
        var folder = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "Pdf",
            ".docx" => "Docx",
            _ => throw new ArgumentException("A sample resume must be a PDF or DOCX file.", nameof(fileName))
        };
        return File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "SampleResumes", folder, fileName));
    }

    public static byte[] Create()
        => CreatePdf("BT /F1 14 Tf 40 250 Td (Alex Example - Software Engineer) Tj ET\n");

    private static byte[] CreatePdf(string content)
    {
        var document = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 300] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {content.Length} >>\nstream\n{content}endstream"
        ];
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(document.Length);
            document.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xref = document.Length;
        document.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            document.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }
        document.Append(CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(document.ToString());
    }

    public static byte[] CreateWordDocument(int pageCount = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageCount, 1);
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteEntry(zip, "[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                </Types>
                """);
            WriteEntry(zip, "_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);
            var paragraphs = string.Join("", Enumerable.Range(0, pageCount).Select(page =>
                $"""<w:p>{(page == 0 ? "" : "<w:r><w:br w:type=\"page\"/></w:r>")}<w:r><w:t>Alex Example</w:t></w:r></w:p>"""));
            WriteEntry(zip, "word/document.xml", $$"""
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body>{{paragraphs}}</w:body>
                </w:document>
                """);
        }
        return output.ToArray();
    }

    private static void WriteEntry(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(content);
    }
}

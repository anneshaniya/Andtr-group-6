using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using ANDtr.Web.Models;
namespace ANDtr.Web.Services;

public static class ReportDocumentService
{
    public static string[] Lines(Review review, IEnumerable<ReviewNotice> rows, bool comments, int[] commentIds) =>
        new[] { "ANDtr - Review findings", review.Title, review.Description,
            $"Author: {review.Employee.DisplayName}", $"Updated: {review.UpdatedAt:u}", "" }
        .Concat(rows.SelectMany(row => new[] {
            $"{row.Notice.Reference}: {row.Notice.Title}",
            $"Group: {row.GroupName} | Priority: {row.Priority}",
            row.Notice.Description, "Recommended action: " + row.Notice.RecommendedAction,
            comments || commentIds.Contains(row.Id) ? "Employee comment: " + row.EmployeeNote : "",
            comments || commentIds.Contains(row.Id) ? "Analysis: " + row.AnalysisFinding : "", "" })).ToArray();

    public static byte[] Word(IEnumerable<string> lines)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true)) {
            Write(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="utf-8"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>
                """);
            Write(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="utf-8"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>
                """);
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            var body = new XElement(w + "body", lines.Select(line => new XElement(w + "p", new XElement(w + "r", new XElement(w + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), line)))));
            body.Add(new XElement(w + "sectPr", new XElement(w + "pgSz", new XAttribute(w + "w", 11906), new XAttribute(w + "h", 16838))));
            Write(zip, "word/document.xml", new XDocument(new XElement(w + "document", new XAttribute(XNamespace.Xmlns + "w", w), body)).ToString());
        }
        return output.ToArray();
    }
    private static void Write(ZipArchive zip, string name, string content)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)); writer.Write(content);
    }

    // Self-contained PDF writer: a standard font, wrapped text and page/xref objects.
    // Word and HTML preview retain Unicode; the standard PDF font uses basic Latin text.
    public static byte[] Pdf(IEnumerable<string> lines)
    {
        var wrapped = lines.SelectMany(line => Wrap(Latin(line), 88)).ToArray();
        var pages = wrapped.Chunk(48).ToArray(); if (pages.Length == 0) pages = [new[] { "ANDtr" }];
        var objects = new List<string> { "", "", "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>" };
        var ids = new List<int>();
        foreach (var page in pages) {
            var id = objects.Count + 1; ids.Add(id);
            objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {id + 1} 0 R >>");
            var stream = "BT /F1 10 Tf 14 TL 48 790 Td\n" + string.Join("\n", page.Select(line => "(" + Escape(line) + ") Tj T*")) + "\nET\n";
            objects.Add($"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}endstream");
        }
        objects[0] = "<< /Type /Catalog /Pages 2 0 R >>";
        objects[1] = $"<< /Type /Pages /Count {ids.Count} /Kids [ {string.Join(" ", ids.Select(id => $"{id} 0 R"))} ] >>";
        var pdf = new StringBuilder("%PDF-1.4\n"); var offsets = new List<int> { 0 };
        for (var i = 0; i < objects.Count; i++) { offsets.Add(pdf.Length); pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n"); }
        var xref = pdf.Length; pdf.Append($"xref\n0 {offsets.Count}\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1)) pdf.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        pdf.Append($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    private static string Latin(string text) => string.Concat(text.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .Select(c => c is >= ' ' and <= '~' || c == '\n' ? c : ' '));
    private static IEnumerable<string> Wrap(string text, int width)
    {
        foreach (var paragraph in text.Replace("\r", "").Split('\n')) {
            var rest = paragraph;
            while (rest.Length > width) { var split = rest.LastIndexOf(' ', width); if (split < 1) split = width; yield return rest[..split]; rest = rest[split..].TrimStart(); }
            yield return rest;
        }
    }
}

using UglyToad.PdfPig;
using var doc = PdfDocument.Open(args[0]);
var sb = new System.Text.StringBuilder();
foreach (var page in doc.GetPages())
    sb.AppendLine($"=== PAGE {page.Number}").AppendLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(page));
File.WriteAllText(args[1], sb.ToString());
Console.WriteLine($"{doc.NumberOfPages} pages");

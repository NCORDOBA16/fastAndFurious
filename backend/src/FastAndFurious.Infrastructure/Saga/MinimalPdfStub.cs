using System.Text;

namespace FastAndFurious.Infrastructure.Saga;

internal static class MinimalPdfStub
{
    public static byte[] Create(long remesa)
    {
        var text = $"FastAndFurious saga PDF stub remesa {remesa}";
        var stream = $"BT /F1 12 Tf 72 720 Td ({text}) Tj ET";
        var builder = new StringBuilder();
        builder.AppendLine("%PDF-1.1");
        builder.AppendLine("1 0 obj<< /Type /Catalog /Pages 2 0 R >>endobj");
        builder.AppendLine("2 0 obj<< /Type /Pages /Kids [3 0 R] /Count 1 >>endobj");
        builder.AppendLine("3 0 obj<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources<< /Font<< /F1 5 0 R >> >> >>endobj");
        builder.AppendLine($"4 0 obj<< /Length {stream.Length} >>stream");
        builder.AppendLine(stream);
        builder.AppendLine("endstream endobj");
        builder.AppendLine("5 0 obj<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>endobj");
        builder.AppendLine("trailer<< /Root 1 0 R >>");
        builder.AppendLine("%%EOF");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }
}

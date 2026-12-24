using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace ElectronicStore.Services;

public static class ExcelReport
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Content = "http://schemas.openxmlformats.org/package/2006/content-types";

    public static void Save(string path, IReadOnlyList<object?[]> rows)
    {
        if (rows.Count == 0) throw new ArgumentException("Нет заголовков отчёта.");
        var columns = rows[0].Length;
        if (columns == 0 || rows.Any(r => r.Length != columns))
            throw new ArgumentException("Строки отчёта имеют разное число столбцов.");

        var widths = Enumerable.Range(0, columns)
            .Select(c => Math.Clamp(rows.Max(r => TextWidth(Display(r[c]))) + 4, 12, 65))
            .ToArray();

        var sheetData = new XElement(Main + "sheetData");
        for (var r = 0; r < rows.Count; r++)
        {
            var row = new XElement(Main + "row", new XAttribute("r", r + 1));
            var lineCount = 1;
            for (var c = 0; c < columns; c++)
            {
                var value = rows[r][c];
                var text = Display(value);
                var estimatedLines = text.Replace("\r", "").Split('\n')
                    .Sum(line => Math.Max(1, (int)Math.Ceiling(TextWidth(line) / Math.Max(1, widths[c] - 4))));
                lineCount = Math.Max(lineCount, estimatedLines);
                row.Add(Cell(ColumnName(c + 1) + (r + 1), value, r == 0));
            }
            row.SetAttributeValue("ht", Math.Min(409, Math.Max(r == 0 ? 24 : 18, lineCount * 17 + 5)));
            row.SetAttributeValue("customHeight", 1);
            sheetData.Add(row);
        }

        var range = $"A1:{ColumnName(columns)}{rows.Count}";
        var sheet = new XElement(Main + "worksheet",
            new XElement(Main + "dimension", new XAttribute("ref", range)),
            new XElement(Main + "sheetViews",
                new XElement(Main + "sheetView", new XAttribute("workbookViewId", 0),
                    new XElement(Main + "pane", new XAttribute("ySplit", 1),
                        new XAttribute("topLeftCell", "A2"), new XAttribute("activePane", "bottomLeft"),
                        new XAttribute("state", "frozen")))),
            new XElement(Main + "sheetFormatPr", new XAttribute("defaultRowHeight", 18)),
            new XElement(Main + "cols", widths.Select((w, i) => new XElement(Main + "col",
                new XAttribute("min", i + 1), new XAttribute("max", i + 1),
                new XAttribute("width", w.ToString("0.0", CultureInfo.InvariantCulture)),
                new XAttribute("customWidth", 1)))),
            sheetData,
            new XElement(Main + "autoFilter", new XAttribute("ref", range)));

        using var stream = File.Create(path);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Create);
        Write(zip, "[Content_Types].xml", new XElement(Content + "Types",
            new XElement(Content + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Content + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
            Override("/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"),
            Override("/xl/worksheets/sheet1.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"),
            Override("/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
        Write(zip, "_rels/.rels", Relationships(("rId1", "officeDocument", "xl/workbook.xml")));
        Write(zip, "xl/workbook.xml", new XElement(Main + "workbook",
            new XAttribute(XNamespace.Xmlns + "r", Rel),
            new XElement(Main + "sheets",
                new XElement(Main + "sheet", new XAttribute("name", "Отчёт"),
                    new XAttribute("sheetId", 1), new XAttribute(Rel + "id", "rId1")))));
        Write(zip, "xl/_rels/workbook.xml.rels", Relationships(
            ("rId1", "worksheet", "worksheets/sheet1.xml"), ("rId2", "styles", "styles.xml")));
        Write(zip, "xl/worksheets/sheet1.xml", sheet);
        Write(zip, "xl/styles.xml", Styles());
    }

    private static XElement Cell(string reference, object? value, bool header)
    {
        var cell = new XElement(Main + "c", new XAttribute("r", reference));
        if (value is DateTime date)
        {
            cell.SetAttributeValue("s", 3);
            cell.Add(new XElement(Main + "v", date.ToOADate().ToString(CultureInfo.InvariantCulture)));
        }
        else if (value is int or long or decimal or double or float)
        {
            cell.SetAttributeValue("s", value is decimal or double or float ? 2 : 0);
            cell.Add(new XElement(Main + "v", Convert.ToString(value, CultureInfo.InvariantCulture)));
        }
        else
        {
            cell.SetAttributeValue("s", header ? 1 : 0);
            cell.SetAttributeValue("t", "inlineStr");
            var text = Display(value);
            cell.Add(new XElement(Main + "is", new XElement(Main + "t",
                new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
        }
        return cell;
    }

    private static string Display(object? value) => value switch
    {
        null => "",
        DateTime date => date.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
        decimal money => money.ToString("0.00", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
    };

    private static double TextWidth(string text) => text.Replace("\r", "").Split('\n')
        .Max(line => line.Sum(ch => char.IsWhiteSpace(ch) ? 0.6 : "ШЩЖМФЮW@".Contains(char.ToUpperInvariant(ch)) ? 1.55 : char.IsUpper(ch) ? 1.25 : 1.05));

    private static string ColumnName(int column)
    {
        var name = "";
        while (column > 0) { column--; name = (char)('A' + column % 26) + name; column /= 26; }
        return name;
    }

    private static XElement Override(string part, string type) => new(Content + "Override",
        new XAttribute("PartName", part), new XAttribute("ContentType", type));

    private static XElement Relationships(params (string Id, string Type, string Target)[] relationships) =>
        new(PackageRel + "Relationships", relationships.Select(r => new XElement(PackageRel + "Relationship",
            new XAttribute("Id", r.Id), new XAttribute("Type", Rel.NamespaceName + "/" + r.Type),
            new XAttribute("Target", r.Target))));

    private static XElement Styles() => XElement.Parse("""
        <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
          <numFmts count="1"><numFmt numFmtId="164" formatCode="dd.mm.yyyy hh:mm"/></numFmts>
          <fonts count="2">
            <font><sz val="11"/><name val="Calibri"/></font>
            <font><b/><sz val="11"/><color rgb="FFFFFFFF"/><name val="Calibri"/></font>
          </fonts>
          <fills count="3">
            <fill><patternFill patternType="none"/></fill>
            <fill><patternFill patternType="gray125"/></fill>
            <fill><patternFill patternType="solid"><fgColor rgb="FF0F6CBD"/><bgColor indexed="64"/></patternFill></fill>
          </fills>
          <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
          <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
          <cellXfs count="4">
            <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf>
            <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1" applyAlignment="1"><alignment vertical="center" wrapText="1"/></xf>
            <xf numFmtId="2" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1" applyAlignment="1"><alignment vertical="center"/></xf>
            <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1" applyAlignment="1"><alignment vertical="center"/></xf>
          </cellXfs>
          <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
        </styleSheet>
        """);

    private static void Write(ZipArchive zip, string name, XElement xml)
    {
        using var stream = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), xml).Save(stream);
    }
}

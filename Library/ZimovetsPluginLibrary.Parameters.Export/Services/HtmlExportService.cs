using System;
using System.IO;
using System.Text;
using ZimovetsPluginLibrary.Parameters.Export.Models;
using ZimovetsPluginLibrary.Parameters.Export.Utils;

namespace ZimovetsPluginLibrary.Parameters.Export.Services
{
    public class HtmlExportService
    {
        public void Export(ExportTable table, string filePath)
        {
            StringBuilder html = new StringBuilder();

            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html>");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset=\"utf-8\" />");
            html.AppendLine("<title>" + ExportTextHelper.EscapeHtml(table.Title) + "</title>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: Segoe UI, Arial, sans-serif; margin: 24px; color: #2E2E38; background: #F2F2F2; }");
            html.AppendLine("h1 { font-size: 22px; margin: 0 0 8px 0; }");
            html.AppendLine(".meta { margin-bottom: 16px; color: #555; font-size: 13px; }");
            html.AppendLine(".meta div { margin-bottom: 4px; }");
            html.AppendLine("table { width: 100%; border-collapse: collapse; background: #FFFFFF; border: 1px solid #C8C8C8; }");
            html.AppendLine("th { background: #E8E8E8; text-align: left; padding: 8px; border: 1px solid #C8C8C8; font-size: 13px; }");
            html.AppendLine("td { padding: 8px; border: 1px solid #E0E0E0; font-size: 12px; vertical-align: top; }");
            html.AppendLine("tr:nth-child(even) td { background: #FAFAFA; }");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");

            html.AppendLine("<h1>" + ExportTextHelper.EscapeHtml(table.Title) + "</h1>");

            html.AppendLine("<div class=\"meta\">");
            html.AppendLine("<div><strong>Project:</strong> " + ExportTextHelper.EscapeHtml(table.ProjectName) + "</div>");
            html.AppendLine("<div><strong>Generated:</strong> " + ExportTextHelper.EscapeHtml(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")) + "</div>");
            html.AppendLine("<div><strong>Rows:</strong> " + ExportTextHelper.EscapeHtml(table.Rows.Count.ToString()) + "</div>");
            html.AppendLine("</div>");

            html.AppendLine("<table>");
            html.AppendLine("<thead><tr>");

            foreach (ExportColumn column in table.Columns)
            {
                html.AppendLine("<th>" + ExportTextHelper.EscapeHtml(column.Header) + "</th>");
            }

            html.AppendLine("</tr></thead>");
            html.AppendLine("<tbody>");

            foreach (ExportRow row in table.Rows)
            {
                html.AppendLine("<tr>");

                foreach (ExportColumn column in table.Columns)
                {
                    html.AppendLine("<td>" + ExportTextHelper.EscapeHtml(row.GetValue(column.Key)) + "</td>");
                }

                html.AppendLine("</tr>");
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            html.AppendLine("</body>");
            html.AppendLine("</html>");

            File.WriteAllText(filePath, html.ToString(), Encoding.UTF8);
        }
    }
}

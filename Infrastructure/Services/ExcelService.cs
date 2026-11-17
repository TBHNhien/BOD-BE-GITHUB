using Application.Common.Configs;
using Application.Interfaces.Services;
using ClosedXML.Excel;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Infrastructure.Services;

public class ExcelService(IOptions<AppConfig> appConfig) : IExcelService
{
    private readonly AppConfig _appConfig = appConfig.Value;

    public byte[] Export<T>(IList<T> data)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(typeof(T).Name);

        var properties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && !IsComplexType(p.PropertyType))
            .ToArray();

        for (int col = 0; col < properties.Length; col++)
        {
            var prop = properties[col];
            var headerName =
                prop.GetCustomAttribute<DisplayAttribute>()?.Name
                ?? prop.Name;

            var cell = worksheet.Cell(1, col + 1);
            cell.Value = headerName;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        for (int row = 0; row < data.Count; row++)
        {
            for(int col = 0; col < properties.Length; col++)
            {
                var value = properties[col].GetValue(data[row]);
                worksheet.Cell(row + 2, col + 1).Value = value?.ToString() ?? "";
            }
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static bool IsComplexType(Type type)
    {
        return type.IsClass
            && type != typeof(string)
            && !type.IsEnum;
    }
}
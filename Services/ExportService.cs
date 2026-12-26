using System.Globalization;
using ClosedXML.Excel;
using EstateBoard.Data;
using EstateBoard.Models;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using EstateUnit = EstateBoard.Models.Unit;

namespace EstateBoard.Services;

public static class ExportService
{
    private static readonly string PdfFontFamily;

    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;
        PdfFontFamily = RegisterArabicCapableFont();
    }

    private static string RegisterArabicCapableFont()
    {
        var candidates = new (string Family, string[] Files)[]
        {
            ("Tahoma", new[] { "tahoma.ttf", "tahomabd.ttf" }),
            ("Arial", new[] { "arial.ttf", "arialbd.ttf" }),
            ("Segoe UI", new[] { "segoeui.ttf", "segoeuib.ttf" })
        };

        string fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string appFontsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fonts");

        foreach (var (family, files) in candidates)
        {
            bool anyLoaded = false;
            foreach (var file in files)
            {
                string? path = ResolveFontPath(appFontsDir, fontsDir, file);
                if (path == null) continue;
                try
                {
                    using var stream = File.OpenRead(path);
                    FontManager.RegisterFont(stream);
                    anyLoaded = true;
                }
                catch
                {
                    // Continue to next font candidate
                }
            }

            if (anyLoaded) return family;
        }

        return "Tahoma";
    }

    private static string? ResolveFontPath(string appFontsDir, string systemFontsDir, string fileName)
    {
        string local = Path.Combine(appFontsDir, fileName);
        if (File.Exists(local)) return local;

        if (!string.IsNullOrWhiteSpace(systemFontsDir))
        {
            string sys = Path.Combine(systemFontsDir, fileName);
            if (File.Exists(sys)) return sys;
        }

        return null;
    }

    // --- Excel Export (Multi-sheet + RTL) ---
    public static void ExportBuildingToExcel(
        Project project,
        Building building,
        List<EstateUnit> units,
        List<Installment> installments,
        BuildingStats stats,
        string filePath)
    {
        bool isRtl = LocalizationService.IsArabic;
        string fontName = isRtl ? "Tahoma" : "Segoe UI";
        var textAlign = isRtl ? XLAlignmentHorizontalValues.Right : XLAlignmentHorizontalValues.Left;

        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = fontName;

        // Sheet 1: Executive Summary
        var summaryWs = workbook.Worksheets.Add(LocalizationService.T("Export.SheetSummary"));
        summaryWs.RightToLeft = isRtl;

        summaryWs.Cell(1, 1).Value = $"{project.Name} — {building.Name}";
        summaryWs.Cell(1, 1).Style.Font.Bold = true;
        summaryWs.Cell(1, 1).Style.Font.FontSize = 16;
        summaryWs.Cell(1, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");

        string locText = string.IsNullOrWhiteSpace(project.Location) ? "—" : project.Location;
        summaryWs.Cell(2, 1).Value = $"{LocalizationService.T("Export.Location")}: {locText}   |   {LocalizationService.T("Export.Generated")}: {DateTime.Now:yyyy-MM-dd HH:mm}";
        summaryWs.Cell(2, 1).Style.Font.FontColor = XLColor.FromHtml("#64748B");

        var kpis = new (string Label, object Value, string? NumFmt)[]
        {
            (LocalizationService.T("Kpi.Units"), stats.TotalUnits, "#,##0"),
            (LocalizationService.T("Export.KpiAvailable"), stats.AvailableCount, "#,##0"),
            (LocalizationService.T("Export.KpiReserved"), stats.ReservedCount, "#,##0"),
            (LocalizationService.T("Export.KpiSold"), stats.SoldCount, "#,##0"),
            (LocalizationService.T("Kpi.Occupancy"), stats.OccupancyPercent / 100.0, "0.0%"),
            (LocalizationService.T("Kpi.PortfolioValue"), stats.TotalPortfolioValue, CurrencyService.GetExcelFormat(stats.PrimaryCurrency)),
            (LocalizationService.T("Export.KpiDownPayments"), stats.CollectedDownPayments, CurrencyService.GetExcelFormat(stats.PrimaryCurrency)),
            (LocalizationService.T("Export.KpiPaidInst"), stats.PaidInstallments, CurrencyService.GetExcelFormat(stats.PrimaryCurrency)),
            (LocalizationService.T("Kpi.Collected"), stats.TotalCollected, CurrencyService.GetExcelFormat(stats.PrimaryCurrency)),
            (LocalizationService.T("Kpi.Receivables"), stats.RemainingReceivables, CurrencyService.GetExcelFormat(stats.PrimaryCurrency)),
            (LocalizationService.T("Kpi.Overdue"), stats.OverdueInstallmentsCount, "#,##0"),
            (LocalizationService.T("Export.KpiOverdueAmount"), stats.OverdueAmount, CurrencyService.GetExcelFormat(stats.PrimaryCurrency))
        };

        summaryWs.Cell(4, 1).Value = LocalizationService.T("Export.Metric");
        summaryWs.Cell(4, 2).Value = LocalizationService.T("Export.Value");
        var hdrRange = summaryWs.Range(4, 1, 4, 2);
        hdrRange.Style.Font.Bold = true;
        hdrRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        hdrRange.Style.Font.FontColor = XLColor.White;
        hdrRange.Style.Alignment.Horizontal = textAlign;

        for (int i = 0; i < kpis.Length; i++)
        {
            int r = 5 + i;
            summaryWs.Cell(r, 1).Value = kpis[i].Label;
            summaryWs.Cell(r, 1).Style.Font.Bold = true;
            summaryWs.Cell(r, 1).Style.Alignment.Horizontal = textAlign;

            var valCell = summaryWs.Cell(r, 2);
            switch (kpis[i].Value)
            {
                case int iv: valCell.Value = iv; break;
                case double dv: valCell.Value = dv; break;
                case decimal mv: valCell.Value = mv; break;
                default: valCell.Value = kpis[i].Value?.ToString() ?? ""; break;
            }
            if (!string.IsNullOrEmpty(kpis[i].NumFmt))
                valCell.Style.NumberFormat.Format = kpis[i].NumFmt!;

            if (i % 2 == 1)
                summaryWs.Range(r, 1, r, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
        }
        summaryWs.Range(4, 1, 4 + kpis.Length, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        summaryWs.Columns().AdjustToContents();

        // Sheet 2: Units Inventory
        var ws = workbook.Worksheets.Add(LocalizationService.T("Export.SheetUnits"));
        ws.RightToLeft = isRtl;

        ws.Cell(1, 1).Value = $"{project.Name} — {building.Name} ({LocalizationService.T("Export.SheetUnits")})";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Range(1, 1, 1, 13).Merge();
        ws.Cell(1, 1).Style.Alignment.Horizontal = textAlign;

        string[] headers =
        {
            LocalizationService.T("Export.ColUnit"),
            LocalizationService.T("Export.ColFloor"),
            LocalizationService.T("Export.ColType"),
            LocalizationService.T("Export.ColRooms"),
            LocalizationService.T("Export.ColStatus"),
            LocalizationService.T("Export.ColArea"),
            LocalizationService.T("Export.ColCurrency"),
            LocalizationService.T("Export.ColPrice"),
            LocalizationService.T("Export.ColDownPayment"),
            LocalizationService.T("Export.ColPaidInst"),
            LocalizationService.T("Export.ColBalance"),
            LocalizationService.T("Export.ColBuyer"),
            LocalizationService.T("Export.ColPhone")
        };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(3, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int row = 4;
        var orderedUnits = units.OrderByDescending(u => u.Level).ThenBy(u => u.UnitNumber).ToList();
        foreach (var unit in orderedUnits)
        {
            string fmt = CurrencyService.GetExcelFormat(unit.CurrencyCode);
            ws.Cell(row, 1).Value = unit.UnitNumber;
            ws.Cell(row, 2).Value = unit.Level;
            ws.Cell(row, 3).Value = LocalizationService.TranslateUnitType(unit.UnitType);
            ws.Cell(row, 4).Value = unit.Rooms;
            ws.Cell(row, 5).Value = LocalizationService.TranslateStatus(unit.Status);
            ws.Cell(row, 6).Value = unit.AreaSqm;
            ws.Cell(row, 7).Value = unit.CurrencyCode;
            ws.Cell(row, 8).Value = unit.Price;
            ws.Cell(row, 8).Style.NumberFormat.Format = fmt;
            ws.Cell(row, 9).Value = unit.DownPayment;
            ws.Cell(row, 9).Style.NumberFormat.Format = fmt;
            ws.Cell(row, 10).Value = unit.PaidInstallmentsTotal;
            ws.Cell(row, 10).Style.NumberFormat.Format = fmt;
            ws.Cell(row, 11).FormulaA1 = $"=MAX(0,H{row}-I{row}-J{row})";
            ws.Cell(row, 11).Style.NumberFormat.Format = fmt;
            ws.Cell(row, 12).Value = unit.BuyerName;
            ws.Cell(row, 13).Value = unit.BuyerPhone;

            ws.Cell(row, 12).Style.Alignment.Horizontal = textAlign;
            var statusCell = ws.Cell(row, 5);
            statusCell.Style.Font.Bold = true;
            statusCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            statusCell.Style.Fill.BackgroundColor = unit.Status switch
            {
                "Available" => XLColor.FromHtml("#DCFCE7"),
                "Reserved" => XLColor.FromHtml("#FEF3C7"),
                "Sold" => XLColor.FromHtml("#FEE2E2"),
                _ => XLColor.White
            };

            row++;
        }

        if (orderedUnits.Count > 0)
        {
            ws.Cell(row, 1).Value = LocalizationService.T("Export.Total");
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 8).FormulaA1 = $"=SUM(H4:H{row - 1})";
            ws.Cell(row, 9).FormulaA1 = $"=SUM(I4:I{row - 1})";
            ws.Cell(row, 10).FormulaA1 = $"=SUM(J4:J{row - 1})";
            ws.Cell(row, 11).FormulaA1 = $"=SUM(K4:K{row - 1})";
            string totalFmt = CurrencyService.GetExcelFormat(stats.PrimaryCurrency);
            for (int c = 8; c <= 11; c++)
            {
                ws.Cell(row, c).Style.NumberFormat.Format = totalFmt;
                ws.Cell(row, c).Style.Font.Bold = true;
            }
            ws.Range(row, 1, row, 13).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        }

        ws.SheetView.FreezeRows(3);
        ws.Range(3, 1, Math.Max(3, row - 1), 13).SetAutoFilter();
        ws.Columns().AdjustToContents();

        // Sheet 3: Installments Schedule
        var instWs = workbook.Worksheets.Add(LocalizationService.T("Export.SheetInstallments"));
        instWs.RightToLeft = isRtl;

        string[] iHeaders =
        {
            LocalizationService.T("Installments.ColUnit"),
            LocalizationService.T("Installments.ColBuyer"),
            LocalizationService.T("Installments.ColNum"),
            LocalizationService.T("Installments.ColDueDate"),
            LocalizationService.T("Statement.ColScheduled"),
            LocalizationService.T("Statement.ColPaidAmt"),
            LocalizationService.T("Export.ColCurrency"),
            LocalizationService.T("Installments.ColStatus"),
            LocalizationService.T("Statement.ColMethod"),
            LocalizationService.T("Statement.ColRef"),
            LocalizationService.T("Installments.ColPaidDate"),
            LocalizationService.T("Installments.ColNotes")
        };

        for (int i = 0; i < iHeaders.Length; i++)
        {
            var cell = instWs.Cell(1, i + 1);
            cell.Value = iHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int iRow = 2;
        foreach (var inst in installments)
        {
            string fmt = CurrencyService.GetExcelFormat(inst.CurrencyCode);
            instWs.Cell(iRow, 1).Value = inst.UnitNumber;
            instWs.Cell(iRow, 2).Value = inst.BuyerName;
            instWs.Cell(iRow, 2).Style.Alignment.Horizontal = textAlign;
            instWs.Cell(iRow, 3).Value = inst.InstallmentNumber;
            instWs.Cell(iRow, 4).Value = inst.DueDate.ToString("yyyy-MM-dd");
            instWs.Cell(iRow, 5).Value = inst.Amount;
            instWs.Cell(iRow, 5).Style.NumberFormat.Format = fmt;
            instWs.Cell(iRow, 6).Value = inst.EffectivePaidAmount;
            instWs.Cell(iRow, 6).Style.NumberFormat.Format = fmt;
            instWs.Cell(iRow, 7).Value = inst.CurrencyCode;

            string statusKey = inst.IsPaid ? "Paid" : (inst.IsOverdue ? "Overdue" : (inst.IsPartiallyPaid ? "Partial" : "Pending"));
            string statusLabel = statusKey switch
            {
                "Paid" => LocalizationService.T("Installments.StatusPaid"),
                "Overdue" => LocalizationService.T("Installments.StatusOverdue"),
                "Partial" => LocalizationService.T("Payment.StatusPartial"),
                _ => LocalizationService.T("Installments.StatusPending")
            };

            instWs.Cell(iRow, 8).Value = statusLabel;
            instWs.Cell(iRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            instWs.Cell(iRow, 8).Style.Fill.BackgroundColor = statusKey switch
            {
                "Paid" => XLColor.FromHtml("#DCFCE7"),
                "Overdue" => XLColor.FromHtml("#FEE2E2"),
                "Partial" => XLColor.FromHtml("#DBEAFE"),
                _ => XLColor.FromHtml("#FEF3C7")
            };
            instWs.Cell(iRow, 9).Value = inst.PaymentMethod;
            instWs.Cell(iRow, 10).Value = inst.ReferenceNumber;
            instWs.Cell(iRow, 11).Value = inst.PaidDate?.ToString("yyyy-MM-dd") ?? "";
            instWs.Cell(iRow, 12).Value = inst.Notes;
            instWs.Cell(iRow, 12).Style.Alignment.Horizontal = textAlign;
            iRow++;
        }

        instWs.SheetView.FreezeRows(1);
        instWs.Columns().AdjustToContents();

        workbook.SaveAs(filePath);
    }

    // --- Excel Import (Units) ---
    public static (int Added, int Updated) ImportUnitsFromExcel(string filePath, int buildingId, EstateRepository repo)
    {
        using var workbook = new XLWorkbook(filePath);
        var ws = workbook.Worksheets.FirstOrDefault(s =>
                     s.Name.Contains("Unit", StringComparison.OrdinalIgnoreCase) ||
                     s.Name.Contains("الوحدات", StringComparison.OrdinalIgnoreCase))
                 ?? workbook.Worksheets.First();

        // Detect header row (row 1 or row 3 for our own exports)
        int headerRow = 1;
        for (int r = 1; r <= Math.Min(6, ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            string c1 = ws.Cell(r, 1).GetString().Trim();
            if (c1.Equals("Unit", StringComparison.OrdinalIgnoreCase) ||
                c1.Equals("UnitNumber", StringComparison.OrdinalIgnoreCase) ||
                c1.Contains("الوحدة", StringComparison.OrdinalIgnoreCase))
            {
                headerRow = r;
                break;
            }
        }

        int lastRow = ws.LastRowUsed()?.RowNumber() ?? headerRow;
        var existingUnits = repo.GetUnitsByBuilding(buildingId)
            .ToDictionary(u => u.UnitNumber.Trim(), StringComparer.OrdinalIgnoreCase);

        int added = 0;
        int updated = 0;

        for (int r = headerRow + 1; r <= lastRow; r++)
        {
            string unitNum = ws.Cell(r, 1).GetString().Trim();
            if (string.IsNullOrWhiteSpace(unitNum) ||
                unitNum.Equals("TOTAL", StringComparison.OrdinalIgnoreCase) ||
                unitNum.Equals("الإجمالي", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            int level = Math.Max(1, ParseInt(ws.Cell(r, 2), 1));
            string unitType = NormalizeUnitType(ws.Cell(r, 3).GetString().Trim());
            int rooms = Math.Max(0, ParseInt(ws.Cell(r, 4), 3));
            string status = NormalizeStatus(ws.Cell(r, 5).GetString().Trim());
            double area = Math.Max(1, ParseDouble(ws.Cell(r, 6), 120));
            string curr = CurrencyService.Normalize(ws.Cell(r, 7).GetString().Trim());
            if (!CurrencyService.SupportedCurrencies.Contains(curr)) curr = "USD";
            decimal price = Math.Max(0, ParseDecimal(ws.Cell(r, 8), 0));
            decimal down = Math.Max(0, ParseDecimal(ws.Cell(r, 9), 0));
            string buyer = ws.Cell(r, 12).GetString().Trim();
            string phone = ws.Cell(r, 13).GetString().Trim();

            if (existingUnits.TryGetValue(unitNum, out var existing))
            {
                existing.Level = level;
                existing.UnitType = unitType;
                existing.Rooms = rooms;
                existing.Status = status;
                existing.AreaSqm = area;
                existing.CurrencyCode = curr;
                existing.Price = price;
                existing.DownPayment = down;
                existing.BuyerName = buyer;
                existing.BuyerPhone = phone;
                repo.UpdateUnit(existing);
                updated++;
            }
            else
            {
                repo.AddUnit(new EstateUnit
                {
                    BuildingId = buildingId,
                    Level = level,
                    UnitNumber = unitNum,
                    UnitType = unitType,
                    Rooms = rooms,
                    Status = status,
                    AreaSqm = area,
                    CurrencyCode = curr,
                    Price = price,
                    DownPayment = down,
                    BuyerName = buyer,
                    BuyerPhone = phone
                });
                added++;
            }
        }

        repo.LogActivity("Excel Import", $"Building #{buildingId}", $"Added {added}, Updated {updated} from {Path.GetFileName(filePath)}");
        return (added, updated);
    }

    private static string NormalizeStatus(string raw) => raw.ToLowerInvariant() switch
    {
        "sold" or "مباع" => "Sold",
        "reserved" or "محجوز" => "Reserved",
        _ => "Available"
    };

    private static string NormalizeUnitType(string raw) => raw.ToLowerInvariant() switch
    {
        "duplex" or "دوبلكس" => "Duplex",
        "penthouse" or "بنتهاوس" => "Penthouse",
        "shop" or "محل تجاري" => "Shop",
        "office" or "مكتب" => "Office",
        _ => "Apartment"
    };

    private static int ParseInt(IXLCell cell, int fallback) =>
        cell.TryGetValue<int>(out var v) ? v : (int.TryParse(cell.GetString(), out var s) ? s : fallback);

    private static double ParseDouble(IXLCell cell, double fallback) =>
        cell.TryGetValue<double>(out var v) ? v : (double.TryParse(cell.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var s) ? s : fallback);

    private static decimal ParseDecimal(IXLCell cell, decimal fallback) =>
        cell.TryGetValue<decimal>(out var v) ? v : (decimal.TryParse(cell.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var s) ? s : fallback);

    // --- Building Executive PDF Report ---
    public static void ExportBuildingToPdf(
        Project project,
        Building building,
        List<EstateUnit> units,
        BuildingStats stats,
        string filePath)
    {
        bool isRtl = LocalizationService.IsArabic;
        var ordered = units.OrderByDescending(u => u.Level).ThenBy(u => u.UnitNumber).ToList();

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28);
                if (isRtl) page.ContentFromRightToLeft();

                page.DefaultTextStyle(x => x
                    .FontFamily(PdfFontFamily)
                    .FontSize(9.5f)
                    .FontColor(Colors.BlueGrey.Darken4));

                page.Header().BorderBottom(2).BorderColor(Colors.Blue.Darken2).PaddingBottom(8).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text($"{project.Name} — {building.Name}")
                            .FontSize(17).Bold().FontColor(Colors.Blue.Darken3);

                        string loc = string.IsNullOrWhiteSpace(project.Location) ? "—" : project.Location;
                        col.Item().Text($"{LocalizationService.T("Export.Location")}: {loc}  |  {building.NumberOfLevels} {LocalizationService.T("Export.Floors")}  •  {stats.TotalUnits} {LocalizationService.T("Export.Units")}")
                            .FontSize(9).FontColor(Colors.Grey.Darken2);
                    });

                    row.ConstantItem(175).Column(col =>
                    {
                        var badgeItem = isRtl ? col.Item().AlignLeft() : col.Item().AlignRight();
                        badgeItem.Text(LocalizationService.T("Export.ReportBadge"))
                            .FontSize(9).Bold().FontColor(Colors.Blue.Darken2);

                        var dateItem = isRtl ? col.Item().AlignLeft() : col.Item().AlignRight();
                        dateItem.Text(DateTime.Now.ToString("yyyy-MM-dd HH:mm"))
                            .FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Row(kpiRow =>
                    {
                        kpiRow.Spacing(8);
                        AddPdfKpi(kpiRow, LocalizationService.T("Kpi.Units"), $"{stats.TotalUnits} ({stats.OccupancyPercent:0}% {LocalizationService.T("Export.Occupied")})", Colors.Blue.Lighten5, Colors.Blue.Darken3);
                        AddPdfKpi(kpiRow, LocalizationService.T("Kpi.PortfolioValue"), CurrencyService.Format(stats.TotalPortfolioValue, stats.PrimaryCurrency), Colors.Grey.Lighten4, Colors.BlueGrey.Darken4);
                        AddPdfKpi(kpiRow, LocalizationService.T("Kpi.Collected"), CurrencyService.Format(stats.TotalCollected, stats.PrimaryCurrency), Colors.Green.Lighten5, Colors.Green.Darken3);
                        AddPdfKpi(kpiRow, LocalizationService.T("Kpi.Receivables"), CurrencyService.Format(stats.RemainingReceivables, stats.PrimaryCurrency), Colors.Amber.Lighten5, Colors.Orange.Darken3);
                        AddPdfKpi(kpiRow, LocalizationService.T("Kpi.Overdue"), $"{stats.OverdueInstallmentsCount} ({CurrencyService.Format(stats.OverdueAmount, stats.PrimaryCurrency)})", Colors.Red.Lighten5, Colors.Red.Darken3);
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(1.1f);
                            cols.RelativeColumn(0.6f);
                            cols.RelativeColumn(1.0f);
                            cols.RelativeColumn(1.0f);
                            cols.RelativeColumn(0.9f);
                            cols.RelativeColumn(1.3f);
                            cols.RelativeColumn(1.3f);
                            cols.RelativeColumn(1.3f);
                            cols.RelativeColumn(1.6f);
                        });

                        table.Header(header =>
                        {
                            string[] cols =
                            {
                                LocalizationService.T("Export.ColUnit"),
                                LocalizationService.T("Export.ColFloor"),
                                LocalizationService.T("Export.ColType"),
                                LocalizationService.T("Export.ColStatus"),
                                LocalizationService.T("Export.ColArea"),
                                LocalizationService.T("Export.ColPrice"),
                                LocalizationService.T("Export.ColCollected"),
                                LocalizationService.T("Export.ColBalance"),
                                LocalizationService.T("Export.ColBuyer")
                            };

                            foreach (var h in cols)
                            {
                                header.Cell().Background(Colors.BlueGrey.Darken4).Padding(6)
                                    .Text(h).FontColor(Colors.White).Bold().FontSize(9);
                            }
                        });

                        for (int idx = 0; idx < ordered.Count; idx++)
                        {
                            var u = ordered[idx];
                            var bg = idx % 2 == 1 ? Colors.Grey.Lighten5 : Colors.White;
                            var statusColor = u.Status switch
                            {
                                "Available" => Colors.Green.Darken2,
                                "Reserved" => Colors.Orange.Darken2,
                                "Sold" => Colors.Red.Darken2,
                                _ => Colors.Grey.Darken2
                            };

                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(u.UnitNumber).Bold();
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(u.Level.ToString());
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(LocalizationService.TranslateUnitType(u.UnitType));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(LocalizationService.TranslateStatus(u.Status)).FontColor(statusColor).Bold();
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text($"{u.AreaSqm:N0} m²");
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(CurrencyService.Format(u.Price, u.CurrencyCode));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(CurrencyService.Format(u.TotalCollected, u.CurrencyCode));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(CurrencyService.Format(u.RemainingBalance, u.CurrencyCode));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(string.IsNullOrWhiteSpace(u.BuyerName) ? "—" : u.BuyerName);
                        }
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span(LocalizationService.T("Export.FooterPrefix"));
                    x.CurrentPageNumber();
                    x.Span(LocalizationService.T("Export.FooterOf"));
                    x.TotalPages();
                });
            });
        }).GeneratePdf(filePath);
    }

    // --- Single-Unit Client Payment Statement & Receipt PDF ---
    public static void ExportUnitStatementToPdf(
        Project? project,
        Building? building,
        EstateUnit unit,
        List<Installment> installments,
        string filePath)
    {
        bool isRtl = LocalizationService.IsArabic;
        decimal paidInstallments = installments.Sum(i => i.EffectivePaidAmount);
        decimal totalCollected = unit.DownPayment + paidInstallments;
        decimal remaining = Math.Max(0m, unit.Price - totalCollected);

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                if (isRtl) page.ContentFromRightToLeft();

                page.DefaultTextStyle(x => x
                    .FontFamily(PdfFontFamily)
                    .FontSize(9.5f)
                    .FontColor(Colors.BlueGrey.Darken4));

                page.Header().BorderBottom(2).BorderColor(Colors.Blue.Darken2).PaddingBottom(10).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(LocalizationService.T("Statement.Title"))
                            .FontSize(15).Bold().FontColor(Colors.Blue.Darken3);
                        col.Item().Text($"{project?.Name ?? LocalizationService.T("App.Brand")}  —  {building?.Name ?? ""}")
                            .FontSize(10).FontColor(Colors.Grey.Darken2);
                    });

                    row.ConstantItem(140).Column(col =>
                    {
                        var r1 = isRtl ? col.Item().AlignLeft() : col.Item().AlignRight();
                        r1.Text($"{LocalizationService.T("Export.ColUnit")}: {unit.UnitNumber}").Bold().FontSize(11);
                        var r2 = isRtl ? col.Item().AlignLeft() : col.Item().AlignRight();
                        r2.Text(DateTime.Now.ToString("yyyy-MM-dd")).FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    });
                });

                page.Content().PaddingVertical(14).Column(col =>
                {
                    col.Spacing(14);

                    // Unit & Buyer Info Cards
                    col.Item().Row(infoRow =>
                    {
                        infoRow.Spacing(12);
                        infoRow.RelativeItem().Background(Colors.Grey.Lighten4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Spacing(3);
                            c.Item().Text(LocalizationService.T("Statement.UnitSpecs")).Bold().FontColor(Colors.Blue.Darken3);
                            c.Item().Text($"{LocalizationService.T("Export.ColUnit")}: {unit.UnitNumber}  ({LocalizationService.T("Export.ColFloor")} {unit.Level})");
                            c.Item().Text($"{LocalizationService.T("Export.ColType")}: {LocalizationService.TranslateUnitType(unit.UnitType)}  •  {unit.Rooms} {LocalizationService.T("Board.Rooms")}  •  {unit.AreaSqm:N0} m²");
                            c.Item().Text($"{LocalizationService.T("Export.ColStatus")}: {LocalizationService.TranslateStatus(unit.Status)}");
                        });

                        infoRow.RelativeItem().Background(Colors.Grey.Lighten4).Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Spacing(3);
                            c.Item().Text(LocalizationService.T("Statement.BuyerSpecs")).Bold().FontColor(Colors.Blue.Darken3);
                            c.Item().Text($"{LocalizationService.T("Export.ColBuyer")}: {(string.IsNullOrWhiteSpace(unit.BuyerName) ? "—" : unit.BuyerName)}");
                            c.Item().Text($"{LocalizationService.T("Export.ColPhone")}: {(string.IsNullOrWhiteSpace(unit.BuyerPhone) ? "—" : unit.BuyerPhone)}");
                            c.Item().Text($"{LocalizationService.T("Unit.SaleDate")} {(unit.SaleDate.HasValue ? unit.SaleDate.Value.ToString("yyyy-MM-dd") : "—")}");
                        });
                    });

                    // Financial Summary Strip
                    col.Item().Row(finRow =>
                    {
                        finRow.Spacing(8);
                        AddPdfKpi(finRow, LocalizationService.T("Export.ColPrice"), CurrencyService.Format(unit.Price, unit.CurrencyCode, true), Colors.Grey.Lighten4, Colors.BlueGrey.Darken4);
                        AddPdfKpi(finRow, LocalizationService.T("Export.ColDownPayment"), CurrencyService.Format(unit.DownPayment, unit.CurrencyCode, true), Colors.Blue.Lighten5, Colors.Blue.Darken3);
                        AddPdfKpi(finRow, LocalizationService.T("Kpi.Collected"), CurrencyService.Format(totalCollected, unit.CurrencyCode, true), Colors.Green.Lighten5, Colors.Green.Darken3);
                        AddPdfKpi(finRow, LocalizationService.T("Kpi.Receivables"), CurrencyService.Format(remaining, unit.CurrencyCode, true), Colors.Amber.Lighten5, Colors.Orange.Darken3);
                    });

                    // Installments Table
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn(0.5f);
                            cols.RelativeColumn(1.2f);
                            cols.RelativeColumn(1.3f);
                            cols.RelativeColumn(1.3f);
                            cols.RelativeColumn(1.1f);
                            cols.RelativeColumn(1.0f);
                            cols.RelativeColumn(1.0f);
                            cols.RelativeColumn(1.1f);
                        });

                        table.Header(header =>
                        {
                            string[] cols =
                            {
                                "#",
                                LocalizationService.T("Installments.ColDueDate"),
                                LocalizationService.T("Statement.ColScheduled"),
                                LocalizationService.T("Statement.ColPaidAmt"),
                                LocalizationService.T("Installments.ColStatus"),
                                LocalizationService.T("Statement.ColMethod"),
                                LocalizationService.T("Statement.ColRef"),
                                LocalizationService.T("Installments.ColPaidDate")
                            };
                            foreach (var h in cols)
                            {
                                header.Cell().Background(Colors.BlueGrey.Darken4).Padding(5)
                                    .Text(h).FontColor(Colors.White).Bold().FontSize(8.5f);
                            }
                        });

                        for (int idx = 0; idx < installments.Count; idx++)
                        {
                            var inst = installments[idx];
                            var bg = idx % 2 == 1 ? Colors.Grey.Lighten5 : Colors.White;
                            string statusText = inst.IsPaid
                                ? LocalizationService.T("Installments.StatusPaid")
                                : (inst.IsOverdue ? LocalizationService.T("Installments.StatusOverdue") : (inst.IsPartiallyPaid ? LocalizationService.T("Payment.StatusPartial") : LocalizationService.T("Installments.StatusPending")));

                            var stColor = inst.IsPaid ? Colors.Green.Darken2 : (inst.IsOverdue ? Colors.Red.Darken2 : Colors.Orange.Darken2);

                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(inst.InstallmentNumber.ToString());
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(inst.DueDate.ToString("yyyy-MM-dd"));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(CurrencyService.Format(inst.Amount, unit.CurrencyCode, true));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(CurrencyService.Format(inst.EffectivePaidAmount, unit.CurrencyCode, true));
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(statusText).FontColor(stColor).Bold();
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(inst.PaymentMethod);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(string.IsNullOrWhiteSpace(inst.ReferenceNumber) ? "—" : inst.ReferenceNumber);
                            table.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(inst.PaidDate?.ToString("yyyy-MM-dd") ?? "—");
                        }
                    });

                    // Signatures
                    col.Item().PaddingTop(28).Row(sigRow =>
                    {
                        sigRow.Spacing(40);
                        sigRow.RelativeItem().Column(c =>
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Darken1).Height(26);
                            c.Item().PaddingTop(4).AlignCenter().Text(LocalizationService.T("Statement.SignatureBuyer")).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                        });
                        sigRow.RelativeItem().Column(c =>
                        {
                            c.Item().BorderBottom(1).BorderColor(Colors.Grey.Darken1).Height(26);
                            c.Item().PaddingTop(4).AlignCenter().Text(LocalizationService.T("Statement.SignatureOffice")).FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                        });
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span(LocalizationService.T("Export.FooterPrefix"));
                    x.CurrentPageNumber();
                    x.Span(LocalizationService.T("Export.FooterOf"));
                    x.TotalPages();
                });
            });
        }).GeneratePdf(filePath);
    }

    private static void AddPdfKpi(RowDescriptor row, string label, string value, string bgColor, string accentColor)
    {
        row.RelativeItem().Background(bgColor).Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken2);
            c.Item().PaddingTop(2).Text(value).FontSize(10.5f).Bold().FontColor(accentColor);
        });
    }
}

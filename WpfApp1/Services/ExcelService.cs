using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;
using WpfApp1.Models;

namespace WpfApp1.Services
{
    public static class ExcelService
    {
        public static void Export(string path,
                                  TransportProblem problem,
                                  int[,] planNW, long costNW,
                                  int[,] planMC, long costMC,
                                  int[,] planOpt, long costOpt,
                                  string potentialLog)
        {
            using (XLWorkbook wb = new XLWorkbook())
            {
                IXLWorksheet ws = wb.Worksheets.Add("Результат");

                int row = 1;
                ws.Cell(row, 1).Value = "Транспортная задача — результаты";
                ws.Range(row, 1, row, problem.N + 2).Merge();
                ws.Cell(row, 1).Style.Font.Bold = true;
                ws.Cell(row, 1).Style.Font.FontSize = 14;
                ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                row += 2;

                row = WriteCostMatrix(ws, row, problem);
                row += 2;

                if (planNW != null)
                    row = WritePlan(ws, row, problem, planNW,
                        "1. Метод северо-западного угла (F = " + costNW + ")") + 2;

                if (planMC != null)
                    row = WritePlan(ws, row, problem, planMC,
                        "2. Метод минимального элемента (F = " + costMC + ")") + 2;

                if (planOpt != null)
                    row = WritePlan(ws, row, problem, planOpt,
                        "3. Метод потенциалов — ОПТИМУМ (F = " + costOpt + ")") + 2;

                ws.Cell(row, 1).Value = "Сравнение методов";
                ws.Cell(row, 1).Style.Font.Bold = true;
                row++;
                ws.Cell(row, 1).Value = "Метод";
                ws.Cell(row, 2).Value = "Стоимость";
                ws.Cell(row, 1).Style.Font.Bold = true;
                ws.Cell(row, 2).Style.Font.Bold = true;
                row++;
                if (planNW != null) { ws.Cell(row, 1).Value = "С-З угол"; ws.Cell(row, 2).Value = costNW; row++; }
                if (planMC != null) { ws.Cell(row, 1).Value = "Мин. элемент"; ws.Cell(row, 2).Value = costMC; row++; }
                if (planOpt != null) { ws.Cell(row, 1).Value = "Оптимум"; ws.Cell(row, 2).Value = costOpt; row++; }
                row++;

                if (!string.IsNullOrWhiteSpace(potentialLog))
                {
                    ws.Cell(row, 1).Value = "Журнал метода потенциалов";
                    ws.Cell(row, 1).Style.Font.Bold = true;
                    row++;
                    string[] lines = potentialLog.Split('\n');
                    foreach (string line in lines)
                    {
                        ws.Cell(row, 1).Value = line.TrimEnd('\r');
                        row++;
                    }
                }

                ws.Columns().AdjustToContents();
                wb.SaveAs(path);
            }
        }

        private static int WriteCostMatrix(IXLWorksheet ws, int row, TransportProblem p)
        {
            ws.Cell(row, 1).Value = "Матрица стоимостей";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;

            ws.Cell(row, 1).Value = "";
            for (int j = 0; j < p.N; j++)
                ws.Cell(row, j + 2).Value = "B" + (j + 1);
            ws.Cell(row, p.N + 2).Value = "Запасы";
            row++;

            for (int i = 0; i < p.M; i++)
            {
                ws.Cell(row, 1).Value = "A" + (i + 1);
                for (int j = 0; j < p.N; j++)
                    ws.Cell(row, j + 2).Value = p.Costs[i, j];
                ws.Cell(row, p.N + 2).Value = p.Supply[i];
                row++;
            }

            ws.Cell(row, 1).Value = "Потребности";
            for (int j = 0; j < p.N; j++)
                ws.Cell(row, j + 2).Value = p.Demand[j];
            return row + 1;
        }

        private static int WritePlan(IXLWorksheet ws, int row, TransportProblem p,
                                     int[,] plan, string title)
        {
            ws.Cell(row, 1).Value = title;
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, p.N + 2).Merge();
            ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            row++;

            ws.Cell(row, 1).Value = "";
            for (int j = 0; j < p.N; j++)
                ws.Cell(row, j + 2).Value = "B" + (j + 1);
            ws.Cell(row, p.N + 2).Value = "Запасы";
            row++;

            for (int i = 0; i < p.M; i++)
            {
                ws.Cell(row, 1).Value = "A" + (i + 1);
                for (int j = 0; j < p.N; j++)
                {
                    IXLCell cell = ws.Cell(row, j + 2);
                    cell.Value = plan[i, j];
                    if (plan[i, j] > 0)
                    {
                        cell.Style.Fill.BackgroundColor = XLColor.LightYellow;
                        cell.Style.Font.Bold = true;
                    }
                }
                ws.Cell(row, p.N + 2).Value = p.Supply[i];
                row++;
            }

            ws.Cell(row, 1).Value = "Потребности";
            for (int j = 0; j < p.N; j++)
                ws.Cell(row, j + 2).Value = p.Demand[j];
            row++;

            ws.Cell(row, 1).Value = "F = " + p.PlanCost(plan);
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.DarkGreen;
            return row + 1;
        }

        public static TransportProblem Import(string path, string sheetName)
        {
            using (XLWorkbook wb = new XLWorkbook(path))
            {
                IXLWorksheet ws = (sheetName != null) ? wb.Worksheet(sheetName) : wb.Worksheet(1);

                int headerRow = -1;
                int dataStartRow = -1;
                int lastCol = ws.LastColumnUsed().ColumnNumber();

                foreach (IXLCell cell in ws.Column(1).CellsUsed())
                {
                    string txt = cell.GetString().Trim();
                    if (txt.StartsWith("Пункты поставки", StringComparison.OrdinalIgnoreCase))
                    {
                        headerRow = cell.Address.RowNumber;
                        dataStartRow = headerRow + 2;
                        break;
                    }
                }
                if (headerRow == -1)
                    throw new InvalidDataException("Не найдена строка 'Пункты поставки' в столбце A.");

                int firstDataCol = 2;
                int lastDataCol = lastCol;
                int consumerCount = lastDataCol - firstDataCol;

                List<int> supply = new List<int>();
                List<int[]> costs = new List<int[]>();
                int r = dataStartRow;
                while (true)
                {
                    string rowLabel = ws.Cell(r, 1).GetString().Trim();
                    if (!rowLabel.StartsWith("A", StringComparison.OrdinalIgnoreCase)) break;

                    int[] rowCosts = new int[consumerCount];
                    for (int j = 0; j < consumerCount; j++)
                        rowCosts[j] = (int)ws.Cell(r, firstDataCol + j).GetDouble();

                    supply.Add((int)ws.Cell(r, lastDataCol).GetDouble());
                    costs.Add(rowCosts);
                    r++;
                }

                int demandRow = -1;
                foreach (IXLCell cell in ws.Column(1).CellsUsed())
                {
                    if (cell.GetString().Trim().StartsWith("Потребности", StringComparison.OrdinalIgnoreCase))
                    {
                        demandRow = cell.Address.RowNumber;
                        break;
                    }
                }
                if (demandRow == -1)
                    throw new InvalidDataException("Не найдена строка 'Потребности'.");

                int[] demand = new int[consumerCount];
                for (int j = 0; j < consumerCount; j++)
                    demand[j] = (int)ws.Cell(demandRow, firstDataCol + j).GetDouble();

                int[,] matrix = new int[costs.Count, consumerCount];
                for (int i = 0; i < costs.Count; i++)
                    for (int j = 0; j < consumerCount; j++)
                        matrix[i, j] = costs[i][j];

                return new TransportProblem(supply.ToArray(), demand, matrix);
            }
        }
    }
}
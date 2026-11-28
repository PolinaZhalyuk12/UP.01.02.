using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using WpfApp1.Models;
using WpfApp1.Services;
using WpfApp1.Solvers;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        private TransportProblem _problem;
        private int[,] _planNW;
        private int[,] _planMC;
        private int[,] _planOpt;
        private long _costNW;
        private long _costMC;
        private long _costOpt;
        private string _lastLog = "";
        private DataTable _inputTable = new DataTable();

        public MainWindow()
        {
            InitializeComponent();

            _problem = new TransportProblem(
                new int[] { 200, 300, 250 },
                new int[] { 210, 150, 120, 135, 135 },
                new int[,]
                {
                    { 20, 10, 13, 13, 18 },
                    { 27, 19, 20, 16, 22 },
                    { 26, 17, 19, 21, 23 }
                });

            LoadProblemToEditor(_problem);
        }

        private void LoadProblemToEditor(TransportProblem p)
        {
            _inputTable = new DataTable();
            _inputTable.Columns.Add("Поставщик", typeof(string));
            for (int j = 0; j < p.N; j++)
                _inputTable.Columns.Add("B" + (j + 1), typeof(int));
            _inputTable.Columns.Add("Запас", typeof(int));

            for (int i = 0; i < p.M; i++)
            {
                DataRow row = _inputTable.NewRow();
                row[0] = "A" + (i + 1);
                for (int j = 0; j < p.N; j++)
                    row[j + 1] = p.Costs[i, j];
                row[p.N + 1] = p.Supply[i];
                _inputTable.Rows.Add(row);
            }

            DataRow demandRow = _inputTable.NewRow();
            demandRow[0] = "Потребности";
            int sumDemand = 0;
            for (int j = 0; j < p.N; j++)
            {
                demandRow[j + 1] = p.Demand[j];
                sumDemand += p.Demand[j];
            }
            demandRow[p.N + 1] = sumDemand;
            _inputTable.Rows.Add(demandRow);

            GridInput.ItemsSource = _inputTable.DefaultView;
            BuildEditorColumns();
            TxtSuppliers.Text = p.M.ToString();
            TxtConsumers.Text = p.N.ToString();
        }

        private void BuildEditorColumns()
        {
            GridInput.Columns.Clear();
            GridInput.LoadingRow -= GridInput_LoadingRow;
            GridInput.LoadingRow += GridInput_LoadingRow;

            DataGridTextColumn labelCol = new DataGridTextColumn();
            labelCol.Header = "";
            labelCol.Binding = new System.Windows.Data.Binding("[0]");
            labelCol.IsReadOnly = true;
            labelCol.Width = new DataGridLength(110);
            GridInput.Columns.Add(labelCol);

            for (int j = 1; j < _inputTable.Columns.Count; j++)
            {
                DataGridTextColumn col = new DataGridTextColumn();
                col.Header = _inputTable.Columns[j].ColumnName;
                col.Binding = new System.Windows.Data.Binding("[" + j + "]");
                col.Width = new DataGridLength(70);
                
                GridInput.Columns.Add(col);
            }
        }

        private void GridInput_LoadingRow(object sender, DataGridRowEventArgs e)
        {
           
        }

        private void BtnApplySize_Click(object sender, RoutedEventArgs e)
        {
            int m, n;
            if (!int.TryParse(TxtSuppliers.Text, out m) || m < 1)
            {
                MessageBox.Show("Некорректное число поставщиков.");
                return;
            }
            if (!int.TryParse(TxtConsumers.Text, out n) || n < 1)
            {
                MessageBox.Show("Некорректное число потребителей.");
                return;
            }

            TransportProblem old;
            try { old = ReadProblemFromEditor(true); }
            catch { old = _problem; }

            int[,] newCosts = new int[m, n];
            int[] newSupply = new int[m];
            int[] newDemand = new int[n];

            for (int i = 0; i < Math.Min(m, old.M); i++)
            {
                newSupply[i] = old.Supply[i];
                for (int j = 0; j < Math.Min(n, old.N); j++)
                    newCosts[i, j] = old.Costs[i, j];
            }
            for (int j = 0; j < Math.Min(n, old.N); j++)
                newDemand[j] = old.Demand[j];

            ApplyToEditor(newCosts, newSupply, newDemand);
        }

        private void BtnAddRow_Click(object sender, RoutedEventArgs e)
        {
            TransportProblem p = ReadProblemFromEditor(true);
            int m = p.M + 1;
            int n = p.N;
            int[,] newCosts = new int[m, n];
            int[] newSupply = new int[m];
            int[] newDemand = (int[])p.Demand.Clone();

            for (int i = 0; i < p.M; i++)
            {
                newSupply[i] = p.Supply[i];
                for (int j = 0; j < n; j++)
                    newCosts[i, j] = p.Costs[i, j];
            }
            ApplyToEditor(newCosts, newSupply, newDemand);
        }

        private void BtnAddCol_Click(object sender, RoutedEventArgs e)
        {
            TransportProblem p = ReadProblemFromEditor(true);
            int m = p.M;
            int n = p.N + 1;
            int[,] newCosts = new int[m, n];
            int[] newSupply = (int[])p.Supply.Clone();
            int[] newDemand = new int[n];

            for (int j = 0; j < p.N; j++) newDemand[j] = p.Demand[j];
            for (int i = 0; i < m; i++)
                for (int j = 0; j < p.N; j++)
                    newCosts[i, j] = p.Costs[i, j];

            ApplyToEditor(newCosts, newSupply, newDemand);
        }

        private void BtnDelRow_Click(object sender, RoutedEventArgs e)
        {
            TransportProblem p = ReadProblemFromEditor(true);
            if (p.M <= 1)
            {
                MessageBox.Show("Должен остаться хотя бы один поставщик.");
                return;
            }
            int m = p.M - 1;
            int n = p.N;
            int[,] newCosts = new int[m, n];
            int[] newSupply = new int[m];
            int[] newDemand = (int[])p.Demand.Clone();

            for (int i = 0; i < m; i++)
            {
                newSupply[i] = p.Supply[i];
                for (int j = 0; j < n; j++)
                    newCosts[i, j] = p.Costs[i, j];
            }
            ApplyToEditor(newCosts, newSupply, newDemand);
        }

        private void BtnDelCol_Click(object sender, RoutedEventArgs e)
        {
            TransportProblem p = ReadProblemFromEditor(true);
            if (p.N <= 1)
            {
                MessageBox.Show("Должен остаться хотя бы один потребитель.");
                return;
            }
            int m = p.M;
            int n = p.N - 1;
            int[,] newCosts = new int[m, n];
            int[] newSupply = (int[])p.Supply.Clone();
            int[] newDemand = new int[n];

            for (int j = 0; j < n; j++) newDemand[j] = p.Demand[j];
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                    newCosts[i, j] = p.Costs[i, j];

            ApplyToEditor(newCosts, newSupply, newDemand);
        }

        private void ApplyToEditor(int[,] costs, int[] supply, int[] demand)
        {
            int m = supply.Length;
            int n = demand.Length;
            _inputTable = new DataTable();
            _inputTable.Columns.Add("Поставщик", typeof(string));
            for (int j = 0; j < n; j++)
                _inputTable.Columns.Add("B" + (j + 1), typeof(int));
            _inputTable.Columns.Add("Запас", typeof(int));

            for (int i = 0; i < m; i++)
            {
                DataRow row = _inputTable.NewRow();
                row[0] = "A" + (i + 1);
                for (int j = 0; j < n; j++)
                    row[j + 1] = costs[i, j];
                row[n + 1] = supply[i];
                _inputTable.Rows.Add(row);
            }

            DataRow demandRow = _inputTable.NewRow();
            demandRow[0] = "Потребности";
            int sumDemand = 0;
            for (int j = 0; j < n; j++)
            {
                demandRow[j + 1] = demand[j];
                sumDemand += demand[j];
            }
            demandRow[n + 1] = sumDemand;
            _inputTable.Rows.Add(demandRow);

            GridInput.ItemsSource = _inputTable.DefaultView;
            BuildEditorColumns();
            TxtSuppliers.Text = m.ToString();
            TxtConsumers.Text = n.ToString();
        }

        private TransportProblem ReadProblemFromEditor(bool allowUnbalanced)
        {
            GridInput.CommitEdit(DataGridEditingUnit.Cell, true);
            GridInput.CommitEdit(DataGridEditingUnit.Row, true);

            int m = _inputTable.Rows.Count - 1;
            int n = _inputTable.Columns.Count - 2;

            int[,] costs = new int[m, n];
            int[] supply = new int[m];
            int[] demand = new int[n];

            for (int i = 0; i < m; i++)
            {
                DataRow row = _inputTable.Rows[i];
                for (int j = 0; j < n; j++)
                    costs[i, j] = ToInt(row[j + 1]);
                supply[i] = ToInt(row[n + 1]);
            }

            DataRow demandRow = _inputTable.Rows[m];
            for (int j = 0; j < n; j++)
                demand[j] = ToInt(demandRow[j + 1]);

            return new TransportProblem(supply, demand, costs, allowUnbalanced);
        }

        private static int ToInt(object v)
        {
            if (v == null || v == DBNull.Value) return 0;
            if (v is int) return (int)v;
            int r;
            return int.TryParse(v.ToString(), out r) ? r : 0;
        }

        private bool TrySyncProblem()
        {
            try
            {
                TransportProblem rawProblem = ReadProblemFromEditor(false);

                int sumA = 0; foreach (var a in rawProblem.Supply) sumA += a;
                int sumB = 0; foreach (var b in rawProblem.Demand) sumB += b;

                if (sumA != sumB)
                {
                    int diff = Math.Abs(sumA - sumB);

                    if (sumA > sumB) 
                    {
                        int newN = rawProblem.N + 1;
                        int[] newDemand = new int[newN];
                        Array.Copy(rawProblem.Demand, newDemand, rawProblem.N);
                        newDemand[newN - 1] = diff;

                        int[,] newCosts = new int[rawProblem.M, newN];
                        for (int i = 0; i < rawProblem.M; i++)
                        {
                            for (int j = 0; j < rawProblem.N; j++)
                                newCosts[i, j] = rawProblem.Costs[i, j];
                            newCosts[i, newN - 1] = 0; 
                        }

                        _problem = new TransportProblem(rawProblem.Supply, newDemand, newCosts);
                        _problem.HasFictitiousCol = true;
                        _problem.HasFictitiousRow = false;
                    }
                    else 
                    {
                        int newM = rawProblem.M + 1;
                        int[] newSupply = new int[newM];
                        Array.Copy(rawProblem.Supply, newSupply, rawProblem.M);
                        newSupply[newM - 1] = diff;

                        int[,] newCosts = new int[newM, rawProblem.N];
                        for (int i = 0; i < rawProblem.M; i++)
                        {
                            for (int j = 0; j < rawProblem.N; j++)
                                newCosts[i, j] = rawProblem.Costs[i, j];
                        }
                        for (int j = 0; j < rawProblem.N; j++)
                            newCosts[newM - 1, j] = 0; 

                        _problem = new TransportProblem(newSupply, rawProblem.Demand, newCosts);
                        _problem.HasFictitiousRow = true;
                        _problem.HasFictitiousCol = false;
                    }
                }
                else
                {
                    _problem = rawProblem;
                    _problem.HasFictitiousRow = false;
                    _problem.HasFictitiousCol = false;
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в данных: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        private void BtnNW_Click(object sender, RoutedEventArgs e)
        {
            if (!TrySyncProblem()) return;
            _planNW = NorthwestCorner.Solve(_problem);
            _costNW = _problem.PlanCost(_planNW);
            TxtHeader.Text = "Метод северо-западного угла";
            RenderPlan(_planNW);
            TxtCost.Text = "F(С-З угол) = " + _costNW + " ед.";
            TxtLog.Text = Report(_planNW);
        }

        private void BtnMC_Click(object sender, RoutedEventArgs e)
        {
            if (!TrySyncProblem()) return;
            _planMC = MinCostMethod.Solve(_problem);
            _costMC = _problem.PlanCost(_planMC);
            TxtHeader.Text = "Метод минимального элемента";
            RenderPlan(_planMC);
            TxtCost.Text = "F(мин. элемент) = " + _costMC + " ед.";
            TxtLog.Text = Report(_planMC);
        }

        private void BtnOpt_Click(object sender, RoutedEventArgs e)
        {
            if (!TrySyncProblem()) return;

            if (_planNW == null)
            {
                _planNW = NorthwestCorner.Solve(_problem);
                _costNW = _problem.PlanCost(_planNW);
            }
            if (_planMC == null)
            {
                _planMC = MinCostMethod.Solve(_problem);
                _costMC = _problem.PlanCost(_planMC);
            }

            int[,] start = _costNW <= _costMC ? _planNW : _planMC;
            string startName = _costNW <= _costMC ? "С-З угол" : "мин. элемент";

            List<string> log;
            _planOpt = PotentialMethod.Optimize(_problem, start, out log);
            _costOpt = _problem.PlanCost(_planOpt);
            _lastLog = string.Join(Environment.NewLine, log);

            TxtHeader.Text = "Метод потенциалов (старт: " + startName + ")";
            RenderPlan(_planOpt);
            TxtCost.Text = "F(оптимум) = " + _costOpt + " ед.";
            TxtLog.Text = _lastLog + Environment.NewLine + Environment.NewLine + Report(_planOpt);
        }

        private void BtnAll_Click(object sender, RoutedEventArgs e)
        {
            if (!TrySyncProblem()) return;

            _planNW = NorthwestCorner.Solve(_problem);
            _costNW = _problem.PlanCost(_planNW);
            _planMC = MinCostMethod.Solve(_problem);
            _costMC = _problem.PlanCost(_planMC);

            int[,] start = _costNW <= _costMC ? _planNW : _planMC;
            List<string> log;
            _planOpt = PotentialMethod.Optimize(_problem, start, out log);
            _costOpt = _problem.PlanCost(_planOpt);
            _lastLog = string.Join(Environment.NewLine, log);

            TxtHeader.Text = "Сравнение всех трёх методов";
            RenderPlan(_planOpt);
            TxtCost.Text =
                "F(С-З угол)      = " + _costNW + " ед.\n" +
                "F(мин. элемент)  = " + _costMC + " ед.\n" +
                "F(оптимум)       = " + _costOpt + " ед.";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== План С-З угла ===");
            sb.AppendLine(Report(_planNW));
            sb.AppendLine("=== План мин. элемента ===");
            sb.AppendLine(Report(_planMC));
            sb.AppendLine("=== Журнал метода потенциалов ===");
            sb.AppendLine(_lastLog);
            sb.AppendLine();
            sb.AppendLine("=== Оптимальный план ===");
            sb.AppendLine(Report(_planOpt));
            TxtLog.Text = sb.ToString();
        }

        

        private static int SumArray(int[] arr)
        {
            int s = 0;
            for (int i = 0; i < arr.Length; i++) s += arr[i];
            return s;
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (!TrySyncProblem()) return;
            if (_planOpt == null) BtnAll_Click(sender, e);

            SaveFileDialog dlg = new SaveFileDialog();
            dlg.Filter = "Excel файлы (*.xlsx)|*.xlsx";
            dlg.FileName = "Транспортная_задача_решение.xlsx";
            dlg.Title = "Сохранить результаты в Excel";
            if (dlg.ShowDialog() != true) return;

            try
            {
                ExcelService.Export(
                    dlg.FileName,
                    _problem,
                    _planNW, _costNW,
                    _planMC, _costMC,
                    _planOpt, _costOpt,
                    _lastLog);

                MessageBox.Show("Файл сохранён:\n" + dlg.FileName, "Готово",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName)
                    {
                        UseShellExecute = true
                    });
                }
                catch { }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка записи Excel:\n" + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void BtnClearTable_Click(object sender, RoutedEventArgs e)
        {
            int m = _inputTable.Rows.Count - 1;
            int n = _inputTable.Columns.Count - 2;

            int[,] zeroCosts = new int[m, n];
            int[] zeroSupply = new int[m];
            int[] zeroDemand = new int[n];

            ApplyToEditor(zeroCosts, zeroSupply, zeroDemand);

            _planNW = null;
            _planMC = null;
            _planOpt = null;
            _costNW = 0;
            _costMC = 0;
            _costOpt = 0;
            _lastLog = "";

            GridResult.Children.Clear();
            TxtCost.Text = "";
            TxtLog.Text = "";
            TxtHeader.Text = "Таблица очищена. Введите данные и нажмите «Решить всё».";
        }

        private void BtnClearResults_Click(object sender, RoutedEventArgs e)
        {
            _planNW = null;
            _planMC = null;
            _planOpt = null;
            _costNW = 0;
            _costMC = 0;
            _costOpt = 0;
            _lastLog = "";

            GridResult.Children.Clear();
            TxtCost.Text = "";
            TxtLog.Text = "";
            TxtHeader.Text = "Результаты очищены. Данные таблицы сохранены.";
        }
        private void RenderPlan(int[,] plan)
        {
            GridResult.Children.Clear();
            GridResult.RowDefinitions.Clear();
            GridResult.ColumnDefinitions.Clear();

            int showM = _problem.M - (_problem.HasFictitiousRow ? 1 : 0);
            int showN = _problem.N - (_problem.HasFictitiousCol ? 1 : 0);

            for (int r = 0; r <= showM + 1; r++)
                GridResult.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            for (int c = 0; c <= showN + 1; c++)
                GridResult.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            AddCell("", 0, 0, true, false);
            for (int j = 0; j < showN; j++)
                AddCell("B" + (j + 1), 0, j + 1, true, false);
            AddCell("Запасы", 0, showN + 1, true, false);

            for (int i = 0; i < showM; i++)
            {
                AddCell("A" + (i + 1), i + 1, 0, true, false);
                for (int j = 0; j < showN; j++)
                {
                    string text = _problem.Costs[i, j].ToString();
                    if (plan[i, j] > 0)
                        text += "\n[" + plan[i, j] + "]";
                    AddCell(text, i + 1, j + 1, false, plan[i, j] > 0);
                }
                AddCell(_problem.Supply[i].ToString(), i + 1, showN + 1, true, false);
            }

            AddCell("Потребности", showM + 1, 0, true, false);
            for (int j = 0; j < showN; j++)
                AddCell(_problem.Demand[j].ToString(), showM + 1, j + 1, true, false);
            AddCell("", showM + 1, showN + 1, true, false);
        }

        private void AddCell(string text, int row, int col, bool bold, bool highlight)
        {
            TextBlock tb = new TextBlock();
            tb.Text = text;
            tb.Margin = new Thickness(8, 5, 8, 5);
            tb.TextAlignment = TextAlignment.Center;
            tb.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal;

            Border border = new Border();
            border.BorderBrush = Brushes.Gray;
            border.BorderThickness = new Thickness(1);
            border.Background = highlight ? Brushes.LightYellow : Brushes.White;
            border.Child = tb;

            Grid.SetRow(border, row);
            Grid.SetColumn(border, col);
            GridResult.Children.Add(border);
        }

        private string Report(int[,] plan)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("План перевозок (по строкам):");
            for (int i = 0; i < _problem.M; i++)
            {
                for (int j = 0; j < _problem.N; j++)
                    sb.Append(plan[i, j].ToString().PadLeft(5));
                sb.AppendLine();
            }
            sb.AppendLine("Стоимость: " + _problem.PlanCost(plan));
            return sb.ToString();
        }
    }
}
using System;
using System.Collections.Generic;
using WpfApp1.Models;

namespace WpfApp1.Solvers
{
    public static class PotentialMethod
    {
        private struct Violation
        {
            public int I;
            public int J;
            public int Delta;
        }

        private struct CycleCell
        {
            public int I;
            public int J;
            public int Sign;
        }

        public static int[,] Optimize(TransportProblem p, int[,] initialPlan, out List<string> log)
        {
          
            log = new List<string>();
            int[,] plan = (int[,])initialPlan.Clone();
            int m = p.M, n = p.N;
            int iteration = 0;
            int baseCells = 0;
            for (int i = 0; i < m; i++)
                for (int j = 0; j < n; j++)
                    if (plan[i, j] > 0) baseCells++;

            if (baseCells < m + n - 1)
            {
               
            }
            while (true)
            {
                iteration++;
                log.Add("--- Итерация " + iteration + " ---");

                int[] u, v;
                bool ok;
                ComputePotentials(p, plan, log, out u, out v, out ok);
                if (!ok) throw new Exception("Не удалось построить потенциалы (план несвязный).");

                List<Violation> violations = new List<Violation>();
                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (plan[i, j] > 0) continue;
                        int delta = p.Costs[i, j] - (u[i] + v[j]);
                        if (delta < 0)
                            violations.Add(new Violation { I = i, J = j, Delta = delta });
                    }

                if (violations.Count == 0)
                {
                    log.Add("Все свободные клетки удовлетворяют условию u_i + v_j <= c_ij — план ОПТИМАЛЕН.");
                    break;
                }

                violations.Sort(delegate (Violation a, Violation b) { return a.Delta.CompareTo(b.Delta); });
                Violation first = violations[0];
                log.Add("Нарушение: клетка A" + (first.I + 1) + ",B" + (first.J + 1) + ", d = " + first.Delta + ". Строим цикл.");

                List<CycleCell> cycle = FindCycle(plan, first.I, first.J, m, n);
                if (cycle == null) throw new Exception("Не удалось построить цикл улучшения.");

                int theta = int.MaxValue;
                foreach (CycleCell c in cycle)
                    if (c.Sign < 0 && plan[c.I, c.J] < theta) theta = plan[c.I, c.J];

                log.Add("Пересчёт: theta = " + theta + ".");
                foreach (CycleCell c in cycle)
                    plan[c.I, c.J] += c.Sign * theta;

                log.Add("Новая стоимость: " + p.PlanCost(plan));
            }
            return plan;
        }

        private static void ComputePotentials(TransportProblem p, int[,] plan,
            List<string> log, out int[] u, out int[] v, out bool ok)
        {
            int m = p.M, n = p.N;
            u = new int[m];
            v = new int[n];
            bool[] uSet = new bool[m];
            bool[] vSet = new bool[n];
            uSet[0] = true;
            log.Add("Потенциалы: u1 = 0");

            Queue<char> typeQ = new Queue<char>();
            Queue<int> idxQ = new Queue<int>();
            typeQ.Enqueue('u');
            idxQ.Enqueue(0);

            while (typeQ.Count > 0)
            {
                char type = typeQ.Dequeue();
                int idx = idxQ.Dequeue();

                for (int i = 0; i < m; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (plan[i, j] <= 0) continue;

                        if (type == 'u' && i == idx && !vSet[j])
                        {
                            v[j] = p.Costs[i, j] - u[i];
                            vSet[j] = true;
                            typeQ.Enqueue('v');
                            idxQ.Enqueue(j);
                        }
                        else if (type == 'v' && j == idx && !uSet[i])
                        {
                            u[i] = p.Costs[i, j] - v[j];
                            uSet[i] = true;
                            typeQ.Enqueue('u');
                            idxQ.Enqueue(i);
                        }
                    }
            }

            ok = true;
            for (int i = 0; i < m; i++) if (!uSet[i]) ok = false;
            for (int j = 0; j < n; j++) if (!vSet[j]) ok = false;

            for (int i = 0; i < m; i++) log.Add("  u" + (i + 1) + " = " + u[i]);
            for (int j = 0; j < n; j++) log.Add("  v" + (j + 1) + " = " + v[j]);
        }

        private static List<CycleCell> FindCycle(int[,] plan, int startI, int startJ, int m, int n)
        {
            bool[,] visited = new bool[m, n];
            List<CycleCell> path = new List<CycleCell>();

            bool found = Dfs(plan, startI, startJ, startI, startJ, m, n, true, visited, path);
            if (!found) return null;

            for (int k = 0; k < path.Count; k++)
            {
                CycleCell c = path[k];
                c.Sign = (k % 2 == 0) ? +1 : -1;
                path[k] = c;
            }
            return path;
        }

        private static bool Dfs(int[,] plan, int startI, int startJ,
            int i, int j, int m, int n, bool rowMove,
            bool[,] visited, List<CycleCell> path)
        {
            visited[i, j] = true;
            path.Add(new CycleCell { I = i, J = j, Sign = 0 });

            if (rowMove)
            {
                for (int k = 0; k < n; k++)
                {
                    if (k == j) continue;
                    if (i == startI && k == startJ)
                    {
                        return path.Count > 2;
                    }
                    bool isBase = plan[i, k] > 0 || (i == startI && k == startJ);
                    if (isBase && !visited[i, k] && Dfs(plan, startI, startJ, i, k, m, n, false, visited, path))
                        return true;
                }
            }
            else
            {
                for (int k = 0; k < m; k++)
                {
                    if (k == i) continue;
                    if (k == startI && j == startJ)
                    {
                        return path.Count > 2;
                    }
                    bool isBase = plan[k, j] > 0 || (k == startI && j == startJ);
                    if (isBase && !visited[k, j] && Dfs(plan, startI, startJ, k, j, m, n, true, visited, path))
                        return true;
                }
            }

            path.RemoveAt(path.Count - 1);
            visited[i, j] = false;
            return false;
        }
    }
}
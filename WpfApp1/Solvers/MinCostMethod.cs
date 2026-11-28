using System;
using System.Collections.Generic;
using WpfApp1.Models;

namespace WpfApp1.Solvers
{
    public static class MinCostMethod
    {
        private struct Cell
        {
            public int I;
            public int J;
            public int Cost;
        }

        public static int[,] Solve(TransportProblem p)
        {
            int[,] plan = new int[p.M, p.N];
            int[] a = (int[])p.Supply.Clone();
            int[] b = (int[])p.Demand.Clone();

            List<Cell> order = new List<Cell>();
            for (int i = 0; i < p.M; i++)
                for (int j = 0; j < p.N; j++)
                    order.Add(new Cell { I = i, J = j, Cost = p.Costs[i, j] });

            order.Sort(delegate (Cell x, Cell y) { return x.Cost.CompareTo(y.Cost); });

            foreach (Cell c in order)
            {
                if (a[c.I] == 0 || b[c.J] == 0) continue;
                int v = Math.Min(a[c.I], b[c.J]);
                plan[c.I, c.J] = v;
                a[c.I] -= v;
                b[c.J] -= v;
            }
            return plan;
        }
    }
}
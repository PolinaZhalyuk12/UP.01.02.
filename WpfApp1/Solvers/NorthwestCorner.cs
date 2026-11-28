using System;
using WpfApp1.Models;

namespace WpfApp1.Solvers
{
    public static class NorthwestCorner
    {
        public static int[,] Solve(TransportProblem p)
        {
            int[,] plan = new int[p.M, p.N];
            int[] a = (int[])p.Supply.Clone();
            int[] b = (int[])p.Demand.Clone();

            int i = 0, j = 0;
            while (i < p.M && j < p.N)
            {
                int v = Math.Min(a[i], b[j]);
                plan[i, j] = v;
                a[i] -= v;
                b[j] -= v;

                if (a[i] == 0 && b[j] == 0) { i++; j++; }
                else if (a[i] == 0) i++;
                else j++;
            }
            return plan;
        }
    }
}
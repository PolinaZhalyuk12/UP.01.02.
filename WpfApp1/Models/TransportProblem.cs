using System;

namespace WpfApp1.Models
{
    public class TransportProblem
    {
        public int[] Supply { get; private set; }
        public int[] Demand { get; private set; }
        public int[,] Costs { get; private set; }
        public bool HasFictitiousRow { get; set; }
        public bool HasFictitiousCol { get; set; }

        public int M { get { return Supply.Length; } }
        public int N { get { return Demand.Length; } }

        public TransportProblem(int[] supply, int[] demand, int[,] costs, bool skipBalanceCheck = false)
        {
            if (!skipBalanceCheck)
            {
                int sumA = 0;
                for (int i = 0; i < supply.Length; i++) sumA += supply[i];
                int sumB = 0;
                for (int j = 0; j < demand.Length; j++) sumB += demand[j];

                if (sumA != sumB)
                    throw new ArgumentException(
                        "Задача не сбалансирована: Sa=" + sumA + ", Sb=" + sumB);
            }

            Supply = supply;
            Demand = demand;
            Costs = costs;
        }

        public long PlanCost(int[,] plan)
        {
            long total = 0;
            for (int i = 0; i < M; i++)
                for (int j = 0; j < N; j++)
                    total += (long)plan[i, j] * Costs[i, j];
            return total;
        }
    }
}
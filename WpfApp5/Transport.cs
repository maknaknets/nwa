using System;
using System.Text;

namespace TransportWpf
{
    /// <summary>Условие задачи: стоимости (расстояния) C[i,j], запасы A[i], потребности B[j].</summary>
    public class Problem
    {
        public int[,] C;
        public int[] A;
        public int[] B;
        public string Note = "";      // сообщение о добавленном фиктивном пункте
        public string[] RowNames;
        public string[] ColNames;

        public int M { get { return A.Length; } }
        public int N { get { return B.Length; } }

        /// <summary>Приводит задачу к закрытому виду (сумма запасов = сумма потребностей).</summary>
        public static Problem Balanced(int[,] c, int[] a, int[] b)
        {
            int sa = 0, sb = 0;
            foreach (int v in a) sa += v;
            foreach (int v in b) sb += v;
            int m = a.Length, n = b.Length;
            int m2 = sa < sb ? m + 1 : m, n2 = sb < sa ? n + 1 : n;
            Problem p = new Problem();
            p.C = new int[m2, n2];
            p.A = new int[m2];
            p.B = new int[n2];
            for (int i = 0; i < m; i++) { p.A[i] = a[i]; for (int j = 0; j < n; j++) p.C[i, j] = c[i, j]; }
            for (int j = 0; j < n; j++) p.B[j] = b[j];
            if (sa < sb) { p.A[m] = sb - sa; p.Note = "Запасы (" + sa + ") меньше потребностей (" + sb + "): добавлен фиктивный поставщик A" + (m + 1) + " с запасом " + (sb - sa) + " и нулевыми стоимостями."; }
            if (sb < sa) { p.B[n] = sa - sb; p.Note = "Потребности (" + sb + ") меньше запасов (" + sa + "): добавлен фиктивный потребитель B" + (n + 1) + " с потребностью " + (sa - sb) + " и нулевыми стоимостями."; }
            p.RowNames = new string[m2];
            p.ColNames = new string[n2];
            for (int i = 0; i < m2; i++) p.RowNames[i] = "A" + (i + 1);
            for (int j = 0; j < n2; j++) p.ColNames[j] = "B" + (j + 1);
            return p;
        }
    }

    public class TransportResult
    {
        public string Method = "";
        public int[,] X;
        public bool[,] Basic;
        public long Cost;
        public int BasicCount;
        public bool Degenerate;
        public string Steps = "";
        public string Text = "";   // готовый отчёт для вывода
    }

    public static class TransportSolver
    {
        public static TransportResult NorthWest(Problem p)
        {
            int m = p.M, n = p.N;
            int[] ra = (int[])p.A.Clone(), rb = (int[])p.B.Clone();
            TransportResult r = New(p, "Метод северо-западного угла");
            StringBuilder log = new StringBuilder();
            int i = 0, j = 0, step = 1;
            while (i < m && j < n)
            {
                int q = Math.Min(ra[i], rb[j]);
                r.X[i, j] = q; r.Basic[i, j] = true;
                log.AppendLine("Шаг " + step++ + ": клетка (" + p.RowNames[i] + "," + p.ColNames[j] + "), c = " + p.C[i, j]
                    + ", перевозка = min(" + ra[i] + ", " + rb[j] + ") = " + q);
                ra[i] -= q; rb[j] -= q;
                if (ra[i] == 0 && rb[j] == 0)
                {
                    // вырожденный случай: вычёркиваем строку (или столбец, если строка последняя)
                    if (i < m - 1) { log.AppendLine("   запас и потребность исчерпаны одновременно, переходим к следующей строке"); i++; }
                    else j++;
                }
                else if (ra[i] == 0) { log.AppendLine("   запас " + p.RowNames[i] + " исчерпан, переходим вниз"); i++; }
                else { log.AppendLine("   потребность " + p.ColNames[j] + " удовлетворена, переходим вправо"); j++; }
            }
            return Finish(p, r, log.ToString());
        }

        public static TransportResult MinCost(Problem p)
        {
            int m = p.M, n = p.N;
            int[] ra = (int[])p.A.Clone(), rb = (int[])p.B.Clone();
            bool[] rowDone = new bool[m], colDone = new bool[n];
            int rowsLeft = m, colsLeft = n, step = 1;
            TransportResult r = New(p, "Метод минимальных элементов");
            StringBuilder log = new StringBuilder();
            while (rowsLeft > 0 && colsLeft > 0)
            {
                int bi = -1, bj = -1;
                for (int i = 0; i < m; i++)
                {
                    if (rowDone[i]) continue;
                    for (int j = 0; j < n; j++)
                    {
                        if (colDone[j]) continue;
                        if (bi < 0 || p.C[i, j] < p.C[bi, bj]) { bi = i; bj = j; }
                    }
                }
                int q = Math.Min(ra[bi], rb[bj]);
                r.X[bi, bj] = q; r.Basic[bi, bj] = true;
                log.AppendLine("Шаг " + step++ + ": минимальная стоимость " + p.C[bi, bj] + " в клетке (" + p.RowNames[bi] + "," + p.ColNames[bj]
                    + "), перевозка = min(" + ra[bi] + ", " + rb[bj] + ") = " + q);
                ra[bi] -= q; rb[bj] -= q;
                if (ra[bi] == 0 && rb[bj] == 0)
                {
                    if (rowsLeft > 1) { rowDone[bi] = true; rowsLeft--; log.AppendLine("   исчерпаны запас и потребность, вычёркиваем строку " + p.RowNames[bi]); }
                    else { colDone[bj] = true; colsLeft--; log.AppendLine("   исчерпаны запас и потребность, вычёркиваем столбец " + p.ColNames[bj]); }
                }
                else if (ra[bi] == 0) { rowDone[bi] = true; rowsLeft--; log.AppendLine("   запас исчерпан, вычёркиваем строку " + p.RowNames[bi]); }
                else { colDone[bj] = true; colsLeft--; log.AppendLine("   потребность удовлетворена, вычёркиваем столбец " + p.ColNames[bj]); }
            }
            return Finish(p, r, log.ToString());
        }

        static TransportResult New(Problem p, string method)
        {
            TransportResult r = new TransportResult();
            r.Method = method;
            r.X = new int[p.M, p.N];
            r.Basic = new bool[p.M, p.N];
            return r;
        }

        static TransportResult Finish(Problem p, TransportResult r, string steps)
        {
            r.Steps = steps;
            StringBuilder terms = new StringBuilder();
            for (int i = 0; i < p.M; i++)
                for (int j = 0; j < p.N; j++)
                    if (r.Basic[i, j])
                    {
                        r.BasicCount++;
                        if (r.X[i, j] == 0) r.Degenerate = true;
                        r.Cost += (long)p.C[i, j] * r.X[i, j];
                        if (r.X[i, j] > 0) terms.Append((terms.Length > 0 ? " + " : "") + p.C[i, j] + "·" + r.X[i, j]);
                    }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== " + r.Method + " ===");
            if (p.Note.Length > 0) sb.AppendLine(p.Note);
            sb.AppendLine();
            sb.Append(steps);
            sb.AppendLine();
            sb.AppendLine("Опорный план (стоимость, [перевозка]):");
            sb.Append(Render(p, r));
            sb.AppendLine();
            int need = p.M + p.N - 1;
            sb.AppendLine("Базисных клеток: " + r.BasicCount + ", m+n-1 = " + p.M + "+" + p.N + "-1 = " + need + " — план "
                + (r.BasicCount == need && !r.Degenerate ? "невырожденный." : "вырожденный (есть базисная клетка с нулевой перевозкой)."));
            sb.AppendLine("Суммарные затраты: F = " + terms + " = " + r.Cost);
            r.Text = sb.ToString();
            return r;
        }

        static string Render(Problem p, TransportResult r)
        {
            const int w = 11;
            StringBuilder sb = new StringBuilder();
            sb.Append("".PadRight(w));
            for (int j = 0; j < p.N; j++) sb.Append(p.ColNames[j].PadLeft(w));
            sb.AppendLine("      Запасы".PadLeft(w + 2));
            for (int i = 0; i < p.M; i++)
            {
                sb.Append(p.RowNames[i].PadRight(w));
                for (int j = 0; j < p.N; j++)
                {
                    string cell = p.C[i, j] + (r.Basic[i, j] ? " [" + r.X[i, j] + "]" : "");
                    sb.Append(cell.PadLeft(w));
                }
                sb.AppendLine(p.A[i].ToString().PadLeft(w + 2));
            }
            sb.Append("Потребн.".PadRight(w));
            for (int j = 0; j < p.N; j++) sb.Append(p.B[j].ToString().PadLeft(w));
            sb.AppendLine();
            return sb.ToString();
        }
    }
}

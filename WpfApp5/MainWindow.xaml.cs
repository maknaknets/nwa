using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace TransportWpf
{
    public partial class MainWindow : Window
    {
        TextBox[][] cBoxes = new TextBox[0][];
        TextBox[] aBoxes = new TextBox[0];
        TextBox[] bBoxes = new TextBox[0];
        const string Filter = "Текстовый файл (*.txt)|*.txt";

        public MainWindow()
        {
            InitializeComponent();
            Build(3, 5, null, null, null);
        }

        bool ReadSize(out int m, out int n)
        {
            n = 0;
            if (!int.TryParse(TbM.Text, out m) || !int.TryParse(TbN.Text, out n) || m < 1 || n < 1 || m > 10 || n > 10)
            {
                MessageBox.Show("Количество поставщиков и потребителей — целые числа от 1 до 10.", "Ошибка");
                return false;
            }
            return true;
        }

        TextBox Box(string text, int row, int col)
        {
            TextBox tb = new TextBox { Width = 60, Margin = new Thickness(2), Text = text, HorizontalContentAlignment = HorizontalAlignment.Center };
            Grid.SetRow(tb, row); Grid.SetColumn(tb, col);
            InputGrid.Children.Add(tb);
            return tb;
        }

        void Label(string text, int row, int col)
        {
            TextBlock tb = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4, 0, 4, 0), FontWeight = FontWeights.Bold };
            Grid.SetRow(tb, row); Grid.SetColumn(tb, col);
            InputGrid.Children.Add(tb);
        }

        void Build(int m, int n, string[][] c, string[] a, string[] b)
        {
            InputGrid.Children.Clear();
            InputGrid.RowDefinitions.Clear();
            InputGrid.ColumnDefinitions.Clear();
            for (int j = 0; j < n + 2; j++) InputGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            for (int i = 0; i < m + 2; i++) InputGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            for (int j = 0; j < n; j++) Label("B" + (j + 1), 0, j + 1);
            Label("Запасы", 0, n + 1);
            cBoxes = new TextBox[m][];
            aBoxes = new TextBox[m];
            for (int i = 0; i < m; i++)
            {
                Label("A" + (i + 1), i + 1, 0);
                cBoxes[i] = new TextBox[n];
                for (int j = 0; j < n; j++) cBoxes[i][j] = Box(c != null ? c[i][j] : "", i + 1, j + 1);
                aBoxes[i] = Box(a != null ? a[i] : "", i + 1, n + 1);
            }
            Label("Потребн.", m + 1, 0);
            bBoxes = new TextBox[n];
            for (int j = 0; j < n; j++) bBoxes[j] = Box(b != null ? b[j] : "", m + 1, j + 1);
        }

        static int[] ParseRow(TextBox[] boxes)
        {
            int[] r = new int[boxes.Length];
            for (int k = 0; k < boxes.Length; k++)
            {
                if (!int.TryParse(boxes[k].Text.Trim(), out r[k]) || r[k] < 0) throw new FormatException();
            }
            return r;
        }

        bool TryRead(out Problem p)
        {
            p = null;
            try
            {
                int m = aBoxes.Length, n = bBoxes.Length;
                int[,] c = new int[m, n];
                for (int i = 0; i < m; i++)
                {
                    int[] row = ParseRow(cBoxes[i]);
                    for (int j = 0; j < n; j++) c[i, j] = row[j];
                }
                p = Problem.Balanced(c, ParseRow(aBoxes), ParseRow(bBoxes));
                return true;
            }
            catch (FormatException)
            {
                MessageBox.Show("Заполните все поля неотрицательными целыми числами.", "Ошибка");
                return false;
            }
        }

        void BtnBuild_Click(object sender, RoutedEventArgs e)
        {
            int m, n;
            if (ReadSize(out m, out n)) { Build(m, n, null, null, null); Output.Clear(); }
        }

        void BtnNW_Click(object sender, RoutedEventArgs e)
        {
            Problem p;
            if (TryRead(out p)) Output.Text = TransportSolver.NorthWest(p).Text;
        }

        void BtnMin_Click(object sender, RoutedEventArgs e)
        {
            Problem p;
            if (TryRead(out p)) Output.Text = TransportSolver.MinCost(p).Text;
        }

        void BtnBoth_Click(object sender, RoutedEventArgs e)
        {
            Problem p;
            if (!TryRead(out p)) return;
            TransportResult nw = TransportSolver.NorthWest(p);
            TransportResult mc = TransportSolver.MinCost(p);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(nw.Text);
            sb.AppendLine(mc.Text);
            sb.AppendLine("=== Сравнение ===");
            sb.AppendLine("Северо-западный угол:    F = " + nw.Cost);
            sb.AppendLine("Минимальные элементы:    F = " + mc.Cost);
            if (nw.Cost == mc.Cost) sb.AppendLine("Затраты одинаковы, оба плана равноценны.");
            else sb.AppendLine("Лучший план — " + (mc.Cost < nw.Cost ? "метод минимальных элементов" : "метод северо-западного угла")
                + " (разница " + Math.Abs(nw.Cost - mc.Cost) + ").");
            Output.Text = sb.ToString();
        }

        void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            foreach (TextBox t in cBoxes.SelectMany(r => r).Concat(aBoxes).Concat(bBoxes)) t.Clear();
            Output.Clear();
        }

        // Формат файла: "m n"; m строк "c1 ... cn a"; строка потребностей "b1 ... bn"
        void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog { Filter = Filter, DefaultExt = ".txt" };
            if (dlg.ShowDialog() != true) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(aBoxes.Length + " " + bBoxes.Length);
            for (int i = 0; i < aBoxes.Length; i++)
                sb.AppendLine(string.Join(" ", cBoxes[i].Select(t => Norm(t.Text))) + " " + Norm(aBoxes[i].Text));
            sb.AppendLine(string.Join(" ", bBoxes.Select(t => Norm(t.Text))));
            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
        }

        static string Norm(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "0" : s.Trim().Replace(" ", "");
        }

        static string[] Tokens(string line)
        {
            return line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = Filter };
            if (dlg.ShowDialog() != true) return;
            try
            {
                string[] lines = File.ReadAllLines(dlg.FileName).Where(l => l.Trim().Length > 0).ToArray();
                string[] sz = Tokens(lines[0]);
                int m = int.Parse(sz[0]), n = int.Parse(sz[1]);
                if (m < 1 || n < 1 || m > 10 || n > 10) throw new FormatException();
                string[][] c = new string[m][];
                string[] a = new string[m];
                for (int i = 0; i < m; i++)
                {
                    string[] t = Tokens(lines[1 + i]);
                    if (t.Length != n + 1) throw new FormatException();
                    c[i] = t.Take(n).ToArray();
                    a[i] = t[n];
                }
                string[] b = Tokens(lines[1 + m]);
                if (b.Length != n) throw new FormatException();
                TbM.Text = m.ToString(); TbN.Text = n.ToString();
                Build(m, n, c, a, b);
                Output.Clear();
            }
            catch (Exception ex) when (ex is FormatException || ex is IndexOutOfRangeException || ex is IOException)
            {
                MessageBox.Show("Не удалось прочитать файл.", "Ошибка");
            }
        }
    }
}

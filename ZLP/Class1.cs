using System.Text.RegularExpressions;
using System.Globalization;

namespace ZLP
{
    public abstract partial class Methods
    {
        private static readonly List<double> coefsVector = [];
        private static readonly List<double> coefficients = [];
        private static readonly List<double> result = [];
        private static readonly List<double> exponents = [];

        private static readonly List<int> xCnt = [];

        private static double[,]? First_res { get; set; } = null;

        private static readonly int e = 4;
        private static int count = 1;
        private static int lastExponent = 0;
        private static int indexCol = -1;
        private static int indexRow = -1;
        private static int constraintsTarget = 0;

        public static void Simplex_Method(string a)
        {
            VectorDecisions(a); // 28x^1+35x^2+4x^3
            Limitations(); // 2,1x^1+2,3x^2+3,2x^3<=1500    0,09^1+0,07x^2+0,7x^3<=400    7x^1+9x^2+8x^3<=4200
            CreateMatrix();
            PrintMatrix(First_res);

            while (true)
            {
                int lastRow = First_res.GetLength(0) - 1;
                int lastCol = First_res.GetLength(1) - 1;

                bool allNonPositive = true;
                for (int j = 0; j < lastCol; j++)
                {
                    if (First_res[lastRow, j] > 0)
                    {
                        allNonPositive = false;
                        break;
                    }
                }

                if (allNonPositive)
                    break;

                FindPermissiveElement(First_res);
                MatrixRecalculation(First_res);
                PrintMatrix(First_res);

                Console.WriteLine();
                for (int i = 0; i < lastCol; i++)
                    Console.Write($"x{i} = {Math.Round(First_res[lastRow, i], e)}  ");
                Console.WriteLine($"\nЗначение F = {Math.Round(First_res[lastRow, lastCol] * -1, e)}");
            }
        }

        private static string VectorDecisions(string a)
        {
            if (string.IsNullOrEmpty(a)) throw new Exception("Введите функцию.");

            List<double> parts = [];

            foreach (Match match in Regex.Matches(a, @"-?\d+(?:[.,]\d+)?").Cast<Match>())
            {
                string token = match.Value.Replace(',', '.');
                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                    parts.Add(number);
            }

            double[] doubles = [.. parts];

            for (int i = 0; i < doubles.Length; i++)
                if (i % 2 == 0) coefsVector.Add(doubles[i]);
                else xCnt.Add((int)doubles[i] - 1);

            if (a.Contains('=')) coefsVector.RemoveAt(coefsVector.Count - 1);

            constraintsTarget = xCnt.Count == 0 ? 0 : xCnt.Distinct().Count();

            return a;
        }

        private static void Limitations()
        {
            if (constraintsTarget <= 0)
            {
                throw new Exception("Не удалось определить число переменных из функции. Введите корректную целевую функцию.");
            }

            count = 1;

            for (int i = 1; i <= constraintsTarget; i++)
            {
                Console.Write($"\nВведите {i}/{constraintsTarget} ограничение: ");

                string? input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    throw new Exception("Введите ограничение в корректном формате.");

                int maxExponentInLine = 0;
                foreach (Match m in Regex.Matches(input, @"x\^(\d+)").Cast<Match>())
                    if (int.TryParse(m.Groups[1].Value, out int exp))
                        maxExponentInLine = Math.Max(maxExponentInLine, exp);
                lastExponent = Math.Max(lastExponent, maxExponentInLine);

                string? op = input.Contains("<=") ? "<=" : (input.Contains(">=") ? ">=" : null);
                switch (op)
                {
                    case "<=":
                        input = input.Replace("<=", $"+1x^{++lastExponent}=");
                        break;
                    case ">=":
                        input = input.Replace(">=", $"-1x^{++lastExponent}=");
                        break;
                }

                foreach (Match match in Regex.Matches(input, @"([+-]?\d*)x\^(\d+)|=([+-]?\d+(?:[.,]\d+)?)").Cast<Match>())
                {
                    if (match.Groups[1].Success)
                    {
                        double coefficient = 1;
                        if (match.Groups[1].Value == "+" || match.Groups[1].Value == "-")
                            coefficient = match.Groups[1].Value == "+" ? 1 : -1;
                        else
                        {
                            string coefToken = match.Groups[1].Value.Replace(',', '.');
                            if (double.TryParse(coefToken, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedCoefficient))
                                coefficient = parsedCoefficient;
                        }

                        coefficients.Add(coefficient);
                        exponents.Add(double.Parse(match.Groups[2].Value) - 1);
                    }
                    else if (match.Groups[3].Success)
                    {
                        string rhsToken = match.Groups[3].Value.Replace(',', '.');
                        if (double.TryParse(rhsToken, NumberStyles.Float, CultureInfo.InvariantCulture, out double rhs))
                            result.Add(rhs);
                    }
                }

                count++;
            }
        }

        private static double[,] CreateMatrix()
        {
            First_res = new double[count, lastExponent + 1];

            int coefIndex = 0;
            for (int i = 0; i < count - 1; i++)
                for (int j = 0; j < lastExponent; j++)
                    if (coefIndex < coefficients.Count && exponents[coefIndex] == j)
                        First_res[i, j] = coefficients[coefIndex++];

            for (int j = 0; j < xCnt.Count; j++)
                First_res[count - 1, xCnt[j]] = coefsVector[j];

            for (int i = 0; i < result.Count; i++)
                First_res[i, lastExponent] = result[i];

            return First_res;
        }

        private static void PrintMatrix(double[,] arr)
        {
            for (int i = 0; i < arr.GetLength(0); i++)
            {
                for (int j = 0; j < arr.GetLength(1); j++)
                    Console.Write(Math.Round(arr[i, j], e) + "\t");
                Console.WriteLine();
            }
        }

        private static void FindPermissiveElement(double[,] arr)
        {
            int rows = arr.GetLength(0);
            int cols = arr.GetLength(1);

            List<int> positiveColumns = [];
            bool[] isPositiveColumn = new bool[cols - 1];
            for (int j = 0; j < cols - 1; j++)
            {
                bool positive = arr[rows - 1, j] > 0;
                isPositiveColumn[j] = positive;
                if (positive) positiveColumns.Add(j);
            }

            int newCols = positiveColumns.Count + 1;
            double[,] newMatrix = new double[rows + 3, newCols];

            for (int j = 0; j < newCols - 1; j++)
                newMatrix[0, j] = positiveColumns[j];
            newMatrix[0, newCols - 1] = cols - 1;

            for (int i = 0; i < rows; i++)
            {
                int newColIndex = 0;
                for (int j = 0; j < cols - 1; j++)
                    if (isPositiveColumn[j])
                        newMatrix[i + 1, newColIndex++] = Math.Abs(arr[i, j]);
                newMatrix[i + 1, newCols - 1] = arr[i, cols - 1];
            }

            newMatrix[rows, newCols - 1] = 0;

            for (int i = 1; i < rows + 1; i++)
            {
                double divisor = newMatrix[i, newCols - 1];
                if (divisor != 0)
                    for (int j = 0; j < newCols - 1; j++)
                        if (newMatrix[i, j] != 0)
                            newMatrix[i, j] = divisor / newMatrix[i, j];
            }

            for (int j = 0; j < newCols - 1; j++)
            {
                double minValue = double.MaxValue;
                for (int i = 0; i < rows + 1; i++)
                    if (i != 0 && i <= rows - 1 && newMatrix[i, j] != 0 && newMatrix[i, j] < minValue)
                        minValue = newMatrix[i, j];
                newMatrix[rows + 1, j] = minValue;
            }

            for (int j = 0; j < newCols - 1; j++)
                newMatrix[rows + 2, j] = newMatrix[rows, j] * newMatrix[rows + 1, j];

            double maxValue = double.MinValue;
            for (int j = 0; j < newCols - 1; j++)
            {
                if (newMatrix[rows + 2, j] > maxValue)
                {
                    maxValue = newMatrix[rows + 2, j];
                    indexCol = j;
                }
            }

            for (int i = 1; i < rows + 1; i++)
            {
                if (Math.Abs(newMatrix[i, indexCol] - newMatrix[rows + 1, indexCol]) < 1e-3)
                {
                    indexRow = i - 1;
                    break;
                }
            }

            indexCol = (int)newMatrix[0, indexCol];

            Console.WriteLine();
            PrintMatrix(newMatrix);

            Console.WriteLine($"Максимальный элемент последней строки: {Math.Round(maxValue, e)}, " +
                              $"индекс столбца: {indexCol}, " +
                              $"индекс строки: {indexRow}");
        }

        public static void MatrixRecalculation(double[,] arr)
        {
            int rows = arr.GetLength(0);
            int cols = arr.GetLength(1);

            double Apq = arr[indexRow, indexCol];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    if (i == indexRow || j == indexCol) continue;
                    double Apj = arr[indexRow, j];
                    double Aiq = arr[i, indexCol];
                    arr[i, j] = arr[i, j] - ((Apj * Aiq) / Apq);
                }
            }

            for (int i = 0; i < rows; i++)
                if (i != indexRow) arr[i, indexCol] = 0;

            for (int j = 0; j < cols; j++)
                arr[indexRow, j] /= Apq;
        }
    }
}
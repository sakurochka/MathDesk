namespace MathDesk.Core;

public enum SolveMethod
{
    Gaussian,
    Cramer
}

public sealed record SolveResult(double[] Values, IReadOnlyList<string> Steps, double Determinant, bool DeterminantUnderflow = false, bool DeterminantOverflow = false);

public sealed class SingularMatrixException(string message) : Exception(message);

public static class LinearSystemSolver
{
    private const double RelativeEpsilon = 1e-12;

    public static SolveResult Solve(double[,] coefficients, double[] constants, SolveMethod method)
    {
        ArgumentNullException.ThrowIfNull(coefficients);
        ArgumentNullException.ThrowIfNull(constants);
        var size = coefficients.GetLength(0);
        if (size == 0 || coefficients.GetLength(1) != size || constants.Length != size)
            throw new ArgumentException("Матрица должна быть квадратной, а число свободных членов — совпадать с её размером.");
        if (method is not (SolveMethod.Gaussian or SolveMethod.Cramer))
            throw new ArgumentOutOfRangeException(nameof(method), "Выбран неизвестный метод решения.");

        for (var row = 0; row < size; row++)
        {
            if (!double.IsFinite(constants[row])) throw new ArgumentException("Свободные члены должны быть конечными числами.");
            for (var column = 0; column < size; column++)
                if (!double.IsFinite(coefficients[row, column]))
                    throw new ArgumentException("Коэффициенты матрицы должны быть конечными числами.");
        }

        return method == SolveMethod.Gaussian
            ? SolveGaussian(coefficients, constants)
            : SolveCramer(coefficients, constants);
    }

    private static SolveResult SolveGaussian(double[,] source, double[] values)
    {
        var n = values.Length;
        var rowScales = GetRowScales(source);
        var matrix = new double[n, n + 1];
        var steps = new List<string> { "Исходная расширенная матрица [A | b]." };
        for (var row = 0; row < n; row++)
        {
            for (var column = 0; column < n; column++) matrix[row, column] = source[row, column];
            matrix[row, n] = values[row];
        }

        for (var pivotColumn = 0; pivotColumn < n; pivotColumn++)
        {
            var pivotRow = pivotColumn;
            var bestRatio = -1d;
            for (var row = pivotColumn; row < n; row++)
            {
                var ratio = rowScales[row] == 0 ? 0 : Math.Abs(matrix[row, pivotColumn]) / rowScales[row];
                if (ratio > bestRatio) { bestRatio = ratio; pivotRow = row; }
            }

            if (IsEffectivelyZero(matrix[pivotRow, pivotColumn], rowScales[pivotRow]))
                throw new SingularMatrixException("У системы нет единственного решения: матрица вырождена или строки линейно зависимы.");

            if (pivotRow != pivotColumn)
            {
                for (var column = pivotColumn; column <= n; column++)
                    (matrix[pivotColumn, column], matrix[pivotRow, column]) = (matrix[pivotRow, column], matrix[pivotColumn, column]);
                (rowScales[pivotColumn], rowScales[pivotRow]) = (rowScales[pivotRow], rowScales[pivotColumn]);
                steps.Add($"Меняем местами строки {pivotColumn + 1} и {pivotRow + 1} (выбор главного элемента).\n{FormatMatrix(matrix, n)}");
            }

            var pivot = matrix[pivotColumn, pivotColumn];
            for (var row = pivotColumn + 1; row < n; row++)
            {
                var factor = matrix[row, pivotColumn] / pivot;
                for (var column = pivotColumn; column <= n; column++)
                {
                    matrix[row, column] -= factor * matrix[pivotColumn, column];
                    EnsureFinite(matrix[row, column]);
                }
            }
            steps.Add($"Обнуляем элементы ниже a{pivotColumn + 1}{pivotColumn + 1}.\n{FormatMatrix(matrix, n)}");
        }

        var solution = new double[n];
        for (var row = n - 1; row >= 0; row--)
        {
            var sum = matrix[row, n];
            for (var column = row + 1; column < n; column++) sum -= matrix[row, column] * solution[column];
            solution[row] = sum / matrix[row, row];
            EnsureFinite(solution[row]);
        }
        steps.Add("Обратный ход: последовательно находим неизвестные.");
        var determinant = CalculateDeterminant(source);
        return new SolveResult(solution, steps, determinant.Value, determinant.Underflow, determinant.Overflow);
    }

    private static SolveResult SolveCramer(double[,] coefficients, double[] constants)
    {
        var actualDeterminant = CalculateDeterminant(coefficients);
        var rowScaledCoefficients = new double[constants.Length, constants.Length];
        var rowScaledConstants = new double[constants.Length];
        for (var row = 0; row < constants.Length; row++)
        {
            var rowScale = 0d;
            for (var column = 0; column < constants.Length; column++)
                rowScale = Math.Max(rowScale, Math.Abs(coefficients[row, column]));
            if (rowScale == 0)
                throw new SingularMatrixException("Метод Крамера неприменим: в матрице есть нулевая строка.");
            for (var column = 0; column < constants.Length; column++)
                rowScaledCoefficients[row, column] = coefficients[row, column] / rowScale;
            rowScaledConstants[row] = constants[row] / rowScale;
            EnsureFinite(rowScaledConstants[row]);
        }

        var scaledDeterminant = CalculateDeterminant(rowScaledCoefficients);
        if (scaledDeterminant.Sign == 0)
            throw new SingularMatrixException("Метод Крамера применим только при ненулевом определителе. Для этой матрицы det(A) = 0.");

        var n = constants.Length;
        var solution = new double[n];
        var steps = new List<string> { $"Вычисляем det(A) = {FormatDeterminant(actualDeterminant)}." };
        for (var column = 0; column < n; column++)
        {
            var replaced = (double[,])rowScaledCoefficients.Clone();
            for (var row = 0; row < n; row++) replaced[row, column] = rowScaledConstants[row];
            var numerator = CalculateDeterminant(replaced, applyRelativeTolerance: false);
            solution[column] = DeterminantRatio(numerator, scaledDeterminant);
            EnsureFinite(solution[column]);
            steps.Add($"det(A{column + 1}) / det(A) = {Format(solution[column])}.");
        }
        return new SolveResult(solution, steps, actualDeterminant.Value, actualDeterminant.Underflow, actualDeterminant.Overflow);
    }

    private static DeterminantValue CalculateDeterminant(double[,] source, bool applyRelativeTolerance = true)
    {
        var n = source.GetLength(0);
        var rowScales = GetRowScales(source);
        if (rowScales.Any(scale => scale == 0)) return DeterminantValue.Zero;
        var matrix = new double[n, n];
        var logMagnitude = 0d;
        for (var row = 0; row < n; row++)
        {
            logMagnitude += Math.Log(rowScales[row]);
            for (var column = 0; column < n; column++)
                matrix[row, column] = source[row, column] / rowScales[row];
        }
        var sign = 1d;
        for (var column = 0; column < n; column++)
        {
            var pivotRow = column;
            for (var row = column; row < n; row++)
                if (Math.Abs(matrix[row, column]) > Math.Abs(matrix[pivotRow, column])) pivotRow = row;
            var pivotMagnitude = Math.Abs(matrix[pivotRow, column]);
            if (pivotMagnitude == 0 || (applyRelativeTolerance && pivotMagnitude <= RelativeEpsilon))
                return DeterminantValue.Zero;
            if (pivotRow != column)
            {
                for (var j = column; j < n; j++)
                    (matrix[column, j], matrix[pivotRow, j]) = (matrix[pivotRow, j], matrix[column, j]);
                sign *= -1;
            }
            var pivot = matrix[column, column];
            if (pivot < 0) sign *= -1;
            logMagnitude += Math.Log(Math.Abs(pivot));
            for (var row = column + 1; row < n; row++)
            {
                var factor = matrix[row, column] / pivot;
                for (var j = column + 1; j < n; j++) matrix[row, j] -= factor * matrix[column, j];
            }
        }
        var overflow = logMagnitude > Math.Log(double.MaxValue);
        var underflow = logMagnitude < Math.Log(double.Epsilon);
        var magnitude = overflow || underflow ? 0 : Math.Exp(logMagnitude);
        if (!double.IsFinite(magnitude)) { overflow = true; magnitude = 0; }
        if (magnitude == 0 && !overflow) underflow = true;
        return new DeterminantValue(sign * magnitude, underflow, overflow, logMagnitude, sign);
    }

    private readonly record struct DeterminantValue(double Value, bool Underflow, bool Overflow, double LogMagnitude, double Sign)
    {
        public static DeterminantValue Zero => new(0, false, false, double.NegativeInfinity, 0);
    }

    private static double DeterminantRatio(DeterminantValue numerator, DeterminantValue denominator)
    {
        if (numerator.Sign == 0) return 0;
        var logMagnitude = numerator.LogMagnitude - denominator.LogMagnitude;
        if (logMagnitude > Math.Log(double.MaxValue))
            throw new ArithmeticException("Решение по формуле Крамера выходит за диапазон double.");
        if (logMagnitude < Math.Log(double.Epsilon)) return 0;
        var magnitude = Math.Exp(logMagnitude);
        EnsureFinite(magnitude);
        return numerator.Sign * denominator.Sign * magnitude;
    }

    private static double[] GetRowScales(double[,] matrix)
    {
        var scales = new double[matrix.GetLength(0)];
        for (var row = 0; row < matrix.GetLength(0); row++)
            for (var column = 0; column < matrix.GetLength(1); column++)
                scales[row] = Math.Max(scales[row], Math.Abs(matrix[row, column]));
        return scales;
    }

    private static bool IsEffectivelyZero(double value, double rowScale) =>
        rowScale == 0 || Math.Abs(value) / rowScale <= RelativeEpsilon;

    private static void EnsureFinite(double value)
    {
        if (!double.IsFinite(value))
            throw new ArithmeticException("Промежуточный результат вышел за диапазон double. Проверьте масштаб коэффициентов.");
    }

    private static string FormatDeterminant(DeterminantValue determinant) => determinant.Underflow
        ? "меньше диапазона double"
        : determinant.Overflow ? "больше диапазона double" : Format(determinant.Value);

    private static string FormatMatrix(double[,] matrix, int n)
    {
        var rows = new string[n];
        for (var row = 0; row < n; row++)
        {
            var cells = Enumerable.Range(0, n + 1).Select(column => Format(matrix[row, column]));
            rows[row] = "[ " + string.Join("   ", cells.Take(n)) + "  |  " + cells.Last() + " ]";
        }
        return string.Join(Environment.NewLine, rows);
    }

    private static string Format(double value) => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
}

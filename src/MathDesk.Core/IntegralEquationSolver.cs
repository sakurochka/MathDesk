namespace MathDesk.Core;

public sealed record IntegralEquationValue(double X, double Value);
public sealed record IntegralEquationResult(IReadOnlyList<IntegralEquationValue> Values, IReadOnlyList<string> Steps);

/// <summary>Numerical Nyström solver for φ(x) = g(x) + λ∫ K(x,t)φ(t)dt on a finite interval.</summary>
public static class IntegralEquationSolver
{
    public static IntegralEquationResult SolveFredholmSecondKind(
        MathExpression forcing,
        MathExpression kernel,
        double lambda,
        double lower,
        double upper,
        int intervals = 20)
    {
        ArgumentNullException.ThrowIfNull(forcing);
        ArgumentNullException.ThrowIfNull(kernel);
        if (!double.IsFinite(lambda)) throw new ArgumentException("Параметр λ должен быть конечным числом.");
        if (!double.IsFinite(lower) || !double.IsFinite(upper) || lower >= upper)
            throw new ArgumentException("Для интегрального уравнения требуется конечный интервал с a < b.");
        if (intervals < 2 || intervals % 2 != 0 || intervals > 100)
            throw new ArgumentException("Задайте чётное число отрезков от 2 до 100, например 20.");

        var count = intervals + 1;
        var width = upper - lower;
        if (!double.IsFinite(width)) throw new ArgumentException("Разность границ слишком велика для double.");
        var step = width / intervals;
        if (!double.IsFinite(step)) throw new ArgumentException("Ширина интервала слишком велика для численных вычислений.");
        if (step == 0 || lower + step == lower)
            throw new ArgumentException("Интервал слишком мал для заданной сетки и точности double.");
        var points = Enumerable.Range(0, count).Select(index => lower + index * step).ToArray();
        if (points.Any(point => !double.IsFinite(point)))
            throw new ArgumentException("Не удалось построить конечные узлы сетки.");
        var weights = new double[count];
        for (var index = 0; index < count; index++)
            weights[index] = step / 3 * (index == 0 || index == intervals ? 1 : index % 2 == 0 ? 2 : 4);

        var coefficients = new double[count, count];
        var constants = new double[count];
        for (var row = 0; row < count; row++)
        {
            constants[row] = forcing.Evaluate(points[row]);
            for (var column = 0; column < count; column++)
            {
                var identity = row == column ? 1 : 0;
                coefficients[row, column] = identity - lambda * weights[column] * kernel.Evaluate(points[row], points[column]);
                if (!double.IsFinite(coefficients[row, column]))
                    throw new ExpressionException("Коэффициенты уравнения вышли за диапазон конечных чисел.");
            }
        }

        var result = LinearSystemSolver.Solve(coefficients, constants, SolveMethod.Gaussian);
        var values = points.Select((point, index) => new IntegralEquationValue(point, result.Values[index])).ToArray();
        var steps = new[]
        {
            "Уравнение второго рода преобразовано методом Найстрёма в систему линейных уравнений.",
            $"Квадратура Симпсона: {intervals} отрезков, {count} узлов.",
            "Полученная система решена методом Гаусса с выбором главного элемента."
        };
        return new IntegralEquationResult(values, steps);
    }
}

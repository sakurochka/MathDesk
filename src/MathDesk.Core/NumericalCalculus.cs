namespace MathDesk.Core;

public sealed record LimitEstimate(double Value, bool AppearsConverged, int Samples);

public static class NumericalCalculus
{
    public static double IntegrateSimpson(MathExpression function, double lower, double upper, int intervals = 1000)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (!double.IsFinite(lower) || !double.IsFinite(upper))
            throw new ArgumentException("Границы интегрирования должны быть конечными числами.");
        if (intervals < 2 || intervals % 2 != 0 || intervals > 100_000)
            throw new ArgumentException("Для метода Симпсона задайте чётное число отрезков от 2 до 100000.");
        if (lower == upper) return 0;

        var width = upper - lower;
        if (!double.IsFinite(width)) throw new ArgumentException("Разность границ интегрирования слишком велика для double.");
        var step = width / intervals;
        if (step == 0 || lower + step == lower)
            throw new ArgumentException("Интервал слишком мал для заданного числа отрезков и точности double.");
        var sum = function.Evaluate(lower) + function.Evaluate(upper);
        for (var index = 1; index < intervals; index++)
        {
            var value = function.Evaluate(lower + index * step);
            sum += (index % 2 == 0 ? 2 : 4) * value;
        }
        var result = sum * step / 3;
        if (!double.IsFinite(result)) throw new ExpressionException("Интеграл вышел за диапазон конечных чисел.");
        return result;
    }

    public static LimitEstimate ApproximateLimitAtPoint(MathExpression function, double point, int direction, int samples = 10)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (!double.IsFinite(point)) throw new ArgumentException("Точка предела должна быть конечным числом.");
        if (direction is not (-1 or 1)) throw new ArgumentOutOfRangeException(nameof(direction));
        if (samples < 2) throw new ArgumentOutOfRangeException(nameof(samples), "Нужно не меньше двух точек для оценки предела.");

        var step = Math.Max(0.01, Math.Abs(point) * 0.01);
        var values = new double[samples];
        for (var index = 0; index < samples; index++)
        {
            var x = point + direction * step;
            if (x == point) throw new ExpressionException("Невозможно приблизиться к этой точке с доступной точностью double.");
            values[index] = function.Evaluate(x);
            step *= 0.1;
        }
        return MakeEstimate(values);
    }

    public static LimitEstimate ApproximateLimitAtInfinity(MathExpression function, int direction, int samples = 8)
    {
        ArgumentNullException.ThrowIfNull(function);
        if (direction is not (-1 or 1)) throw new ArgumentOutOfRangeException(nameof(direction));
        if (samples < 2) throw new ArgumentOutOfRangeException(nameof(samples), "Нужно не меньше двух точек для оценки предела.");
        var values = new double[samples];
        for (var index = 0; index < samples; index++)
            values[index] = function.Evaluate(direction * Math.Pow(10, index + 1));
        return MakeEstimate(values);
    }

    private static LimitEstimate MakeEstimate(double[] values)
    {
        var previousDifference = double.PositiveInfinity;
        var appearsConverged = true;
        for (var index = Math.Max(1, values.Length - 2); index < values.Length; index++)
        {
            var difference = Math.Abs(values[index] - values[index - 1]);
            var tolerance = 1e-4 * Math.Max(1, Math.Abs(values[index]));
            if (difference > tolerance || difference > previousDifference) appearsConverged = false;
            previousDifference = difference;
        }
        return new LimitEstimate(values[^1], appearsConverged, values.Length);
    }
}

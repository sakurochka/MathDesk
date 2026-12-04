using MathDesk.Core;

namespace MathDesk.Core.Tests;

[TestClass]
public sealed class CalculusTests
{
    [TestMethod]
    public void ExpressionParserRespectsPowerAndUnaryPrecedence()
    {
        Assert.AreEqual(-4d, MathExpression.Parse("-x^2").Evaluate(2), 1e-10);
        Assert.AreEqual(512d, MathExpression.Parse("2^3^2").Evaluate(0), 1e-10);
    }

    [TestMethod]
    public void ExpressionParserSupportsFunctionsAndUnicodeTokens()
    {
        Assert.AreEqual(0d, MathExpression.Parse("sin(π)").Evaluate(0), 1e-10);
        Assert.AreEqual(9d, MathExpression.Parse("sqrt(x^2) + 5").Evaluate(4), 1e-10);
    }

    [TestMethod]
    public void ExpressionParserRejectsExcessiveLengthAndNesting()
    {
        Assert.ThrowsExactly<ExpressionException>(() => MathExpression.Parse(new string('x', 513)));
        Assert.ThrowsExactly<ExpressionException>(() => MathExpression.Parse(new string('(', 65) + "x" + new string(')', 65)));
    }

    [TestMethod]
    public void SimpsonIntegratesPolynomial()
    {
        var result = NumericalCalculus.IntegrateSimpson(MathExpression.Parse("x^2"), 0, 1, 100);

        Assert.AreEqual(1d / 3, result, 1e-10);
    }

    [TestMethod]
    public void LimitEstimatorApproximatesSincAtZeroFromBothSides()
    {
        var function = MathExpression.Parse("sin(x)/x");
        var left = NumericalCalculus.ApproximateLimitAtPoint(function, 0, -1);
        var right = NumericalCalculus.ApproximateLimitAtPoint(function, 0, 1);

        Assert.AreEqual(1d, left.Value, 1e-6);
        Assert.AreEqual(1d, right.Value, 1e-6);
        Assert.IsTrue(left.AppearsConverged);
        Assert.IsTrue(right.AppearsConverged);
    }

    [TestMethod]
    public void LimitEstimatorSamplesBothInfinities()
    {
        var function = MathExpression.Parse("1/x");
        var positive = NumericalCalculus.ApproximateLimitAtInfinity(function, 1);
        var negative = NumericalCalculus.ApproximateLimitAtInfinity(function, -1);

        Assert.AreEqual(0d, positive.Value, 1e-5);
        Assert.AreEqual(0d, negative.Value, 1e-5);
        Assert.IsTrue(positive.AppearsConverged);
        Assert.IsTrue(negative.AppearsConverged);
    }

    [TestMethod]
    public void LimitEstimatorDoesNotMarkOscillationAsConverged()
    {
        var estimate = NumericalCalculus.ApproximateLimitAtInfinity(MathExpression.Parse("sin(x)"), 1);

        Assert.IsFalse(estimate.AppearsConverged);
    }

    [TestMethod]
    public void LimitCanBeEvaluatedFromTheDefinedSideOnly()
    {
        var function = MathExpression.Parse("sqrt(x)");
        var right = NumericalCalculus.ApproximateLimitAtPoint(function, 0, 1);

        Assert.AreEqual(0d, right.Value, 1e-5);
        Assert.IsTrue(right.AppearsConverged);
        Assert.ThrowsExactly<ExpressionException>(() => NumericalCalculus.ApproximateLimitAtPoint(function, 0, -1));
    }

    [TestMethod]
    public void NystromSolverSolvesConstantFredholmEquation()
    {
        var result = IntegralEquationSolver.SolveFredholmSecondKind(
            MathExpression.Parse("1"), MathExpression.Parse("1"), 0.5, 0, 1, 20);

        Assert.HasCount(21, result.Values);
        foreach (var value in result.Values)
            Assert.AreEqual(2d, value.Value, 1e-8);
    }
}

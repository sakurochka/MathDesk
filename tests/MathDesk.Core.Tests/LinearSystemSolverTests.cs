using MathDesk.Core;

namespace MathDesk.Core.Tests;

[TestClass]
public sealed class LinearSystemSolverTests
{
    private static readonly double[,] ExampleMatrix =
    {
        { 2, 1, -1 },
        { -3, -1, 2 },
        { -2, 1, 2 }
    };
    private static readonly double[] ExampleConstants = [8, -11, -3];

    [TestMethod]
    public void GaussianSolvesExampleSystem()
    {
        var result = LinearSystemSolver.Solve(ExampleMatrix, ExampleConstants, SolveMethod.Gaussian);

        AssertValues(new[] { 2d, 3d, -1d }, result.Values);
        Assert.AreEqual(-1d, result.Determinant, 1e-8);
        Assert.IsGreaterThanOrEqualTo(3, result.Steps.Count);
    }

    [TestMethod]
    public void CramerSolvesExampleSystem()
    {
        var result = LinearSystemSolver.Solve(ExampleMatrix, ExampleConstants, SolveMethod.Cramer);

        AssertValues(new[] { 2d, 3d, -1d }, result.Values);
    }

    [TestMethod]
    public void GaussianPivotsWhenFirstDiagonalElementIsZero()
    {
        var result = LinearSystemSolver.Solve(new[,] { { 0d, 1d }, { 2d, 3d } }, [1d, 5d], SolveMethod.Gaussian);

        AssertValues(new[] { 1d, 1d }, result.Values);
    }

    [TestMethod]
    public void SingularSystemHasNoUniqueSolution()
    {
        Assert.ThrowsExactly<SingularMatrixException>(() =>
            LinearSystemSolver.Solve(new[,] { { 1d, 2d }, { 2d, 4d } }, [3d, 6d], SolveMethod.Gaussian));
    }

    [TestMethod]
    public void BothMethodsHandleUniformlySmallCoefficients()
    {
        var coefficients = new[,] { { 1e-200, 0d }, { 0d, 1e-200 } };
        var constants = new[] { 1e-200, 1e-200 };

        foreach (var method in new[] { SolveMethod.Gaussian, SolveMethod.Cramer })
        {
            var result = LinearSystemSolver.Solve(coefficients, constants, method);
            AssertValues(new[] { 1d, 1d }, result.Values);
            Assert.IsTrue(result.DeterminantUnderflow);
        }
    }

    [TestMethod]
    public void BothMethodsHandleRowsWithDifferentScales()
    {
        var coefficients = new[,] { { 1e12, 0d }, { 0d, 0.1 } };
        var constants = new[] { 1e12, 0.1 };

        foreach (var method in new[] { SolveMethod.Gaussian, SolveMethod.Cramer })
            AssertValues(new[] { 1d, 1d }, LinearSystemSolver.Solve(coefficients, constants, method).Values);
    }

    [TestMethod]
    public void BothMethodsReportDeterminantOutsideDoubleRangeWithoutLosingSolution()
    {
        var coefficients = new[,] { { 1e200, 0d }, { 0d, 1e200 } };
        var constants = new[] { 1e200, 1e200 };

        foreach (var method in new[] { SolveMethod.Gaussian, SolveMethod.Cramer })
        {
            var result = LinearSystemSolver.Solve(coefficients, constants, method);
            AssertValues(new[] { 1d, 1d }, result.Values);
            Assert.IsTrue(result.DeterminantOverflow);
        }
    }

    [TestMethod]
    public void BothMethodsHandleSubnormalSingleCoefficient()
    {
        foreach (var method in new[] { SolveMethod.Gaussian, SolveMethod.Cramer })
        {
            var result = LinearSystemSolver.Solve(new[,] { { double.Epsilon } }, [double.Epsilon], method);
            AssertValues(new[] { 1d }, result.Values);
        }
    }

    [TestMethod]
    public void CramerDoesNotOverflowIntermediateDeterminantsWhenSolutionIsFinite()
    {
        var coefficients = new[,] { { 1e-200, 0d }, { 0d, 1e200 } };
        var constants = new[] { 1e100, 1e200 };

        var result = LinearSystemSolver.Solve(coefficients, constants, SolveMethod.Cramer);

        AssertValues(new[] { 1e300, 1d }, result.Values);
    }

    [TestMethod]
    public void RejectsNonFiniteInput()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            LinearSystemSolver.Solve(new[,] { { double.NaN } }, [1d], SolveMethod.Gaussian));
    }

    private static void AssertValues(double[] expected, double[] actual)
    {
        Assert.HasCount(expected.Length, actual);
        for (var index = 0; index < expected.Length; index++)
        {
            var tolerance = 1e-8 * Math.Max(1, Math.Abs(expected[index]));
            Assert.AreEqual(expected[index], actual[index], tolerance, $"x{index + 1} differs");
        }
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using MathDesk.Core;

namespace MathDesk.Desktop.ViewModels;

public sealed class MatrixCellViewModel(string header, string value = "0") : INotifyPropertyChanged
{
    private string _value = value;
    public string Header { get; } = header;
    public string Value { get => _value; set { if (_value == value) return; _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); } }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class MatrixRowViewModel(int index, int size)
{
    public string Label => (index + 1).ToString(CultureInfo.InvariantCulture);
    public ObservableCollection<MatrixCellViewModel> Cells { get; } = new(Enumerable.Range(0, size + 1).Select(i => new MatrixCellViewModel(i == size ? "b" : $"x{i + 1}", i == size ? "1" : (i == index ? "1" : "0"))));
}

public sealed class MainViewModel : INotifyPropertyChanged
{
    private int _selectedTabIndex;
    private int _size = 3;
    private string _selectedMethod = "Гаусс";
    private string _status = "Заполните матрицу и нажмите «Вычислить».";
    private string _solution = "Пока нет";
    private string _determinant = "Пока нет";
    private string _steps = "После расчёта здесь появятся основные шаги решения.";
    private string _integralFunction = "x^2";
    private string _integralLower = "0";
    private string _integralUpper = "1";
    private string _integralIntervals = "1000";
    private string _integralResult = "Пока нет";
    private string _integralStatus = "Метод Симпсона вычисляет определённый интеграл численно.";
    private string _limitFunction = "sin(x)/x";
    private string _limitPoint = "0";
    private string _limitMode = "С двух сторон";
    private string _limitResult = "Пока нет";
    private string _limitDetails = "Для точки будут показаны приближения слева и справа.";
    private string _integralEquationForcing = "1";
    private string _integralEquationKernel = "1";
    private string _integralEquationLambda = "0.5";
    private string _integralEquationLower = "0";
    private string _integralEquationUpper = "1";
    private string _integralEquationIntervals = "20";
    private string _integralEquationValues = "Пока нет";
    private string _integralEquationStatus = "Решается уравнение φ(x) = g(x) + λ∫K(x,t)φ(t)dt.";

    public ObservableCollection<MatrixRowViewModel> Rows { get; } = [];
    public ObservableCollection<int> Sizes { get; } = [2, 3, 4, 5, 6];
    public ObservableCollection<string> Methods { get; } = ["Гаусс", "Крамер"];
    public ObservableCollection<string> LimitModes { get; } = ["С двух сторон", "Слева", "Справа", "Плюс бесконечность", "Минус бесконечность"];

    public ICommand CalculateCommand { get; }
    public ICommand LoadExampleCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand CalculateIntegralCommand { get; }
    public ICommand CalculateLimitCommand { get; }
    public ICommand CalculateIntegralEquationCommand { get; }

    public int SelectedTabIndex { get => _selectedTabIndex; set { if (_selectedTabIndex == value) return; _selectedTabIndex = value; OnPropertyChanged(); } }
    public int Size { get => _size; set { if (_size == value) return; _size = value; OnPropertyChanged(); RebuildRows(); ClearMatrixResult(); } }
    public string SelectedMethod
    {
        get => _selectedMethod;
        set
        {
            if (_selectedMethod == value) return;
            _selectedMethod = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SelectedMethodDescription));
        }
    }
    public string SelectedMethodDescription => SelectedMethod == "Крамер"
        ? "Решение через определители. Метод применим, если det(A) не равен нулю."
        : "Прямой и обратный ход с выбором главного элемента.";
    public string Status { get => _status; private set => Set(ref _status, value); }
    public string Solution { get => _solution; private set => Set(ref _solution, value); }
    public string Determinant { get => _determinant; private set => Set(ref _determinant, value); }
    public string Steps { get => _steps; private set => Set(ref _steps, value); }

    public string IntegralFunction { get => _integralFunction; set => Set(ref _integralFunction, value); }
    public string IntegralLower { get => _integralLower; set => Set(ref _integralLower, value); }
    public string IntegralUpper { get => _integralUpper; set => Set(ref _integralUpper, value); }
    public string IntegralIntervals { get => _integralIntervals; set => Set(ref _integralIntervals, value); }
    public string IntegralResult { get => _integralResult; private set => Set(ref _integralResult, value); }
    public string IntegralStatus { get => _integralStatus; private set => Set(ref _integralStatus, value); }

    public string LimitFunction { get => _limitFunction; set => Set(ref _limitFunction, value); }
    public string LimitPoint { get => _limitPoint; set => Set(ref _limitPoint, value); }
    public string LimitMode
    {
        get => _limitMode;
        set
        {
            if (!Set(ref _limitMode, value)) return;
            OnPropertyChanged(nameof(IsLimitPointVisible));
        }
    }
    public bool IsLimitPointVisible => LimitMode is "С двух сторон" or "Слева" or "Справа";
    public string LimitResult { get => _limitResult; private set => Set(ref _limitResult, value); }
    public string LimitDetails { get => _limitDetails; private set => Set(ref _limitDetails, value); }

    public string IntegralEquationForcing { get => _integralEquationForcing; set => Set(ref _integralEquationForcing, value); }
    public string IntegralEquationKernel { get => _integralEquationKernel; set => Set(ref _integralEquationKernel, value); }
    public string IntegralEquationLambda { get => _integralEquationLambda; set => Set(ref _integralEquationLambda, value); }
    public string IntegralEquationLower { get => _integralEquationLower; set => Set(ref _integralEquationLower, value); }
    public string IntegralEquationUpper { get => _integralEquationUpper; set => Set(ref _integralEquationUpper, value); }
    public string IntegralEquationIntervals { get => _integralEquationIntervals; set => Set(ref _integralEquationIntervals, value); }
    public string IntegralEquationValues { get => _integralEquationValues; private set => Set(ref _integralEquationValues, value); }
    public string IntegralEquationStatus { get => _integralEquationStatus; private set => Set(ref _integralEquationStatus, value); }

    public MainViewModel()
    {
        CalculateCommand = new RelayCommand(CalculateMatrix);
        LoadExampleCommand = new RelayCommand(LoadExample);
        ClearCommand = new RelayCommand(ClearMatrix);
        CalculateIntegralCommand = new RelayCommand(CalculateIntegral);
        CalculateLimitCommand = new RelayCommand(CalculateLimit);
        CalculateIntegralEquationCommand = new RelayCommand(CalculateIntegralEquation);
        RebuildRows();
    }

    private void RebuildRows()
    {
        Rows.Clear();
        for (var row = 0; row < Size; row++) Rows.Add(new MatrixRowViewModel(row, Size));
    }

    private void LoadExample()
    {
        Size = 3;
        var sample = new[,] { { "2", "1", "-1", "8" }, { "-3", "-1", "2", "-11" }, { "-2", "1", "2", "-3" } };
        for (var row = 0; row < Size; row++)
            for (var column = 0; column <= Size; column++) Rows[row].Cells[column].Value = sample[row, column];
        Status = "Пример загружен. Ожидается x1 = 2, x2 = 3, x3 = -1.";
        ClearMatrixResult();
    }

    private void ClearMatrix()
    {
        foreach (var row in Rows)
            foreach (var cell in row.Cells) cell.Value = "0";
        Status = "Матрица очищена.";
        ClearMatrixResult();
    }

    private void CalculateMatrix()
    {
        try
        {
            var coefficients = new double[Size, Size];
            var constants = new double[Size];
            for (var row = 0; row < Size; row++)
            {
                for (var column = 0; column <= Size; column++)
                {
                    var value = ParseNumber(Rows[row].Cells[column].Value, $"строке {row + 1}, столбце {column + 1}");
                    if (column == Size) constants[row] = value;
                    else coefficients[row, column] = value;
                }
            }
            var method = SelectedMethod == "Крамер" ? SolveMethod.Cramer : SolveMethod.Gaussian;
            var result = LinearSystemSolver.Solve(coefficients, constants, method);
            Solution = string.Join("     ", result.Values.Select((value, index) => $"x{index + 1} = {Format(value)}"));
            Determinant = result.DeterminantUnderflow
                ? "меньше диапазона double"
                : result.DeterminantOverflow ? "больше диапазона double" : Format(result.Determinant);
            Steps = string.Join(Environment.NewLine + Environment.NewLine, result.Steps);
            Status = "Расчёт выполнен.";
        }
        catch (Exception exception) when (IsInputOrCalculationError(exception))
        {
            ClearMatrixResult();
            Status = exception.Message;
        }
    }

    private void CalculateIntegral()
    {
        try
        {
            var function = MathExpression.Parse(IntegralFunction);
            var lower = ParseNumber(IntegralLower, "нижней границе");
            var upper = ParseNumber(IntegralUpper, "верхней границе");
            var intervals = ParseInteger(IntegralIntervals, "числе отрезков");
            var result = NumericalCalculus.IntegrateSimpson(function, lower, upper, intervals);
            IntegralResult = Format(result);
            IntegralStatus = $"Метод Симпсона, {intervals} отрезков. Значение является численным приближением.";
        }
        catch (Exception exception) when (IsInputOrCalculationError(exception))
        {
            IntegralResult = "Ошибка расчёта";
            IntegralStatus = exception.Message;
        }
    }

    private void CalculateLimit()
    {
        try
        {
            var function = MathExpression.Parse(LimitFunction);
            if (IsLimitPointVisible)
            {
                var point = ParseNumber(LimitPoint, "точке предела");
                if (LimitMode == "Слева" || LimitMode == "Справа")
                {
                    var direction = LimitMode == "Слева" ? -1 : 1;
                    var estimate = NumericalCalculus.ApproximateLimitAtPoint(function, point, direction);
                    LimitResult = estimate.AppearsConverged ? $"≈ {Format(estimate.Value)}" : "Сходимость не подтверждена";
                    LimitDetails = $"Приближение {(direction < 0 ? "слева" : "справа")}: {Format(estimate.Value)}.";
                }
                else
                {
                    var left = TryEstimateAtPoint(function, point, -1);
                    var right = TryEstimateAtPoint(function, point, 1);
                    LimitDetails = $"Слева: {FormatEstimate(left)}\nСправа: {FormatEstimate(right)}";
                    if (left is { AppearsConverged: true } && right is { AppearsConverged: true } && EstimatesAgree(left.Value, right.Value))
                    {
                        LimitResult = $"≈ {Format(left.Value / 2 + right.Value / 2)}";
                        LimitDetails += "\nПриближения слева и справа согласуются.";
                    }
                    else
                    {
                        LimitResult = "Предел не подтверждён";
                        LimitDetails += "\nСходимость и совпадение подходов численно не подтверждены.";
                    }
                }
            }
            else
            {
                var direction = LimitMode == "Плюс бесконечность" ? 1 : -1;
                var estimate = NumericalCalculus.ApproximateLimitAtInfinity(function, direction);
                LimitResult = $"≈ {Format(estimate.Value)}";
                LimitDetails = $"Предел при x → {(direction > 0 ? "+∞" : "−∞")}. " +
                    (estimate.AppearsConverged ? "Последние значения стабилизируются." : "Сходимость на выбранном диапазоне не подтверждена.");
            }
        }
        catch (Exception exception) when (IsInputOrCalculationError(exception))
        {
            LimitResult = "Ошибка расчёта";
            LimitDetails = exception.Message;
        }
    }

    private void CalculateIntegralEquation()
    {
        try
        {
            var forcing = MathExpression.Parse(IntegralEquationForcing);
            var kernel = MathExpression.Parse(IntegralEquationKernel);
            var lambda = ParseNumber(IntegralEquationLambda, "параметре λ");
            var lower = ParseNumber(IntegralEquationLower, "нижней границе");
            var upper = ParseNumber(IntegralEquationUpper, "верхней границе");
            var intervals = ParseInteger(IntegralEquationIntervals, "числе отрезков");
            if (intervals > 100) throw new ArgumentException("Для этого прототипа допустимо не более 100 отрезков.");

            var result = IntegralEquationSolver.SolveFredholmSecondKind(forcing, kernel, lambda, lower, upper, intervals);
            IntegralEquationValues = "x                  φ(x)" + Environment.NewLine +
                string.Join(Environment.NewLine, result.Values.Select(item => $"{Format(item.X),-18} {Format(item.Value)}"));
            IntegralEquationStatus = string.Join(Environment.NewLine, result.Steps);
        }
        catch (Exception exception) when (IsInputOrCalculationError(exception))
        {
            IntegralEquationValues = "Ошибка расчёта";
            IntegralEquationStatus = exception.Message;
        }
    }

    private void ClearMatrixResult()
    {
        Solution = "Пока нет";
        Determinant = "Пока нет";
        Steps = "После расчёта здесь появятся основные шаги решения.";
    }

    private static double ParseNumber(string text, string field)
    {
        var normalized = text.Trim().Replace(',', '.');
        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new FormatException($"Проверьте значение в поле «{field}».");
        return value;
    }

    private static int ParseInteger(string text, string field)
    {
        if (!int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"Введите целое число в поле «{field}».");
        return value;
    }

    private static LimitEstimate? TryEstimateAtPoint(MathExpression function, double point, int direction)
    {
        try { return NumericalCalculus.ApproximateLimitAtPoint(function, point, direction); }
        catch (ExpressionException) { return null; }
    }

    private static string FormatEstimate(LimitEstimate? estimate) => estimate is null
        ? "недоступно в действительной области определения"
        : Format(estimate.Value);

    private static bool EstimatesAgree(double left, double right)
    {
        var scale = Math.Max(1, Math.Max(Math.Abs(left), Math.Abs(right)));
        return Math.Abs(left / scale - right / scale) <= 1e-4;
    }

    private static string Format(double value) => value.ToString("G10", CultureInfo.InvariantCulture);
    private static bool IsInputOrCalculationError(Exception exception) => exception is FormatException or ExpressionException or SingularMatrixException or ArgumentException or ArithmeticException or KeyNotFoundException;

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class RelayCommand(Action execute) : ICommand
{
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => execute();
    public event EventHandler? CanExecuteChanged { add { } remove { } }
}

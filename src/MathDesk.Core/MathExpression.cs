using System.Globalization;

namespace MathDesk.Core;

public sealed class ExpressionException(string message) : Exception(message);

/// <summary>Parsed real-valued expression with support for x and t variables.</summary>
public sealed class MathExpression
{
    private const int MaxExpressionLength = 512;
    private const int MaxNestingDepth = 64;
    private readonly Node _root;

    private MathExpression(Node root) => _root = root;

    public static MathExpression Parse(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
            throw new ExpressionException("Введите математическое выражение.");
        if (source.Length > MaxExpressionLength)
            throw new ExpressionException($"Формула слишком длинная. Максимум {MaxExpressionLength} символов.");
        return new Parser(source).Parse();
    }

    public double Evaluate(double x)
    {
        if (!double.IsFinite(x)) throw new ExpressionException("Значение переменной должно быть конечным числом.");
        return Evaluate(new Dictionary<string, double> { ["x"] = x, ["t"] = x });
    }

    public double Evaluate(double x, double t)
    {
        if (!double.IsFinite(x) || !double.IsFinite(t)) throw new ExpressionException("Значения переменных должны быть конечными числами.");
        return Evaluate(new Dictionary<string, double> { ["x"] = x, ["t"] = t });
    }

    private double Evaluate(IReadOnlyDictionary<string, double> variables)
    {
        var result = _root.Evaluate(variables);
        if (!double.IsFinite(result))
            throw new ExpressionException("Вычисление выражения вышло за область действительных конечных чисел.");
        return result;
    }

    private abstract record Node
    {
        public abstract double Evaluate(IReadOnlyDictionary<string, double> variables);
    }

    private sealed record NumberNode(double Value) : Node
    {
        public override double Evaluate(IReadOnlyDictionary<string, double> variables) => Value;
    }

    private sealed record VariableNode(string Name) : Node
    {
        public override double Evaluate(IReadOnlyDictionary<string, double> variables) => variables[Name];
    }

    private sealed record UnaryNode(char Operator, Node Operand) : Node
    {
        public override double Evaluate(IReadOnlyDictionary<string, double> variables)
        {
            var value = Operand.Evaluate(variables);
            return Operator == '-' ? -value : value;
        }
    }

    private sealed record BinaryNode(char Operator, Node Left, Node Right) : Node
    {
        public override double Evaluate(IReadOnlyDictionary<string, double> variables)
        {
            var left = Left.Evaluate(variables);
            var right = Right.Evaluate(variables);
            return Operator switch
            {
                '+' => left + right,
                '-' => left - right,
                '*' => left * right,
                '/' => left / right,
                '^' => Math.Pow(left, right),
                _ => throw new InvalidOperationException("Неизвестная операция.")
            };
        }
    }

    private sealed record FunctionNode(string Name, Node Argument) : Node
    {
        public override double Evaluate(IReadOnlyDictionary<string, double> variables)
        {
            var value = Argument.Evaluate(variables);
            return Name switch
            {
                "sin" => Math.Sin(value),
                "cos" => Math.Cos(value),
                "tan" => Math.Tan(value),
                "asin" => Math.Asin(value),
                "acos" => Math.Acos(value),
                "atan" => Math.Atan(value),
                "sqrt" => Math.Sqrt(value),
                "abs" => Math.Abs(value),
                "exp" => Math.Exp(value),
                "ln" => Math.Log(value),
                "log" => Math.Log10(value),
                _ => throw new InvalidOperationException("Неизвестная функция.")
            };
        }
    }

    private sealed class Parser
    {
        private readonly string _source;
        private int _position;
        private int _nestingDepth;

        public Parser(string source)
        {
            _source = source.Replace("π", "pi", StringComparison.OrdinalIgnoreCase)
                .Replace("×", "*", StringComparison.Ordinal)
                .Replace("÷", "/", StringComparison.Ordinal)
                .Replace('−', '-')
                .Replace("√(", "sqrt(", StringComparison.Ordinal)
                .Replace(',', '.');
        }

        public MathExpression Parse()
        {
            var root = ParseAddition();
            SkipWhitespace();
            if (_position != _source.Length) Fail($"Лишний символ «{_source[_position]}».");
            return new MathExpression(root);
        }

        private Node ParseAddition()
        {
            var node = ParseMultiplication();
            while (true)
            {
                if (Eat('+')) node = new BinaryNode('+', node, ParseMultiplication());
                else if (Eat('-')) node = new BinaryNode('-', node, ParseMultiplication());
                else return node;
            }
        }

        private Node ParseMultiplication()
        {
            var node = ParseUnary();
            while (true)
            {
                if (Eat('*')) node = new BinaryNode('*', node, ParseUnary());
                else if (Eat('/')) node = new BinaryNode('/', node, ParseUnary());
                else return node;
            }
        }

        private Node ParseUnary()
        {
            if (Eat('+')) return new UnaryNode('+', ParseNested(ParseUnary));
            if (Eat('-')) return new UnaryNode('-', ParseNested(ParseUnary));
            return ParsePower();
        }

        private Node ParsePower()
        {
            var node = ParsePrimary();
            if (Eat('^')) node = new BinaryNode('^', node, ParseNested(ParseUnary));
            return node;
        }

        private Node ParsePrimary()
        {
            SkipWhitespace();
            if (Eat('('))
            {
                var nested = ParseNested(ParseAddition);
                if (!Eat(')')) Fail("Не найдена закрывающая скобка.");
                return nested;
            }

            if (_position < _source.Length && (char.IsDigit(_source[_position]) || _source[_position] == '.'))
                return ParseNumber();

            var name = ParseIdentifier();
            if (name.Length == 0) Fail("Ожидалось число, переменная или функция.");
            name = name.ToLowerInvariant();
            if (name == "pi") return new NumberNode(Math.PI);
            if (name == "e") return new NumberNode(Math.E);
            if (name is "x" or "t") return new VariableNode(name);

            if (!Eat('(')) Fail($"Неизвестное имя «{name}». Для функции укажите аргумент в скобках.");
            var supported = name is "sin" or "cos" or "tan" or "asin" or "acos" or "atan" or "sqrt" or "abs" or "exp" or "ln" or "log";
            if (!supported) Fail($"Функция «{name}» не поддерживается.");
            var argument = ParseNested(ParseAddition);
            if (!Eat(')')) Fail("Не найдена закрывающая скобка функции.");
            return new FunctionNode(name, argument);
        }

        private Node ParseNumber()
        {
            SkipWhitespace();
            var start = _position;
            var sawDigit = false;
            while (_position < _source.Length && char.IsDigit(_source[_position])) { sawDigit = true; _position++; }
            if (_position < _source.Length && _source[_position] == '.')
            {
                _position++;
                while (_position < _source.Length && char.IsDigit(_source[_position])) { sawDigit = true; _position++; }
            }
            if (_position < _source.Length && (_source[_position] == 'e' || _source[_position] == 'E'))
            {
                var exponentPosition = _position++;
                if (_position < _source.Length && (_source[_position] == '+' || _source[_position] == '-')) _position++;
                var exponentStart = _position;
                while (_position < _source.Length && char.IsDigit(_source[_position])) _position++;
                if (_position == exponentStart) _position = exponentPosition;
            }
            var token = _source[start.._position];
            if (!sawDigit) Fail($"Некорректное число «{token}».");
            if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
                Fail($"Некорректное число «{token}».");
            return new NumberNode(value);
        }

        private string ParseIdentifier()
        {
            SkipWhitespace();
            var start = _position;
            while (_position < _source.Length && char.IsLetter(_source[_position])) _position++;
            return _source[start.._position];
        }

        private bool Eat(char expected)
        {
            SkipWhitespace();
            if (_position >= _source.Length || _source[_position] != expected) return false;
            _position++;
            return true;
        }

        private void SkipWhitespace()
        {
            while (_position < _source.Length && char.IsWhiteSpace(_source[_position])) _position++;
        }

        private Node ParseNested(Func<Node> parse)
        {
            if (_nestingDepth >= MaxNestingDepth)
                Fail($"В выражении превышена допустимая глубина вложенности ({MaxNestingDepth}).");
            _nestingDepth++;
            try { return parse(); }
            finally { _nestingDepth--; }
        }

        private void Fail(string message) => throw new ExpressionException($"{message} Позиция: {_position + 1}.");
    }
}

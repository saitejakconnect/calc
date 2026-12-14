namespace Calculator;

public partial class Form1 : Form
{
    private readonly Label _expression = new();
    private readonly Label _display = new();

    private decimal _accumulator;
    private string _pendingOp = "";
    private bool _startNewNumber = true;
    private bool _error;

    public Form1()
    {
        InitializeComponent();
        BuildUi();
        KeyPreview = true;
        KeyPress += OnKeyPress;
        KeyDown += OnKeyDown;
    }

    private void BuildUi()
    {
        _expression.Dock = DockStyle.Top;
        _expression.Height = 28;
        _expression.TextAlign = ContentAlignment.BottomRight;
        _expression.ForeColor = Color.Gray;
        _expression.Font = new Font("Segoe UI", 10f);
        _expression.Padding = new Padding(0, 0, 8, 0);

        _display.Dock = DockStyle.Top;
        _display.Height = 64;
        _display.Text = "0";
        _display.TextAlign = ContentAlignment.MiddleRight;
        _display.Font = new Font("Segoe UI", 26f);
        _display.Padding = new Padding(0, 0, 8, 0);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 5,
            Padding = new Padding(4)
        };
        for (int c = 0; c < 4; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        for (int r = 0; r < 5; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, 20));

        string[,] keys =
        {
            { "C", "⌫", "±", "÷" },
            { "7", "8", "9", "×" },
            { "4", "5", "6", "−" },
            { "1", "2", "3", "+" },
            { "0", ".", "%", "=" },
        };
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 4; c++)
            {
                string k = keys[r, c];
                var b = new Button
                {
                    Text = k,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(3),
                    Font = new Font("Segoe UI", 14f),
                    FlatStyle = FlatStyle.Flat,
                    TabStop = false,
                    BackColor = char.IsDigit(k[0]) || k == "." ? Color.White
                              : k == "=" ? Color.FromArgb(0, 120, 215) : Color.FromArgb(235, 235, 235),
                    ForeColor = k == "=" ? Color.White : Color.Black
                };
                b.FlatAppearance.BorderColor = Color.Silver;
                b.Click += (_, _) => Press(k);
                grid.Controls.Add(b, c, r);
            }

        Controls.Add(grid);
        Controls.Add(_display);
        Controls.Add(_expression);
    }

    private void Press(string key)
    {
        if (_error && key != "C") return;

        if (key.Length == 1 && char.IsDigit(key[0])) AppendDigit(key);
        else switch (key)
        {
            case ".": AppendDot(); break;
            case "C": Clear(); break;
            case "⌫": Backspace(); break;
            case "±": Negate(); break;
            case "%": Percent(); break;
            case "+": case "−": case "×": case "÷": Operator(key); break;
            case "=": Evaluate(); break;
        }
    }

    private decimal Current => decimal.Parse(_display.Text, System.Globalization.CultureInfo.InvariantCulture);

    private void Show(decimal v) =>
        _display.Text = v.ToString("0.###############", System.Globalization.CultureInfo.InvariantCulture);

    private void AppendDigit(string d)
    {
        if (_startNewNumber || _display.Text == "0") _display.Text = d;
        else if (_display.Text.Length < 16) _display.Text += d;
        _startNewNumber = false;
    }

    private void AppendDot()
    {
        if (_startNewNumber) { _display.Text = "0."; _startNewNumber = false; }
        else if (!_display.Text.Contains('.')) _display.Text += ".";
    }

    private void Backspace()
    {
        if (_startNewNumber) return;
        string t = _display.Text[..^1];
        if (t == "" || t == "-") t = "0";
        _display.Text = t;
    }

    private void Negate()
    {
        if (_display.Text == "0") return;
        _display.Text = _display.Text.StartsWith('-') ? _display.Text[1..] : "-" + _display.Text;
    }

    private void Percent()
    {
        // Percentage of the accumulated value (e.g. 200 + 10% => 200 + 20)
        decimal v = Current;
        Show(_pendingOp == "" ? v / 100 : _accumulator * v / 100);
        _startNewNumber = true;
    }

    private void Operator(string op)
    {
        if (_pendingOp != "" && !_startNewNumber)
        {
            if (!Compute()) return;
        }
        else _accumulator = Current;

        _pendingOp = op;
        _startNewNumber = true;
        _expression.Text = $"{Format(_accumulator)} {op}";
    }

    private void Evaluate()
    {
        if (_pendingOp == "") return;
        string left = Format(_accumulator), op = _pendingOp, right = _display.Text;
        if (!Compute()) return;
        _expression.Text = $"{left} {op} {right} =";
        _pendingOp = "";
        _startNewNumber = true;
    }

    // Applies pending operation to the display value; result goes to accumulator and display.
    private bool Compute()
    {
        decimal b = Current;
        try
        {
            _accumulator = _pendingOp switch
            {
                "+" => _accumulator + b,
                "−" => _accumulator - b,
                "×" => _accumulator * b,
                "÷" => b == 0 ? throw new DivideByZeroException() : _accumulator / b,
                _ => b
            };
        }
        catch (DivideByZeroException)
        {
            SetError("Cannot divide by zero");
            return false;
        }
        catch (OverflowException)
        {
            SetError("Overflow");
            return false;
        }
        Show(_accumulator);
        return true;
    }

    private static string Format(decimal v) =>
        v.ToString("0.###############", System.Globalization.CultureInfo.InvariantCulture);

    private void SetError(string msg)
    {
        _error = true;
        _display.Font = new Font("Segoe UI", 14f);
        _display.Text = msg;
        _expression.Text = "";
        _pendingOp = "";
        _accumulator = 0;
    }

    private void Clear()
    {
        _error = false;
        _display.Font = new Font("Segoe UI", 26f);
        _display.Text = "0";
        _expression.Text = "";
        _accumulator = 0;
        _pendingOp = "";
        _startNewNumber = true;
    }

    private void OnKeyPress(object? sender, KeyPressEventArgs e)
    {
        string? k = e.KeyChar switch
        {
            >= '0' and <= '9' => e.KeyChar.ToString(),
            '.' or ',' => ".",
            '+' => "+",
            '-' => "−",
            '*' => "×",
            '/' => "÷",
            '%' => "%",
            '=' or '\r' => "=",
            '\b' => "⌫",
            _ => null
        };
        if (k != null) { Press(k); e.Handled = true; }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { Press("C"); e.Handled = true; }
    }
}


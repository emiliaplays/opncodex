using System.Windows.Automation;
namespace OpnCodex;

public partial class Main
{
    internal record FieldTarget(string Label, int X, int Y, string Key, bool Focused, int Width, int Height);
    static List<FieldTarget> EditableFields(nint hwnd)
    {
        if (!GetWindowRect(hwnd, out var b))
            throw new IOException("Window unavailable.");
        var scale = Math.Min(1, 1280d / Math.Max(b.W, b.H));
        var root = AutomationElement.FromHandle(hwnd);
        var candidates = root.FindAll(TreeScope.Descendants, new OrCondition(
          new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit),
          new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document)));
        List<FieldTarget> result = [];
        foreach (AutomationElement c in candidates)
        {
            if (result.Count >= 36)
                break;
            try
            {
                var a = c.Current;
                if (!a.IsEnabled || a.IsPassword || a.IsOffscreen || !a.IsKeyboardFocusable)
                    continue;
                if (c.TryGetCurrentPattern(ValuePattern.Pattern, out var value) && ((ValuePattern)value).Current.IsReadOnly)
                    continue;
                if (a.ControlType == ControlType.Document && !c.TryGetCurrentPattern(TextPattern.Pattern, out _))
                    continue;
                var r = a.BoundingRectangle;
                if (r.IsEmpty || r.Width < 6 || r.Height < 6)
                    continue;
                int x = (int)((r.X + r.Width / 2 - b.x) * scale), y = (int)((r.Y + r.Height / 2 - b.y) * scale);
                if (x < 1 || y < 1 || x >= b.W * scale || y >= b.H * scale)
                    continue;
                string name = a.ControlType == ControlType.Document ? "Document" : "Edit";
                if (!string.IsNullOrWhiteSpace(a.Name))
                    name += " · " + Shorten(a.Name.ReplaceLineEndings(" "), 85);
                result.Add(new(name, x, y, string.Join(".", c.GetRuntimeId()), a.HasKeyboardFocus, (int)(r.Width * scale), (int)(r.Height * scale)));
            }
            catch (ElementNotAvailableException) { }
        }
        return result;
    }
    async Task<List<FieldTarget>> Fields(CancellationToken ct)
    {
        var h = target;
        var b = Validate();
        var result = await Task.Run(() => EditableFields(h), ct).WaitAsync(TimeSpan.FromSeconds(8), ct);
        if (h != target || !b.Equals(Validate()))
            throw new OperationCanceledException("Target changed during inspection.");
        return result.Where(f => f.Y >= MaskTop).ToList();
    }
    List<FieldTarget> knownFields = [];
    static string FieldLabels(List<FieldTarget> fields) => string.Join("\n", fields.Select((f, i) => $"field {i + 1}: {f.Label} at ({f.X},{f.Y}){(f.Focused ? " · focused" : "")}"));
    async Task CheckSelectedField(FieldTarget chosen, CancellationToken ct, bool focus)
    {
        var match = (await Fields(ct)).SingleOrDefault(f => f.Key == chosen.Key);
        if (match == null || (focus && !match.Focused) || Math.Abs(match.X - chosen.X) > 3 || Math.Abs(match.Y - chosen.Y) > 3)
            throw new OperationCanceledException("Field changed or focus lost. Inspect the window again.");
    }
    async Task<string> FillField(JsonObject args, CancellationToken ct)
    {
        if (!Enabled("uia") || !int.TryParse(args["field"]?.ToString(), out var number) || number < 1 || number > knownFields.Count)
            throw new IOException("Inspect fields with window_controls first.");
        var field = knownFields[number - 1];
        var text = args["text"]?.ToString() ?? "";
        if (text.Length is 0 or > 500 || text.Any(char.IsControl))
            throw new IOException("Single line of text required.");
        await CheckSelectedField(field, ct, false);
        await WindowTask("window_click", new()
        {
            ["x"] = field.X,
            ["y"] = field.Y
        }, ct, field);
        await CheckSelectedField(field, ct, true);
        await WindowTask("window_type", new()
        {
            ["text"] = text
        }, ct, field);
        knownFields.Clear();
        return "Typed in selected field. Check the updated image.";
    }
}

internal sealed class ExerciseForm : Form
{
    private readonly TextBox output = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical
    };
    private readonly FlowLayoutPanel commands = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        Padding = new Padding(8)
    };
    private bool running;

    public ExerciseForm(string title)
    {
        Text = title;
        ClientSize = new Size(760, 440);
        MinimumSize = new Size(520, 320);
        Controls.Add(output);
        Controls.Add(commands);
        FormClosing += (_, args) => args.Cancel = running;
    }

    public void AddExercise(string title, Action<Action<string>> exercise)
    {
        var button = new Button { Text = title, AutoSize = true };
        button.Click += async (_, _) =>
        {
            output.Clear();
            running = true;
            commands.Enabled = false;
            try
            {
                await Task.Run(() => exercise(line =>
                    Invoke(() => output.AppendText(line + Environment.NewLine))));
            }
            catch (Exception exception)
            {
                output.AppendText(exception.GetBaseException().Message + Environment.NewLine);
            }
            finally
            {
                running = false;
                commands.Enabled = true;
            }
        };
        commands.Controls.Add(button);
    }
}

using System.Runtime.InteropServices;

[DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
[DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extra);
[DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
const uint LEFTDOWN = 0x02, LEFTUP = 0x04;
const int VK_ESCAPE = 0x1B;

bool stopped = false;
var steps = new List<Step>();

// ---------- 1. Build the list of steps ----------
Console.WriteLine("=== Auto Clicker ===");
Console.WriteLine("Add steps in the order you want them to run.");
Console.WriteLine("For any position, type X,Y (e.g. 500,300), or just press Enter");
Console.WriteLine("to grab your mouse position after a 3-second countdown.\n");

while (true)
{
    Console.Write($"Step {steps.Count + 1} - [C]lick, [D]rag, or [R]un: ");
    string choice = (Console.ReadLine() ?? "").Trim().ToUpper();

    if (choice == "R")
    {
        if (steps.Count > 0) break;
        Console.WriteLine("  Add at least one step first.");
        continue;
    }

    if (choice == "C")
    {
        POINT p = AskPoint("  Click position");
        double wait = AskSeconds("  Break after this click (seconds): ");
        steps.Add(new Step("Click", p.X, p.Y, 0, 0, wait));
    }
    else if (choice == "D")
    {
        POINT from = AskPoint("  Drag FROM");
        POINT to = AskPoint("  Drag TO");
        double wait = AskSeconds("  Break after this drag (seconds): ");
        steps.Add(new Step("Drag", from.X, from.Y, to.X, to.Y, wait));
    }
    else
    {
        Console.WriteLine("  Please type C, D, or R.");
    }
}

int repeats = AskInt("\nHow many times should the whole sequence run? (0 = until you press Esc): ");

// ---------- 2. Show the plan ----------
Console.WriteLine("\nYour sequence:");
for (int i = 0; i < steps.Count; i++)
{
    var s = steps[i];
    string action = s.Type == "Click"
        ? $"Click at ({s.X1}, {s.Y1})"
        : $"Drag from ({s.X1}, {s.Y1}) to ({s.X2}, {s.Y2})";
    Console.WriteLine($"  {i + 1}. {action}, then wait {s.WaitSeconds}s");
}

Console.WriteLine("\nPress Enter to start. You'll have 3 seconds to switch to the right window.");
Console.WriteLine("HOLD ESC AT ANY TIME TO STOP.");
Console.ReadLine();

for (int i = 3; i > 0 && !stopped; i--)
{
    Console.Write($"\rStarting in {i}... ");
    Wait(1);
}
Console.WriteLine();

// ---------- 3. Run it ----------
int run = 0;
while (!stopped && (repeats == 0 || run < repeats))
{
    run++;
    Console.WriteLine($"Run {run}{(repeats > 0 ? $" of {repeats}" : "")}");

    foreach (var s in steps)
    {
        if (EscPressed()) stopped = true;
        if (stopped) break;

        if (s.Type == "Click") Click(s.X1, s.Y1);
        else Drag(s.X1, s.Y1, s.X2, s.Y2);

        Wait(s.WaitSeconds);
    }
}

Console.WriteLine(stopped ? "\nStopped by Esc." : "\nDone!");

// ---------- Helper functions ----------
void Click(int x, int y)
{
    SetCursorPos(x, y);
    mouse_event(LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
    mouse_event(LEFTUP, 0, 0, 0, UIntPtr.Zero);
}

void Drag(int x1, int y1, int x2, int y2, int moveSteps = 30, int stepDelayMs = 10)
{
    SetCursorPos(x1, y1);
    mouse_event(LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
    Thread.Sleep(100); // let the app register the press

    for (int i = 1; i <= moveSteps; i++)
    {
        if (EscPressed()) { stopped = true; break; }
        int x = x1 + (x2 - x1) * i / moveSteps;
        int y = y1 + (y2 - y1) * i / moveSteps;
        SetCursorPos(x, y);
        Thread.Sleep(stepDelayMs);
    }

    Thread.Sleep(100);
    mouse_event(LEFTUP, 0, 0, 0, UIntPtr.Zero); // always let go, even if stopped
}

// Waits in small chunks so Esc still works during long breaks
void Wait(double seconds)
{
    var end = DateTime.Now.AddSeconds(seconds);
    while (DateTime.Now < end)
    {
        if (EscPressed()) { stopped = true; return; }
        Thread.Sleep(20);
    }
}

// Works even when the console window isn't focused
bool EscPressed() => (GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0;

POINT AskPoint(string label)
{
    while (true)
    {
        Console.Write($"{label} (X,Y or Enter to capture): ");
        string input = (Console.ReadLine() ?? "").Trim();

        if (input == "")
        {
            for (int i = 3; i > 0; i--)
            {
                Console.Write($"\r    Move your mouse there... {i} ");
                Thread.Sleep(1000);
            }
            GetCursorPos(out POINT p);
            Console.WriteLine($"\r    Captured ({p.X}, {p.Y})            ");
            return p;
        }

        var parts = input.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
            return new POINT { X = x, Y = y };

        Console.WriteLine("    Couldn't read that. Example: 500,300");
    }
}

double AskSeconds(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (double.TryParse(Console.ReadLine(), out double s) && s >= 0) return s;
        Console.WriteLine("    Please enter a number like 1 or 0.5");
    }
}

int AskInt(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out int n) && n >= 0) return n;
        Console.WriteLine("    Please enter a whole number like 1, 5, or 0");
    }
}

struct POINT { public int X; public int Y; }
record Step(string Type, int X1, int Y1, int X2, int Y2, double WaitSeconds);
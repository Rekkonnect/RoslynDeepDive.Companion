using System;
using System.Diagnostics.CodeAnalysis;

namespace RoslynDeepDive.Companion.Shared;

/// <summary>
/// Small console vocabulary shared by the lesson labs. It keeps output
/// consistent without hiding the code the lesson is about.
/// </summary>
public static class LessonConsole
{
    public static void Header(string title)
    {
        Console.WriteLine(new string('=', 72));
        Console.WriteLine(title);
        Console.WriteLine(new string('=', 72));
    }

    public static void Section(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"-- {title} --");
    }

    public static void Line(string text = "")
    {
        Console.WriteLine(text);
    }

    public static void Bullet(string text)
    {
        Console.WriteLine($"  - {text}");
    }

    public static void Code([StringSyntax("C#")] string code)
    {
        Console.WriteLine();
        foreach (var line in code.Replace("\r\n", "\n").Split('\n'))
        {
            Console.WriteLine($"  | {line}");
        }

        Console.WriteLine();
    }

    public static void Result(string label, object? value)
    {
        Console.WriteLine($"  {label}: {value ?? "none"}");
    }

    public static void Note(string text)
    {
        Console.WriteLine($"  note: {text}");
    }
}

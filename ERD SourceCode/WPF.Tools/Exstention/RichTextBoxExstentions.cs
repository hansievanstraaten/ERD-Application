using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WPF.Tools.Exstention
{
    public static class RichTextBoxExstentions
    {
        private static readonly HashSet<string> CSharpKeywords = new(StringComparer.OrdinalIgnoreCase)
        {
            "abstract", "as", "base", "bool", "break", "byte",
            "case", "catch", "char", "checked", "class", "const",
            "continue", "decimal", "default", "delegate", "do",
            "double", "else", "enum", "event", "explicit",
            "extern", "false", "finally", "fixed", "float",
            "for", "foreach", "goto", "if", "implicit", "in",
            "int", "interface", "internal", "is", "lock", "long",
            "namespace", "new", "null", "object", "operator",
            "out", "override", "params", "partial", "private", "protected",
            "public", "readonly", "ref", "return", "sbyte",
            "sealed", "short", "sizeof", "stackalloc", "static",
            "string", "struct", "switch", "this", "throw", "true",
            "try", "typeof", "uint", "ulong", "unchecked",
            "unsafe", "ushort", "using", "virtual", "void",
            "volatile", "while", "var", "async", "await",
            "yield", "get", "set", "init", "record", "with"
        };

        public static string Text(this RichTextBox textBox)
        {
            return new TextRange(textBox.Document.ContentStart, textBox.Document.ContentEnd).Text;
        }

        public static void Text(this RichTextBox textBox, string value)
        {
            textBox.Document.Blocks.Clear();

            Paragraph paragraph = new Paragraph();

            //Regex regex = new Regex(@"(\[\[|\]\]|\{\{|\}\})");
            Regex regex = new Regex(@"(\[\[|\]\]|\{\{|\}\}|//.*?$|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'|\b\d+(?:\.\d+)?\b|\b[A-Za-z_]\w*\b)", RegexOptions.Multiline);

            foreach (string part in regex.Split(value))
            {
                Run run = new Run(part);

                if (part is "[[" or "]]")
                    run.Foreground = Brushes.Red;
                else if (part is "{{" or "}}")
                    run.Foreground = Brushes.Blue;
                else if (part.StartsWith("//"))
                    run.Foreground = Brushes.Green;
                else if (part.StartsWith("\"") || part.StartsWith("'"))
                    run.Foreground = Brushes.SaddleBrown;
                else if (double.TryParse(part, out _))
                    run.Foreground = Brushes.DarkCyan;
                else if (CSharpKeywords.Contains(part))
                    run.Foreground = Brushes.Blue;

                paragraph.Inlines.Add(run);
            }

            textBox.Document.Blocks.Add(paragraph);
        }
    }
}

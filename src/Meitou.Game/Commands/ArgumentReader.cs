using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Meitou.Game.Commands;

public sealed class ArgumentReader
{
    private const char SyntaxEscape = '\\';

    private const char SyntaxDoubleQuote = '"';

    private const char SyntaxSingleQuote = '\'';

    private readonly string _str;

    private int _cursor;

    public string String => _str;

    public int Cursor => _cursor;

    public int RemainingLength => _str.Length - _cursor;

    public int Length => _str.Length;

    public string Reading => _str[.._cursor];

    public string Remaining => _str[_cursor..];

    public ArgumentReader(string str)
    {
        _str = str;
    }

    public ArgumentReader(ArgumentReader other)
    {
        _str = other._str;

        _cursor = other._cursor;
    }

    public void SetCursor(int cursor) => _cursor = cursor;

    public bool CanRead(int length) => _cursor + length <= _str.Length;

    public bool CanRead() => CanRead(1);

    public char Peek(int offset) => _str[_cursor + offset];

    public char Peek() => Peek(0);

    public char Read() => _str[_cursor++];

    public void Skip() => _cursor++;

    public void SkipWhitespace()
    {
        while (CanRead() && char.IsWhiteSpace(Peek()))
            Skip();
    }

    public T Read<T>() where T : INumber<T>
    {
        var start = _cursor;

        while (CanRead() && IsAllowedNumber(Peek()))
            Skip();

        var num = _str[start.._cursor];

        if (num.Length == 0)
            throw Syntax($"Expected {typeof(T).Name}");

        if (T.TryParse(num, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var result))
            return result;

        _cursor = start;

        throw Syntax($"Invalid {typeof(T).Name} '{num}'");
    }

    public int ReadInt() => Read<int>();

    public long ReadLong() => Read<long>();

    public double ReadDouble() => Read<double>();

    public float ReadFloat() => Read<float>();

    public string ReadUnquotedString()
    {
        int start = _cursor;

        while (CanRead() && IsAllowedInUnquotedString(Peek()))
            Skip();

        return _str[start.._cursor];
    }

    public string ReadQuotedString()
    {
        if (!CanRead())
            return "";

        char next = Peek();

        if (!IsQuotedStringStart(next))
            throw Syntax("Expected start of quoted string");

        Skip();

        return ReadStringUntil(next);
    }

    public string ReadStringUntil(char terminator)
    {
        var result = new System.Text.StringBuilder();
        bool escaped = false;

        while (CanRead())
        {
            char c = Read();

            if (escaped)
            {
                if (c == terminator || c == SyntaxEscape)
                {
                    result.Append(c);
                    escaped = false;
                }
                else
                {
                    SetCursor(Cursor - 1);
                    throw Syntax($"Invalid escape sequence '{c}'");
                }
            }
            else if (c == SyntaxEscape)
            {
                escaped = true;
            }
            else if (c == terminator)
            {
                return result.ToString();
            }
            else
            {
                result.Append(c);
            }
        }

        throw Syntax("Expected end of quoted string");
    }

    public string ReadString()
    {
        if (!CanRead())
            return "";

        char next = Peek();

        if (IsQuotedStringStart(next))
        {
            Skip();
            return ReadStringUntil(next);
        }

        return ReadUnquotedString();
    }

    public bool ReadBool()
    {
        int start = _cursor;
        string value = ReadString();

        if (value.Length == 0)
            throw Syntax("Expected bool");

        if (value == "true")
            return true;

        if (value == "false")
            return false;

        _cursor = start;
        throw Syntax($"Invalid bool '{value}'");
    }

    public void Expect(char c)
    {
        if (!CanRead() || Peek() != c)
            throw Syntax($"Expected '{c}'");

        Skip();
    }

    public static bool IsAllowedNumber(char c) => c >= '0' && c <= '9' || c == '.' || c == '-';

    public static bool IsQuotedStringStart(char c) => c == SyntaxDoubleQuote || c == SyntaxSingleQuote;

    public static bool IsAllowedInUnquotedString(char c)
    {
        return c >= '0' && c <= '9'
            || c >= 'A' && c <= 'Z'
            || c >= 'a' && c <= 'z'
            || c == '_'
            || c == '-'
            || c == '.'
            || c == '+';
    }

    private CommandSyntaxException Syntax(string msg) => new(msg, _str, _cursor);
}

public sealed class CommandSyntaxException(string msg, string input, int cursor) : Exception(msg)
{
    public string Input { get; } = input;

    public int Cursor { get; } = cursor;
}

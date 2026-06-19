// Лабораторная №10, ЗАДАНИЕ 0.
// Модуль ввода-вывода.
using System;
using System.Collections.Generic;
using System.IO;

namespace CompilerApp3.IO;

// Управляет чтением исходного файла, текущей позицией и выводом ошибок.
public static class InputOutput
{
    private const byte MaxErrorsPerLine = 9;
    public const char EofCh = '\0';

    public static char Ch { get; private set; }
    public static TextPosition PositionNow
    {
        get;
        private set;
    } = new(0, 0);
    public static bool IsEof => _ended || Ch == EofCh;

    private static string _line = string.Empty;
    private static byte _lastInLine;
    private static StreamReader? _file;
    private static uint _errorCount;
    private static bool _ended;
    private static bool _tooManyErrorsReported;
    private static List<CompilerError> _errors = [];

    // Открывает исходный файл и подготавливает состояние чтения с первой строки.
    public static void Init(string path)
    {
        _file?.Dispose();
        _file = new StreamReader(path);
        _line = string.Empty;
        _errors = [];
        _errorCount = 0;
        _ended = false;
        _tooManyErrorsReported = false;
        PositionNow = new TextPosition(1, 0);

        if (_file.EndOfStream)
        {
            FinishCompilation();
            return;
        }

        ReadNewLine();
        Ch = _line.Length > 0 ? _line[0] : ' ';
    }

    // Переходит к следующему символу, печатая завершенную строку и ее ошибки.
    public static void NextCh()
    {
        if (IsEof || _file is null)
        {
            return;
        }

        if (PositionNow.CharNumber == _lastInLine)
        {
            ListThisLine();
            if (_errors.Count > 0)
            {
                ListErrors();
            }

            if (_file.EndOfStream)
            {
                FinishCompilation();
                return;
            }

            ReadNewLine();
            PositionNow = PositionNow.With(
                lineNumber: PositionNow.LineNumber + 1,
                charNumber: 0);
            _tooManyErrorsReported = false;
            Ch = _line.Length > 0 ? _line[0] : ' ';
            return;
        }

        PositionNow = PositionNow.With(
            charNumber: (byte)(PositionNow.CharNumber + 1));
        Ch = _line[PositionNow.CharNumber];
    }

    // Регистрирует ошибку в указанной позиции или печатает ее после конца файла.
    public static void Error(
        ushort errorCode,
        TextPosition position)
    {
        if (_ended)
        {
            ++_errorCount;
            Console.WriteLine(
                $"**{_errorCount:00}** error {errorCode} — "
                + ErrorTable.GetMessage(errorCode));
            return;
        }

        if (_errors.Count < MaxErrorsPerLine)
        {
            _errors.Add(new CompilerError(position, errorCode));
        }
        else if (!_tooManyErrorsReported)
        {
            _tooManyErrorsReported = true;
            _errors.Add(new CompilerError(position, 255));
        }
    }

    public static bool IsLastCharOnLine =>
        !IsEof && PositionNow.CharNumber == _lastInLine;

    // Пытается посмотреть следующий символ в пределах текущей строки.
    public static bool TryPeekSameLine(out char nextChar)
    {
        nextChar = EofCh;
        if (IsEof)
        {
            return false;
        }

        int nextIndex = PositionNow.CharNumber + 1;
        if (nextIndex >= _line.Length)
        {
            return false;
        }

        nextChar = _line[nextIndex];
        return true;
    }

    // Считывает новую строку и сбрасывает список ошибок для нее.
    private static void ReadNewLine()
    {
        _line = _file!.ReadLine() ?? string.Empty;
        _errors = [];
        _lastInLine = _line.Length == 0
            ? (byte)0
            : (byte)(_line.Length - 1);
    }

    // Выводит текущую строку исходного текста с номером.
    private static void ListThisLine()
    {
        Console.WriteLine(
            $"{PositionNow.LineNumber,4} {_line}");
    }

    // Печатает накопленные ошибки текущей строки с маркерами позиции.
    private static void ListErrors()
    {
        int prefixLength =
            ($"{PositionNow.LineNumber,4} ").Length;
        foreach (CompilerError item in _errors)
        {
            ++_errorCount;
            string marker = _errorCount < 10
                ? $"**0{_errorCount}**"
                : $"**{_errorCount}**";

            while (marker.Length - 1
                   < prefixLength
                   + item.ErrorPosition.CharNumber)
            {
                marker += " ";
            }

            marker += $"^ error {item.ErrorCode} — "
                + ErrorTable.GetMessage(item.ErrorCode);
            Console.WriteLine(marker);
        }
    }

    // Завершает чтение файла и печатает итоговое количество ошибок.
    private static void FinishCompilation()
    {
        if (_ended)
        {
            return;
        }

        _ended = true;
        Ch = EofCh;
        Console.WriteLine(
            $"Compilation finished: {_errorCount} error(s)!");
    }
}

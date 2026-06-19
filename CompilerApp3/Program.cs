// Точка входа: режимы io/lex/syntax/semantic.
// Аргументы: --stop-at и --lex-out.
using System;
using System.Collections.Generic;
using System.IO;
using CompilerApp3.IO;
using CompilerApp3.Lexer;
using CompilerApp3.Semantic;
using CompilerApp3.Syntax;
using CompilerApp3.Syntax.Ast;

if (args.Length == 0)
{
    Console.WriteLine(
        "Использование: CompilerApp3 "
        + "<путь_к_"
        + "исходному_файлу> "
        + "[--stop-at io|lex|syntax|semantic] "
        + "[--lex-out file2.txt]");
    return 1;
}

string sourcePath = args[0];
if (!File.Exists(sourcePath))
{
    Console.WriteLine(
        $"Файл не найден: {sourcePath}");
    return 1;
}

string stopAt = GetOption(args, "--stop-at") ?? "semantic";
string? lexOut = GetOption(args, "--lex-out");
if (lexOut is not null && string.IsNullOrWhiteSpace(lexOut))
{
    Console.WriteLine(
        "Параметр --lex-out "
        + "должен содержать путь "
        + "к выходному файлу.");
    return 1;
}

try
{
    InputOutput.Init(sourcePath);
    if (stopAt == "io")
    {
        RunIoOnly();
        return 0;
    }

    LexicalAnalyzer lexer = new();
    if (stopAt == "lex" || lexOut is not null)
    {
        List<byte> codes = RunLex(lexer);
        if (lexOut is not null)
        {
            File.WriteAllText(lexOut, string.Join(' ', codes));
        }

        if (stopAt == "lex")
        {
            return 0;
        }

        InputOutput.Init(sourcePath);
        lexer = new LexicalAnalyzer();
    }

    Parser parser = new(lexer);
    ProgramNode program = parser.ParseProgram();
    if (stopAt == "syntax")
    {
        DrainInput();
        return 0;
    }

    SemanticAnalyzer semanticAnalyzer = new();
    semanticAnalyzer.Analyze(program);
    DrainInput();
}
catch (IOException ex)
{
    Console.WriteLine(
        $"Ошибка чтения файла: {ex.Message}");
    return 1;
}

return 0;

// Дочитывает входной файл, чтобы вывести все строки и накопленные ошибки.
static void DrainInput()
{
    while (!InputOutput.IsEof)
    {
        InputOutput.NextCh();
    }
}

// Запускает только проверку допустимых символов исходного текста.
static void RunIoOnly()
{
    while (!InputOutput.IsEof)
    {
        char ch = InputOutput.Ch;
        if (ch != ' '
            && ch != InputOutput.EofCh
            && !IsAllowedSourceChar(ch))
        {
            InputOutput.Error(6, InputOutput.PositionNow);
        }

        InputOutput.NextCh();
    }
}

// Запускает лексический анализ и возвращает числовые коды найденных токенов.
static List<byte> RunLex(LexicalAnalyzer lexer)
{
    List<byte> codes = [];
    while (true)
    {
        Token token = lexer.NextToken();
        if (token.Kind == TokenKind.Eof)
        {
            break;
        }

        codes.Add((byte)token.Kind);
    }

    return codes;
}

// Проверяет, разрешен ли символ в исходной программе для IO-режима.
static bool IsAllowedSourceChar(char ch)
{
    return char.IsLetterOrDigit(ch)
           || ch is ' ' or '+'
           or '-' or '*' or '/'
           or '=' or '<' or '>'
           or ':' or ';' or '.'
           or ',' or '(' or ')'
           or '[' or ']' or '\''
           or '#' or '$' or '@'
           or '{' or '}';
}

// Ищет значение указанной опции командной строки.
static string? GetOption(string[] args, string option)
{
    for (int i = 1; i < args.Length; i++)
    {
        if (!args[i].Equals(
                option,
                StringComparison.OrdinalIgnoreCase))
        {
            continue;
        }

        if (i + 1 >= args.Length)
        {
            return string.Empty;
        }

        return args[i + 1];
    }

    return null;
}

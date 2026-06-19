using System;
using System.Globalization;
using System.Text;
using CompilerApp3.IO;

namespace CompilerApp3.Lexer;

// Преобразует поток символов исходной программы в последовательность токенов.
public sealed class LexicalAnalyzer
{
    private readonly Keywords _keywords = new();

    // Считывает следующий токен, пропуская пробелы и комментарии.
    public Token NextToken()
    {
        SkipWhitespaceAndComments();
        TextPosition start = InputOutput.PositionNow;

        if (InputOutput.IsEof)
        {
            return new Token(
                TokenKind.Eof,
                string.Empty,
                0,
                0,
                start);
        }

        char ch = InputOutput.Ch;
        if (char.IsLetter(ch) || ch == '_')
        {
            return ReadIdentifierOrKeyword(start);
        }

        if (char.IsDigit(ch))
        {
            return ReadNumber(start);
        }

        if (ch == '\'')
        {
            return ReadString(start);
        }

        return ReadPunctuation(start);
    }

    // Пропускает пробельные символы и поддерживаемые виды комментариев Pascal.
    private static void SkipWhitespaceAndComments()
    {
        while (!InputOutput.IsEof)
        {
            if (char.IsWhiteSpace(InputOutput.Ch))
            {
                InputOutput.NextCh();
                continue;
            }

            if (InputOutput.Ch == '{')
            {
                SkipBraceComment();
                continue;
            }

            if (InputOutput.Ch == '(')
            {
                if (InputOutput.TryPeekSameLine(out char next)
                    && next == '*')
                {
                    InputOutput.NextCh();
                    SkipParenComment();
                    continue;
                }
            }

            bool hasSlashNext =
                InputOutput.TryPeekSameLine(out char slashNext);

            if (InputOutput.Ch == '/'
                && hasSlashNext
                && slashNext == '/')
            {
                InputOutput.NextCh();
                SkipLineComment();
                continue;
            }

            return;
        }
    }

    // Пропускает комментарий в фигурных скобках.
    private static void SkipBraceComment()
    {
        InputOutput.NextCh();
        while (!InputOutput.IsEof && InputOutput.Ch != '}')
        {
            InputOutput.NextCh();
        }

        if (!InputOutput.IsEof)
        {
            InputOutput.NextCh();
        }
    }

    // Пропускает комментарий вида (* ... *).
    private static void SkipParenComment()
    {
        InputOutput.NextCh();
        while (!InputOutput.IsEof)
        {
            if (InputOutput.Ch == '*')
            {
                InputOutput.NextCh();
                if (!InputOutput.IsEof && InputOutput.Ch == ')')
                {
                    InputOutput.NextCh();
                    return;
                }

                continue;
            }

            InputOutput.NextCh();
        }
    }

    // Пропускает однострочный комментарий до конца текущей строки.
    private static void SkipLineComment()
    {
        InputOutput.NextCh();
        while (!InputOutput.IsEof
               && !InputOutput.IsLastCharOnLine)
        {
            InputOutput.NextCh();
        }

        if (!InputOutput.IsEof && InputOutput.IsLastCharOnLine)
        {
            InputOutput.NextCh();
        }
    }

    // Считывает идентификатор и при совпадении возвращает ключевое слово.
    private Token ReadIdentifierOrKeyword(TextPosition start)
    {
        StringBuilder sb = new();
        while (!InputOutput.IsEof
               && (char.IsLetterOrDigit(InputOutput.Ch)
                   || InputOutput.Ch == '_'))
        {
            sb.Append(InputOutput.Ch);
            if (InputOutput.IsLastCharOnLine)
            {
                InputOutput.NextCh();
                break;
            }

            InputOutput.NextCh();
        }

        string lexeme = sb.ToString();
        if (_keywords.TryGetKeyword(lexeme, out TokenKind kind))
        {
            return new Token(kind, lexeme, 0, 0, start);
        }

        return new Token(TokenKind.Ident, lexeme, 0, 0, start);
    }

    // Считывает целую или вещественную числовую константу.
    private static Token ReadNumber(TextPosition start)
    {
        StringBuilder sb = new();
        while (!InputOutput.IsEof
               && char.IsDigit(InputOutput.Ch))
        {
            sb.Append(InputOutput.Ch);
            InputOutput.NextCh();
        }

        bool isReal = false;
        if (!InputOutput.IsEof && InputOutput.Ch == '.'
            && InputOutput.TryPeekSameLine(out char afterDot)
            && afterDot != '.' && char.IsDigit(afterDot))
        {
            InputOutput.NextCh();
            isReal = true;
            sb.Append('.');
            while (!InputOutput.IsEof
                   && char.IsDigit(InputOutput.Ch))
            {
                sb.Append(InputOutput.Ch);
                InputOutput.NextCh();
            }
        }

        if (!InputOutput.IsEof
            && (InputOutput.Ch == 'e' || InputOutput.Ch == 'E')
            && InputOutput.TryPeekSameLine(out char afterE)
            && (char.IsDigit(afterE)
                || afterE == '+'
                || afterE == '-'))
        {
            isReal = true;
            sb.Append(InputOutput.Ch);
            InputOutput.NextCh();
            if (!InputOutput.IsEof
                && (InputOutput.Ch == '+'
                    || InputOutput.Ch == '-'))
            {
                sb.Append(InputOutput.Ch);
                InputOutput.NextCh();
            }

            if (InputOutput.IsEof
                || !char.IsDigit(InputOutput.Ch))
            {
                InputOutput.Error(201, start);
            }

            while (!InputOutput.IsEof
                   && char.IsDigit(InputOutput.Ch))
            {
                sb.Append(InputOutput.Ch);
                InputOutput.NextCh();
            }
        }

        if (isReal)
        {
            string realText = sb.ToString();
            if (!double.TryParse(
                    realText,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double value))
            {
                InputOutput.Error(201, start);
                value = 0;
            }

            return new Token(
                TokenKind.RealConst,
                realText,
                0,
                value,
                start);
        }

        return BuildIntegerToken(sb.ToString(), start);
    }

    // Создает токен целой константы и сообщает об ошибке переполнения.
    private static Token BuildIntegerToken(
        string text,
        TextPosition start)
    {
        if (!int.TryParse(
                text,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int value))
        {
            InputOutput.Error(203, start);
            value = 0;
        }

        return new Token(
            TokenKind.IntConst,
            text,
            value,
            value,
            start);
    }

    // Считывает символьную строковую константу в одинарных кавычках.
    private static Token ReadString(TextPosition start)
    {
        StringBuilder sb = new();
        sb.Append('\'');
        InputOutput.NextCh();

        while (!InputOutput.IsEof)
        {
            if (InputOutput.Ch == '\'')
            {
                sb.Append('\'');
                InputOutput.NextCh();
                return new Token(
                    TokenKind.CharConst,
                    sb.ToString(),
                    0,
                    0,
                    start);
            }

            sb.Append(InputOutput.Ch);
            InputOutput.NextCh();
        }

        InputOutput.Error(202, start);
        return new Token(
            TokenKind.CharConst,
            sb.ToString(),
            0,
            0,
            start);
    }

    // Распознает одиночные и составные знаки пунктуации.
    private static Token ReadPunctuation(TextPosition start)
    {
        char ch = InputOutput.Ch;
        InputOutput.NextCh();
        return ch switch
        {
            ';' => new Token(
                TokenKind.Semicolon,
                ";",
                0,
                0,
                start),
            ',' => new Token(TokenKind.Comma, ",", 0, 0, start),
            '+' => new Token(TokenKind.Plus, "+", 0, 0, start),
            '-' => new Token(TokenKind.Minus, "-", 0, 0, start),
            '*' => new Token(TokenKind.Star, "*", 0, 0, start),
            '/' => new Token(TokenKind.Slash, "/", 0, 0, start),
            '(' => new Token(
                TokenKind.LeftParen,
                "(",
                0,
                0,
                start),
            ')' => new Token(
                TokenKind.RightParen,
                ")",
                0,
                0,
                start),
            '=' => new Token(TokenKind.Equal, "=", 0, 0, start),
            ':' => ReadAfterColon(start),
            '<' => ReadAfterLess(start),
            '>' => ReadAfterGreater(start),
            '.' => ReadAfterDot(start),
            _ => UnknownToken(ch, start),
        };
    }

    // Разбирает ':' или оператор присваивания ':='.
    private static Token ReadAfterColon(TextPosition start)
    {
        if (!InputOutput.IsEof && InputOutput.Ch == '=')
        {
            InputOutput.NextCh();
            return new Token(
                TokenKind.Assign,
                ":=",
                0,
                0,
                start);
        }

        return new Token(TokenKind.Colon, ":", 0, 0, start);
    }

    // Разбирает '<', '<=' или '<>'.
    private static Token ReadAfterLess(TextPosition start)
    {
        if (!InputOutput.IsEof && InputOutput.Ch == '=')
        {
            InputOutput.NextCh();
            return new Token(
                TokenKind.LessEqual,
                "<=",
                0,
                0,
                start);
        }

        if (!InputOutput.IsEof && InputOutput.Ch == '>')
        {
            InputOutput.NextCh();
            return new Token(
                TokenKind.NotEqual,
                "<>",
                0,
                0,
                start);
        }

        return new Token(TokenKind.Less, "<", 0, 0, start);
    }

    // Разбирает '>' или '>='.
    private static Token ReadAfterGreater(TextPosition start)
    {
        if (!InputOutput.IsEof && InputOutput.Ch == '=')
        {
            InputOutput.NextCh();
            return new Token(
                TokenKind.GreaterEqual,
                ">=",
                0,
                0,
                start);
        }

        return new Token(TokenKind.Greater, ">", 0, 0, start);
    }

    // Разбирает точку или диапазон '..'.
    private static Token ReadAfterDot(TextPosition start)
    {
        if (!InputOutput.IsEof && InputOutput.Ch == '.')
        {
            InputOutput.NextCh();
            return new Token(
                TokenKind.DotDot,
                "..",
                0,
                0,
                start);
        }

        return new Token(TokenKind.Dot, ".", 0, 0, start);
    }

    // Создает токен неизвестного символа и регистрирует лексическую ошибку.
    private static Token UnknownToken(
        char ch,
        TextPosition start)
    {
        InputOutput.Error(6, start);
        return new Token(
            TokenKind.Unknown,
            ch.ToString(),
            0,
            0,
            start);
    }
}

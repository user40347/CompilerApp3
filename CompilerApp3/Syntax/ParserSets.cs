// Лабораторная №10.
// Задание 2, вариант 5.
// Parser recovery sets.
using System.Collections.Generic;
using CompilerApp3.Lexer;

namespace CompilerApp3.Syntax;

// Хранит наборы токенов, на которых парсер восстанавливается после ошибок.
public static class ParserSets
{
    public static readonly HashSet<TokenKind> BlockFollowers =
    [
        TokenKind.Semicolon,
        TokenKind.Dot,
        TokenKind.EndSy,
        TokenKind.Eof
    ];

    public static readonly HashSet<TokenKind> AssignRecovery =
    [
        TokenKind.Assign,
        TokenKind.Semicolon,
        TokenKind.EndSy,
        TokenKind.Eof
    ];
}

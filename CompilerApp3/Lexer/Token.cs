// Модель лексемы.
using CompilerApp3.IO;

namespace CompilerApp3.Lexer;

// Представляет один токен с лексемой, числовыми значениями и позицией.
public readonly record struct Token(
    TokenKind Kind,
    string Lexeme,
    int IntValue,
    double RealValue,
    TextPosition Position);

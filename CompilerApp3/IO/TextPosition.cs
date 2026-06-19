// Лабораторная №10, ЗАДАНИЕ 0.
// Позиция символа.
namespace CompilerApp3.IO;

// Хранит номер строки и символа в исходном файле.
public readonly record struct TextPosition(
    uint LineNumber,
    byte CharNumber)
{
    // Создает копию позиции с выборочно измененными координатами.
    public TextPosition With(
        uint? lineNumber = null,
        byte? charNumber = null) =>
        new(lineNumber ?? LineNumber, charNumber ?? CharNumber);
}

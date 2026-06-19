// Лабораторная №10, ЗАДАНИЕ 0.
// Запись об ошибке.
namespace CompilerApp3.IO;

// Хранит позицию и код одной найденной ошибки компиляции.
public readonly record struct CompilerError(
    TextPosition ErrorPosition,
    ushort ErrorCode);

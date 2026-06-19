// Лабораторная №10, ЗАДАНИЕ 1.
// Таблица ключевых слов Pascal.
using System.Collections.Generic;

namespace CompilerApp3.Lexer;

// Хранит соответствие ключевых слов Pascal их видам токенов.
public sealed class Keywords
{
    private readonly Dictionary<
        string,
        TokenKind> _keywords = new(
        System.StringComparer.OrdinalIgnoreCase)
    {
        ["do"] = TokenKind.DoSy,
        ["if"] = TokenKind.IfSy,
        ["in"] = TokenKind.InSy,
        ["of"] = TokenKind.OfSy,
        ["or"] = TokenKind.OrSy,
        ["to"] = TokenKind.ToSy,
        ["end"] = TokenKind.EndSy,
        ["var"] = TokenKind.VarSy,
        ["div"] = TokenKind.DivSy,
        ["and"] = TokenKind.AndSy,
        ["not"] = TokenKind.NotSy,
        ["for"] = TokenKind.ForSy,
        ["mod"] = TokenKind.ModSy,
        ["nil"] = TokenKind.NilSy,
        ["set"] = TokenKind.SetSy,
        ["then"] = TokenKind.ThenSy,
        ["else"] = TokenKind.ElseSy,
        ["case"] = TokenKind.CaseSy,
        ["file"] = TokenKind.FileSy,
        ["goto"] = TokenKind.GotoSy,
        ["type"] = TokenKind.TypeSy,
        ["with"] = TokenKind.WithSy,
        ["begin"] = TokenKind.BeginSy,
        ["while"] = TokenKind.WhileSy,
        ["array"] = TokenKind.ArraySy,
        ["const"] = TokenKind.ConstSy,
        ["label"] = TokenKind.LabelSy,
        ["until"] = TokenKind.UntilSy,
        ["downto"] = TokenKind.DownToSy,
        ["packed"] = TokenKind.PackedSy,
        ["record"] = TokenKind.RecordSy,
        ["repeat"] = TokenKind.RepeatSy,
        ["program"] = TokenKind.ProgramSy,
        ["function"] = TokenKind.FunctionSy,
        ["procedure"] = TokenKind.ProcedureSy,
        ["integer"] = TokenKind.IntegerSy,
        ["real"] = TokenKind.RealSy,
        ["boolean"] = TokenKind.BooleanSy,
        ["char"] = TokenKind.CharSy,
        ["true"] = TokenKind.TrueSy,
        ["false"] = TokenKind.FalseSy,
    };

    // Проверяет, является ли идентификатор ключевым словом.
    public bool TryGetKeyword(
        string identifier,
        out TokenKind kind) =>
        _keywords.TryGetValue(identifier, out kind);
}

// Типы и правила совместимости.
using System.Collections.Generic;

namespace CompilerApp3.Semantic;

// Перечисляет поддерживаемые семантические виды типов.
public enum TypeKind
{
    Unknown,
    Integer,
    Real,
    Boolean,
    Char,
    Record
}

// Описывает тип выражения, переменной или поля record.
public sealed class TypeInfo
{
    public TypeKind Kind { get; }
    public string? RecordName { get; }
    public IReadOnlyDictionary<string, TypeInfo>? Fields { get; }

    // Создает описание типа с необязательным именем record и набором полей.
    private TypeInfo(
        TypeKind kind,
        string? recordName = null,
        IReadOnlyDictionary<string, TypeInfo>? fields = null)
    {
        Kind = kind;
        RecordName = recordName;
        Fields = fields;
    }

    public static readonly TypeInfo Unknown =
        new(TypeKind.Unknown);

    public static readonly TypeInfo Integer =
        new(TypeKind.Integer);

    public static readonly TypeInfo Real = new(TypeKind.Real);

    public static readonly TypeInfo Boolean =
        new(TypeKind.Boolean);

    public static readonly TypeInfo Char = new(TypeKind.Char);

    // Создает описание record-типа с именем и полями.
    public static TypeInfo Record(
        string name,
        IReadOnlyDictionary<string, TypeInfo> fields) =>
        new(TypeKind.Record, name, fields);

    // Возвращает человекочитаемое имя типа для диагностики.
    public override string ToString() => Kind switch
    {
        TypeKind.Record => $"record {RecordName}",
        _ => Kind.ToString().ToLowerInvariant()
    };
}

// Содержит правила совместимости и вычисления типов выражений.
public static class TypeRules
{
    // Проверяет, можно ли присвоить значение исходного типа целевому типу.
    public static bool Assignable(
        TypeInfo target,
        TypeInfo source)
    {
        if (target.Kind == TypeKind.Unknown
            || source.Kind == TypeKind.Unknown)
        {
            return true;
        }

        if (target.Kind == TypeKind.Record
            || source.Kind == TypeKind.Record)
        {
            return target.Kind == TypeKind.Record
                   && source.Kind == TypeKind.Record
                   && target.RecordName == source.RecordName;
        }

        if (target.Kind == source.Kind)
        {
            return true;
        }

        return target.Kind == TypeKind.Real
               && source.Kind == TypeKind.Integer;
    }

    // Определяет результирующий тип бинарной операции.
    public static TypeInfo ResultOf(
        string op,
        TypeInfo left,
        TypeInfo right)
    {
        if (left.Kind == TypeKind.Unknown
            || right.Kind == TypeKind.Unknown)
        {
            return TypeInfo.Unknown;
        }

        switch (op.ToLowerInvariant())
        {
            case "+":
            case "-":
            case "*":
                if (IsNumeric(left) && IsNumeric(right))
                {
                    return left.Kind == TypeKind.Real
                           || right.Kind == TypeKind.Real
                        ? TypeInfo.Real
                        : TypeInfo.Integer;
                }
                break;
            case "/":
                if (IsNumeric(left) && IsNumeric(right))
                {
                    return TypeInfo.Real;
                }
                break;
            case "div":
            case "mod":
                if (left.Kind == TypeKind.Integer
                    && right.Kind == TypeKind.Integer)
                {
                    return TypeInfo.Integer;
                }
                break;
            case "and":
            case "or":
                if (left.Kind == TypeKind.Boolean
                    && right.Kind == TypeKind.Boolean)
                {
                    return TypeInfo.Boolean;
                }
                break;
            case "=":
            case "<>":
            case "<":
            case "<=":
            case ">":
            case ">=":
                if ((IsNumeric(left) && IsNumeric(right))
                    || left.Kind == right.Kind)
                {
                    return TypeInfo.Boolean;
                }
                break;
        }

        return TypeInfo.Unknown;
    }

    // Проверяет, является ли тип числовым.
    private static bool IsNumeric(TypeInfo type) =>
        type.Kind is TypeKind.Integer or TypeKind.Real;
}

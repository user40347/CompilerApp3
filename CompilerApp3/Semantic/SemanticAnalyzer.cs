// Semantic analysis.
using System.Collections.Generic;
using CompilerApp3.IO;
using CompilerApp3.Syntax.Ast;

namespace CompilerApp3.Semantic;

// Проверяет объявления, области видимости и совместимость типов в AST.
public sealed class SemanticAnalyzer
{
    private readonly SymbolTable _symbols = new();

    // Выполняет семантический анализ всей программы.
    public void Analyze(ProgramNode program)
    {
        foreach (TypeDeclNode decl in program.TypeDeclarations)
        {
            TypeInfo type = ResolveTypeSpec(
                decl.Spec,
                decl.Name);
            if (!_symbols.DeclareType(decl.Name, type))
            {
                InputOutput.Error(101, InputOutput.PositionNow);
            }
        }

        foreach (VarDeclNode decl in program.Variables)
        {
            TypeInfo type = ResolveTypeSpec(decl.Spec);
            foreach (string name in decl.Names)
            {
                if (!_symbols.DeclareVariable(name, type))
                {
                    InputOutput.Error(
                        101,
                        InputOutput.PositionNow);
                }
            }
        }

        AnalyzeStatement(program.Body);
    }

    // Преобразует синтаксическое описание типа в семантическую модель TypeInfo.
    private TypeInfo ResolveTypeSpec(
        TypeSpecNode spec,
        string? declaredAs = null)
    {
        switch (spec)
        {
            case StdTypeSpecNode std:
                return std.TypeName.ToLowerInvariant() switch
                {
                    "integer" => TypeInfo.Integer,
                    "real" => TypeInfo.Real,
                    "boolean" => TypeInfo.Boolean,
                    "char" => TypeInfo.Char,
                    _ => TypeInfo.Unknown,
                };
            case TypeRefSpecNode tref:
                if (_symbols.LookupType(
                        tref.Name,
                        out TypeInfo? found))
                {
                    return found;
                }

                InputOutput.Error(104, InputOutput.PositionNow);
                return TypeInfo.Unknown;
            case RecordTypeSpecNode rec:
                Dictionary<string, TypeInfo> fields = new(
                    System.StringComparer.OrdinalIgnoreCase);
                foreach (FieldDeclNode field in rec.Fields)
                {
                    TypeInfo fieldType =
                        ResolveTypeSpec(field.Spec);
                    foreach (string fname in field.Names)
                    {
                        if (!fields.TryAdd(fname, fieldType))
                        {
                            InputOutput.Error(
                                101,
                                InputOutput.PositionNow);
                        }
                    }
                }

                return TypeInfo.Record(
                    declaredAs ?? "<anonymous>",
                    fields);
            default:
                return TypeInfo.Unknown;
        }
    }

    // Анализирует оператор и рекурсивно обрабатывает вложенные операторы.
    private void AnalyzeStatement(StatementNode stmt)
    {
        switch (stmt)
        {
            case CompoundStmtNode compound:
                foreach (StatementNode inner
                         in compound.Statements)
                {
                    AnalyzeStatement(inner);
                }

                break;
            case AssignStmtNode assign:
                AnalyzeAssignment(assign);
                break;
            case WithStmtNode withStmt:
                AnalyzeWith(withStmt);
                break;
            case EmptyStmtNode:
                break;
        }
    }

    // Проверяет типы левой и правой части оператора присваивания.
    private void AnalyzeAssignment(AssignStmtNode assign)
    {
        TypeInfo target = ResolveVariable(assign.Target);
        TypeInfo source = AnalyzeExpression(assign.Expression);
        if (!TypeRules.Assignable(target, source))
        {
            InputOutput.Error(145, InputOutput.PositionNow);
        }
    }

    // Анализирует оператор with и открывает поля record-переменных в новой области.
    private void AnalyzeWith(WithStmtNode stmt)
    {
        _symbols.EnterScope();
        foreach (VariableRefNode varRef in stmt.Records)
        {
            TypeInfo type = ResolveVariable(varRef);
            if (type.Kind != TypeKind.Record)
            {
                InputOutput.Error(140, InputOutput.PositionNow);
                continue;
            }

            _symbols.OpenWithView(type);
        }

        AnalyzeStatement(stmt.Body);
        _symbols.LeaveScope();
    }

    // Разрешает ссылку на переменную и цепочку ее record-полей.
    private TypeInfo ResolveVariable(VariableRefNode varRef)
    {
        if (!_symbols.LookupVariable(
                varRef.Head,
                out TypeInfo? type))
        {
            InputOutput.Error(104, InputOutput.PositionNow);
            return TypeInfo.Unknown;
        }

        for (int i = 1; i < varRef.Parts.Count; i++)
        {
            string field = varRef.Parts[i];
            if (type.Kind != TypeKind.Record
                || type.Fields is null)
            {
                InputOutput.Error(140, InputOutput.PositionNow);
                return TypeInfo.Unknown;
            }

            if (!type.Fields.TryGetValue(
                    field,
                    out TypeInfo? fieldType))
            {
                InputOutput.Error(152, InputOutput.PositionNow);
                return TypeInfo.Unknown;
            }

            type = fieldType;
        }

        return type;
    }

    // Определяет тип выражения и сообщает об ошибках несовместимых операций.
    private TypeInfo AnalyzeExpression(ExprNode expr)
    {
        switch (expr)
        {
            case IntConstExprNode:
                return TypeInfo.Integer;
            case RealConstExprNode:
                return TypeInfo.Real;
            case BoolConstExprNode:
                return TypeInfo.Boolean;
            case CharConstExprNode:
                return TypeInfo.Char;
            case VariableExprNode v:
                return ResolveVariable(v.Variable);
            case UnaryExprNode u:
                TypeInfo inner = AnalyzeExpression(u.Operand);
                if (u.Op == "not")
                {
                    if (inner.Kind != TypeKind.Boolean
                        && inner.Kind != TypeKind.Unknown)
                    {
                        InputOutput.Error(
                            135,
                            InputOutput.PositionNow);
                    }

                    return TypeInfo.Boolean;
                }

                if (inner.Kind is not (
                    TypeKind.Integer
                    or TypeKind.Real
                    or TypeKind.Unknown))
                {
                    InputOutput.Error(
                        129,
                        InputOutput.PositionNow);
                    return TypeInfo.Unknown;
                }

                return inner;
            case BinaryExprNode b:
                TypeInfo left = AnalyzeExpression(b.Left);
                TypeInfo right = AnalyzeExpression(b.Right);
                TypeInfo result = TypeRules.ResultOf(
                    b.Op,
                    left,
                    right);
                if (result.Kind == TypeKind.Unknown
                    && left.Kind != TypeKind.Unknown
                    && right.Kind != TypeKind.Unknown)
                {
                    InputOutput.Error(
                        129,
                        InputOutput.PositionNow);
                }

                return result;
            default:
                return TypeInfo.Unknown;
        }
    }
}

// Лабораторная №10.
// Задание 2, вариант 5.
// AST nodes.
using System.Collections.Generic;

namespace CompilerApp3.Syntax.Ast;

// Базовый тип для всех узлов абстрактного синтаксического дерева.
public abstract record AstNode;

// Описывает всю программу: имя, объявления типов, переменные и тело.
public sealed record ProgramNode(
    string Name,
    IReadOnlyList<TypeDeclNode> TypeDeclarations,
    IReadOnlyList<VarDeclNode> Variables,
    CompoundStmtNode Body) : AstNode;

// --- Раздел type ---

// Описывает объявление пользовательского типа.
public sealed record TypeDeclNode(
    string Name,
    TypeSpecNode Spec) : AstNode;

// Базовый тип для всех вариантов спецификации типа.
public abstract record TypeSpecNode : AstNode;

// Описывает стандартный встроенный тип Pascal.
public sealed record StdTypeSpecNode(
    string TypeName) : TypeSpecNode;

// Описывает ссылку на ранее объявленный тип.
public sealed record TypeRefSpecNode(
    string Name) : TypeSpecNode;

// Описывает record-тип со списком полей.
public sealed record RecordTypeSpecNode(
    IReadOnlyList<FieldDeclNode> Fields) : TypeSpecNode;

// Описывает группу полей record-типа с общей спецификацией типа.
public sealed record FieldDeclNode(
    IReadOnlyList<string> Names,
    TypeSpecNode Spec) : AstNode;

// --- Раздел var ---

// Описывает объявление одной или нескольких переменных общего типа.
public sealed record VarDeclNode(
    IReadOnlyList<string> Names,
    TypeSpecNode Spec) : AstNode;

// --- Операторы ---

// Базовый тип для всех операторов программы.
public abstract record StatementNode : AstNode;

// Описывает составной оператор со списком вложенных операторов.
public sealed record CompoundStmtNode(
    IReadOnlyList<StatementNode> Statements) : StatementNode;

// Описывает оператор присваивания переменной или полю.
public sealed record AssignStmtNode(
    VariableRefNode Target,
    ExprNode Expression) : StatementNode;

// Описывает оператор with со списком record-переменных и телом.
public sealed record WithStmtNode(
    IReadOnlyList<VariableRefNode> Records,
    StatementNode Body) : StatementNode;

// Описывает пустой оператор.
public sealed record EmptyStmtNode() : StatementNode;

// --- Ссылки на переменные ---

// Описывает ссылку на переменную и цепочку ее полей.
public sealed record VariableRefNode(
    IReadOnlyList<string> Parts) : AstNode
{
    // Возвращает имя основной переменной до обращения к полям.
    public string Head => Parts[0];
}

// --- Выражения ---

// Базовый тип для всех выражений.
public abstract record ExprNode : AstNode;

// Описывает бинарное выражение с оператором и двумя операндами.
public sealed record BinaryExprNode(
    string Op,
    ExprNode Left,
    ExprNode Right) : ExprNode;

// Описывает унарное выражение с оператором и одним операндом.
public sealed record UnaryExprNode(
    string Op,
    ExprNode Operand) : ExprNode;

// Описывает выражение-ссылку на переменную.
public sealed record VariableExprNode(
    VariableRefNode Variable) : ExprNode;

// Описывает целочисленную константу.
public sealed record IntConstExprNode(int Value) : ExprNode;

// Описывает вещественную константу.
public sealed record RealConstExprNode(double Value) : ExprNode;

// Описывает логическую константу.
public sealed record BoolConstExprNode(bool Value) : ExprNode;

// Описывает символьную константу.
public sealed record CharConstExprNode(string Value) : ExprNode;

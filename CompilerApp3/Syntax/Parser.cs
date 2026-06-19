// Лабораторная №10.
// Задание 2, вариант 5.
// Recursive descent parser.
// Handles type, var, assignment, with and compound statements.
using System.Collections.Generic;
using CompilerApp3.IO;
using CompilerApp3.Lexer;
using CompilerApp3.Syntax.Ast;

namespace CompilerApp3.Syntax;

// Выполняет рекурсивный синтаксический разбор программы Pascal.
public sealed class Parser
{
    private readonly LexicalAnalyzer _lexer;
    private Token _current;

    // Создает парсер и считывает первый токен из лексического анализатора.
    public Parser(LexicalAnalyzer lexer)
    {
        _lexer = lexer;
        _current = _lexer.NextToken();
    }

    // Разбирает всю программу и возвращает корневой узел AST.
    public ProgramNode ParseProgram()
    {
        Expect(TokenKind.ProgramSy, 3);
        string name = ReadIdentifierOrFallback();
        Expect(TokenKind.Semicolon, 14);
        (
            List<TypeDeclNode> types,
            List<VarDeclNode> vars,
            CompoundStmtNode body
        ) = ParseBlock();
        Expect(TokenKind.Dot, 6);
        return new ProgramNode(name, types, vars, body);
    }

    // Разбирает блок программы с разделами type, var и телом begin/end.
    private (
        List<TypeDeclNode>,
        List<VarDeclNode>,
        CompoundStmtNode
    ) ParseBlock()
    {
        List<TypeDeclNode> types = [];
        List<VarDeclNode> vars = [];

        if (_current.Kind == TokenKind.TypeSy)
        {
            types.AddRange(ParseTypeSection());
        }

        if (_current.Kind == TokenKind.VarSy)
        {
            vars.AddRange(ParseVarSection());
        }

        CompoundStmtNode body = ParseCompoundStatement();
        return (types, vars, body);
    }

    // --- Раздел type ---

    // Разбирает последовательность объявлений типов после ключевого слова type.
    private IEnumerable<TypeDeclNode> ParseTypeSection()
    {
        Next();
        List<TypeDeclNode> result = [];
        while (_current.Kind == TokenKind.Ident)
        {
            result.Add(ParseTypeDecl());
            Expect(TokenKind.Semicolon, 14);
        }

        return result;
    }

    // Разбирает одно объявление типа вида имя = спецификация.
    private TypeDeclNode ParseTypeDecl()
    {
        string name = ReadIdentifierOrFallback();
        Expect(TokenKind.Equal, 16);
        TypeSpecNode spec = ParseTypeSpec();
        return new TypeDeclNode(name, spec);
    }

    // Разбирает спецификацию стандартного, ссылочного или record-типа.
    private TypeSpecNode ParseTypeSpec()
    {
        switch (_current.Kind)
        {
            case TokenKind.IntegerSy:
            case TokenKind.RealSy:
            case TokenKind.BooleanSy:
            case TokenKind.CharSy:
                string stdName = _current.Lexeme;
                Next();
                return new StdTypeSpecNode(stdName);
            case TokenKind.RecordSy:
                return ParseRecordType();
            case TokenKind.Ident:
                string refName = _current.Lexeme;
                Next();
                return new TypeRefSpecNode(refName);
            default:
                InputOutput.Error(10, _current.Position);
                SkipTo(ParserSets.BlockFollowers);
                return new StdTypeSpecNode("integer");
        }
    }

    // Разбирает record-тип и список его полей.
    private RecordTypeSpecNode ParseRecordType()
    {
        Expect(TokenKind.RecordSy, 120);
        List<FieldDeclNode> fields = [];
        if (_current.Kind == TokenKind.Ident)
        {
            fields.Add(ParseFieldDecl());
            while (_current.Kind == TokenKind.Semicolon)
            {
                Next();
                if (_current.Kind == TokenKind.EndSy)
                {
                    break;
                }

                fields.Add(ParseFieldDecl());
            }
        }

        Expect(TokenKind.EndSy, 13);
        return new RecordTypeSpecNode(fields);
    }

    // Разбирает объявление одного или нескольких полей record-типа.
    private FieldDeclNode ParseFieldDecl()
    {
        List<string> names = [ReadIdentifierOrFallback()];
        while (_current.Kind == TokenKind.Comma)
        {
            Next();
            names.Add(ReadIdentifierOrFallback());
        }

        Expect(TokenKind.Colon, 5);
        TypeSpecNode spec = ParseTypeSpec();
        return new FieldDeclNode(names, spec);
    }

    // --- Раздел var ---

    // Разбирает последовательность объявлений переменных после ключевого слова var.
    private IEnumerable<VarDeclNode> ParseVarSection()
    {
        Next();
        List<VarDeclNode> result = [];
        while (_current.Kind == TokenKind.Ident)
        {
            result.Add(ParseVarDecl());
            Expect(TokenKind.Semicolon, 14);
        }

        return result;
    }

    // Разбирает одно объявление переменных с общим типом.
    private VarDeclNode ParseVarDecl()
    {
        List<string> names = [ReadIdentifierOrFallback()];
        while (_current.Kind == TokenKind.Comma)
        {
            Next();
            names.Add(ReadIdentifierOrFallback());
        }

        Expect(TokenKind.Colon, 5);
        TypeSpecNode spec = ParseTypeSpec();
        return new VarDeclNode(names, spec);
    }

    // --- Операторы ---

    // Разбирает составной оператор begin/end и вложенные операторы.
    private CompoundStmtNode ParseCompoundStatement()
    {
        Expect(TokenKind.BeginSy, 17);
        List<StatementNode> statements = [];
        while (_current.Kind != TokenKind.EndSy
               && _current.Kind != TokenKind.Eof)
        {
            statements.Add(ParseStatement());
            if (_current.Kind == TokenKind.Semicolon)
            {
                Next();
            }
            else if (_current.Kind != TokenKind.EndSy)
            {
                InputOutput.Error(14, _current.Position);
                SkipTo(ParserSets.BlockFollowers);
                if (_current.Kind == TokenKind.Semicolon)
                {
                    Next();
                }
            }
        }

        Expect(TokenKind.EndSy, 13);
        return new CompoundStmtNode(statements);
    }

    // Определяет вид текущего оператора и передает разбор специализированному методу.
    private StatementNode ParseStatement()
    {
        return _current.Kind switch
        {
            TokenKind.Ident => ParseAssignment(),
            TokenKind.BeginSy => ParseCompoundStatement(),
            TokenKind.WithSy => ParseWithStatement(),
            _ => new EmptyStmtNode(),
        };
    }

    // Разбирает оператор присваивания и восстанавливается при пропущенном :=.
    private AssignStmtNode ParseAssignment()
    {
        VariableRefNode target = ParseVariableRef();
        if (_current.Kind != TokenKind.Assign)
        {
            InputOutput.Error(51, _current.Position);
            SkipTo(ParserSets.AssignRecovery);
            if (_current.Kind == TokenKind.Assign)
            {
                Next();
            }
        }
        else
        {
            Next();
        }

        ExprNode expr = ParseExpression();
        return new AssignStmtNode(target, expr);
    }

    // Разбирает оператор with со списком record-переменных и телом.
    private WithStmtNode ParseWithStatement()
    {
        Expect(TokenKind.WithSy, 37);
        List<VariableRefNode> recs = [ParseVariableRef()];
        while (_current.Kind == TokenKind.Comma)
        {
            Next();
            recs.Add(ParseVariableRef());
        }

        Expect(TokenKind.DoSy, 54);
        StatementNode body = ParseStatement();
        return new WithStmtNode(recs, body);
    }

    // Разбирает ссылку на переменную с возможной цепочкой полей через точку.
    private VariableRefNode ParseVariableRef()
    {
        List<string> parts = [ReadIdentifierOrFallback()];
        while (_current.Kind == TokenKind.Dot)
        {
            Next();
            parts.Add(ReadIdentifierOrFallback());
        }

        return new VariableRefNode(parts);
    }

    // --- Выражения ---

    // Разбирает выражение с возможной операцией сравнения.
    private ExprNode ParseExpression()
    {
        ExprNode left = ParseSimpleExpression();
        if (_current.Kind is TokenKind.Equal
            or TokenKind.NotEqual
            or TokenKind.Less
            or TokenKind.LessEqual
            or TokenKind.Greater
            or TokenKind.GreaterEqual)
        {
            string op = _current.Lexeme;
            Next();
            ExprNode right = ParseSimpleExpression();
            return new BinaryExprNode(op, left, right);
        }

        return left;
    }

    // Разбирает простое выражение с унарным знаком и операциями +, -, or.
    private ExprNode ParseSimpleExpression()
    {
        ExprNode expr;
        if (_current.Kind is TokenKind.Plus or TokenKind.Minus)
        {
            string sign = _current.Lexeme;
            Next();
            expr = new UnaryExprNode(sign, ParseTerm());
        }
        else
        {
            expr = ParseTerm();
        }

        while (_current.Kind is TokenKind.Plus
               or TokenKind.Minus
               or TokenKind.OrSy)
        {
            string op = _current.Lexeme;
            Next();
            ExprNode right = ParseTerm();
            expr = new BinaryExprNode(op, expr, right);
        }

        return expr;
    }

    // Разбирает терм с операциями умножения, деления, div, mod и and.
    private ExprNode ParseTerm()
    {
        ExprNode expr = ParseFactor();
        while (_current.Kind is TokenKind.Star
               or TokenKind.Slash
               or TokenKind.DivSy
               or TokenKind.ModSy or TokenKind.AndSy)
        {
            string op = _current.Lexeme;
            Next();
            ExprNode right = ParseFactor();
            expr = new BinaryExprNode(op, expr, right);
        }

        return expr;
    }

    // Разбирает фактор: переменную, константу, скобочное или унарное выражение.
    private ExprNode ParseFactor()
    {
        Token token = _current;
        switch (token.Kind)
        {
            case TokenKind.Ident:
                VariableRefNode varRef = ParseVariableRef();
                return new VariableExprNode(varRef);
            case TokenKind.IntConst:
                Next();
                return new IntConstExprNode(token.IntValue);
            case TokenKind.RealConst:
                Next();
                return new RealConstExprNode(token.RealValue);
            case TokenKind.CharConst:
                Next();
                return new CharConstExprNode(token.Lexeme);
            case TokenKind.TrueSy:
            case TokenKind.FalseSy:
                Next();
                return new BoolConstExprNode(
                    token.Kind == TokenKind.TrueSy);
            case TokenKind.LeftParen:
                Next();
                ExprNode nested = ParseExpression();
                Expect(TokenKind.RightParen, 4);
                return nested;
            case TokenKind.NotSy:
                Next();
                return new UnaryExprNode("not", ParseFactor());
            default:
                InputOutput.Error(58, token.Position);
                Next();
                return new IntConstExprNode(0);
        }
    }

    // --- Утилиты ---

    // Считывает идентификатор или подставляет синтетическое имя после ошибки.
    private string ReadIdentifierOrFallback()
    {
        if (_current.Kind != TokenKind.Ident)
        {
            InputOutput.Error(2, _current.Position);
            const string synthetic = "__missing_ident";
            Next();
            return synthetic;
        }

        string name = _current.Lexeme;
        Next();
        return name;
    }

    // Проверяет ожидаемый токен и сообщает синтаксическую ошибку при несовпадении.
    private void Expect(TokenKind kind, ushort errorCode)
    {
        if (_current.Kind == kind)
        {
            Next();
            return;
        }

        InputOutput.Error(errorCode, _current.Position);
    }

    // Пропускает токены до ближайшего токена из набора восстановления.
    private void SkipTo(IReadOnlyCollection<TokenKind> stopSet)
    {
        while (_current.Kind != TokenKind.Eof
               && !stopSet.Contains(_current.Kind))
        {
            Next();
        }
    }

    // Считывает следующий токен из лексического анализатора.
    private void Next()
    {
        _current = _lexer.NextToken();
    }
}

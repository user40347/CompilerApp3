// Лабораторная №10.
// Задание 3, вариант 5.
// Таблица идентификаторов.
using System.Collections.Generic;

namespace CompilerApp3.Semantic;

// Хранит вложенные области видимости, объявленные типы, переменные и with-контексты.
public sealed class SymbolTable
{
    // Представляет одну область видимости с собственными объявлениями и with-представлениями.
    private sealed class Scope
    {
        private readonly Dictionary<
            string,
            TypeInfo> _vars = new(
            System.StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<
            string,
            TypeInfo> _types = new(
            System.StringComparer.OrdinalIgnoreCase);

        private readonly List<TypeInfo> _withViews = [];

        // Проверяет, объявлена ли переменная в текущей области.
        public bool ContainsVariable(string name) =>
            _vars.ContainsKey(name);

        // Добавляет переменную в текущую область.
        public void AddVariable(string name, TypeInfo type) =>
            _vars[name] = type;

        // Проверяет, объявлен ли тип в текущей области.
        public bool ContainsType(string name) =>
            _types.ContainsKey(name);

        // Добавляет тип в текущую область.
        public void AddType(string name, TypeInfo type) =>
            _types[name] = type;

        // Добавляет record-тип, поля которого доступны внутри with.
        public void AddWithView(TypeInfo recordType) =>
            _withViews.Add(recordType);

        // Ищет тип в текущей области.
        public bool TryGetType(string name, out TypeInfo type) =>
            _types.TryGetValue(name, out type!);

        // Ищет переменную в текущей области.
        public bool TryGetVariable(
            string name,
            out TypeInfo type) =>
            _vars.TryGetValue(name, out type!);

        public int WithViewCount => _withViews.Count;

        // Возвращает with-представление по индексу.
        public TypeInfo GetWithView(int index)
        {
            return _withViews[index];
        }
    }

    private readonly Stack<Scope> _scopes = new();

    // Создает таблицу символов с глобальной областью видимости.
    public SymbolTable()
    {
        EnterScope();
    }

    // Открывает новую вложенную область видимости.
    public void EnterScope() => _scopes.Push(new Scope());

    // Закрывает текущую область видимости, сохраняя глобальную область.
    public void LeaveScope()
    {
        if (_scopes.Count > 1)
        {
            _scopes.Pop();
        }
    }

    // Объявляет переменную в текущей области и сообщает, была ли она новой.
    public bool DeclareVariable(string name, TypeInfo type)
    {
        Scope top = _scopes.Peek();
        if (top.ContainsVariable(name))
        {
            return false;
        }

        top.AddVariable(name, type);
        return true;
    }

    // Объявляет тип в текущей области и сообщает, был ли он новым.
    public bool DeclareType(string name, TypeInfo type)
    {
        Scope top = _scopes.Peek();
        if (top.ContainsType(name))
        {
            return false;
        }

        top.AddType(name, type);
        return true;
    }

    // Открывает record-тип для поиска полей внутри оператора with.
    public void OpenWithView(TypeInfo recordType)
    {
        _scopes.Peek().AddWithView(recordType);
    }

    // Ищет тип от текущей области к внешним областям.
    public bool LookupType(string name, out TypeInfo type)
    {
        foreach (Scope scope in _scopes)
        {
            if (scope.TryGetType(name, out TypeInfo found))
            {
                type = found;
                return true;
            }
        }

        type = TypeInfo.Unknown;
        return false;
    }

    // Ищет переменную или поле активного with от текущей области к внешним.
    public bool LookupVariable(string name, out TypeInfo type)
    {
        foreach (Scope scope in _scopes)
        {
            if (scope.TryGetVariable(name, out TypeInfo found))
            {
                type = found;
                return true;
            }

            for (int i = scope.WithViewCount - 1; i >= 0; i--)
            {
                TypeInfo view = scope.GetWithView(i);
                if (view.Fields is not null
                    && view.Fields.TryGetValue(
                        name,
                        out TypeInfo? fieldType))
                {
                    type = fieldType;
                    return true;
                }
            }
        }

        type = TypeInfo.Unknown;
        return false;
    }
}

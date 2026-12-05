using System.Linq.Expressions;
using System.Reflection;

namespace Sms.Cpu;

public class RegisterCollection<T>
{
    public Dictionary<int, string> Names { get; }
    public int[] Indices { get; }

    private readonly Dictionary<int, (Func<T> Read, Action<T> Write)> _accessors;

    public RegisterCollection(Registers registers, Dictionary<int, Expression<Func<Registers, T>>> registerPointers)
    {
        Indices = [.. registerPointers.Keys];
        Names = [];
        _accessors = [];
        foreach (var (index, expression) in registerPointers)
        {
            if (expression.Body is not MemberExpression { Member: PropertyInfo property }
                || property.GetMethod is not { } getter
                || property.SetMethod is not { } setter)
            {
                throw new ArgumentException("Each register must be a readable and writable property.", nameof(registerPointers));
            }
            Names[index] = property.Name.ToLowerInvariant();
            _accessors[index] = (
                getter.CreateDelegate<Func<T>>(registers),
                setter.CreateDelegate<Action<T>>(registers));
        }
    }

    public T this[int index]
    {
        get => _accessors[index].Read();
        set => _accessors[index].Write(value);
    }
}

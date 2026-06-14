namespace WhereDidItEnd.Services;

public sealed class ByteArrayEqualityComparer : IEqualityComparer<byte[]>
{
    public static readonly ByteArrayEqualityComparer Instance = new();

    public bool Equals(byte[]? x, byte[]? y) => (x ?? []).SequenceEqual(y ?? []);

    public int GetHashCode(byte[] obj)
    {
        unchecked
        {
            var hash                                              = 17;
            for(var i = 0; i < Math.Min(obj.Length, 4); i++) hash = hash * 31 + obj[i];

            return hash;
        }
    }
}
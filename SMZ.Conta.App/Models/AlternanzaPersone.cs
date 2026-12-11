namespace SMZ.Conta.App.Models;

public sealed class AlternanzaPersone<TKey> where TKey : notnull
{
    private readonly Dictionary<TKey, bool> _fasce = new();

    public bool IsAlternata(TKey chiave)
    {
        if (!_fasce.TryGetValue(chiave, out var alternata))
        {
            alternata = _fasce.Count % 2 != 0;
            _fasce.Add(chiave, alternata);
        }
        return alternata;
    }
}

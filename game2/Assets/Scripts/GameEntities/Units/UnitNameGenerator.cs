using UnityEngine;

/// <summary>
/// Callsigns for player characters. The town screens address people by name, so
/// every roster member needs a distinguishable one.
/// </summary>
public class UnitNameGenerator
{
    private static readonly string[] FirstNames =
    {
        "Rook", "Vega", "Nix", "Sable", "Juno", "Kade", "Wren", "Onyx",
        "Lark", "Cass", "Dex", "Mira", "Halo", "Bishop", "Tally", "Reo",
        "Sloane", "Fenn", "Quill", "Ash"
    };

    private static readonly string[] LastNames =
    {
        "Doyle", "Marek", "Okonkwo", "Vance", "Reyes", "Kotova", "Baptiste",
        "Sorrel", "Achebe", "Lindqvist", "Farrow", "Nakamura", "Oduya",
        "Petrov", "Salgado", "Whitlock"
    };

    public string GenerateName()
    {
        string first = FirstNames[Random.Range(0, FirstNames.Length)];
        string last = LastNames[Random.Range(0, LastNames.Length)];
        return $"{first} {last}";
    }
}

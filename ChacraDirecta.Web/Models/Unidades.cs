namespace ChacraDirecta.Web.Models;

public static class Unidades
{
    
    public static bool EsEntera(string? unidad) =>
        !string.Equals(unidad?.Trim(), "kg", StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(unidad?.Trim(), "litro", StringComparison.OrdinalIgnoreCase);
}

using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public interface IPagedRow { int TotalRows { get; } }

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public class ComboItem
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class PagedFilter
{
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public void Normalize(int defaultSize = 10, int maxSize = 100)
    {
        if (Page < 1) Page = 1;
        if (PageSize < 1 || PageSize > maxSize) PageSize = defaultSize;
        Q = string.IsNullOrWhiteSpace(Q) ? null : Q.Trim();
    }
}

public class IdRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Identificador no válido.")]
    public int Id { get; set; }
}

public class EstadoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Identificador no válido.")]
    public int Id { get; set; }
    public bool Activo { get; set; }
}

namespace ChacraDirecta.Web.Models;

public class CatalogoItem : IPagedRow
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public string Categoria { get; set; } = "";
    public string Productor { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public decimal PrecioDesde { get; set; }
    public decimal StockDisponible { get; set; }
    public DateTime ProximoVencimiento { get; set; }
    
    public int LoteIdSugerido { get; set; }
    public int TotalRows { get; set; }
}

public class CatalogoFiltro : PagedFilter
{
    public int? CategoriaId { get; set; }
    public int? ZonaId { get; set; }
    
    public string? Orden { get; set; }
}

public class CatalogoProducto
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public string Categoria { get; set; } = "";
    public string Productor { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public string? DescripcionProductor { get; set; }
}

public class CatalogoLote
{
    public int LoteId { get; set; }
    public DateTime FechaCosecha { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal StockActual { get; set; }
    public string Estado { get; set; } = "";
}

public class ZonaInfo
{
    public string Nombre { get; set; } = "";
    public decimal CostoEnvio { get; set; }
}

public class CatalogoDetalle
{
    public CatalogoProducto Producto { get; set; } = new();
    public List<CatalogoLote> Lotes { get; set; } = new();
    public List<ZonaInfo> Zonas { get; set; } = new();
}

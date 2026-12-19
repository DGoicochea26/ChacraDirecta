namespace ChacraDirecta.Web.Models;

public class NombreTotal
{
    public string Nombre { get; set; } = "";
    public int Total { get; set; }
}

public class LotePorVencer
{
    public int LoteId { get; set; }
    public string Producto { get; set; } = "";
    public string Productor { get; set; } = "";
    public DateTime FechaVencimiento { get; set; }
    public decimal StockActual { get; set; }
    public string UnidadMedida { get; set; } = "";
}

public class AdminResumen
{
    public int UsuariosActivos { get; set; }
    public int ProductoresActivos { get; set; }
    public int ProductosActivos { get; set; }
    public int CategoriasActivas { get; set; }
    public int ZonasActivas { get; set; }
    public int LotesVigentes { get; set; }
    public int LotesPorVencer { get; set; }
    public decimal ValorInventario { get; set; }
}

public class DashboardAdminModel
{
    public AdminResumen Resumen { get; set; } = new();
    public List<NombreTotal> PorCategoria { get; set; } = new();
    public List<NombreTotal> PorRol { get; set; } = new();
    public List<LotePorVencer> PorVencer { get; set; } = new();
}

public class ProductorPerfil
{
    public string NombreChacra { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public string? Descripcion { get; set; }
}

public class ProductorResumen
{
    public int ProductosActivos { get; set; }
    public int LotesVigentes { get; set; }
    public int LotesPorVencer { get; set; }
    public int ProductosSinStock { get; set; }
    public decimal ValorInventario { get; set; }
}

public class Existencia
{
    public string Nombre { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public decimal Total { get; set; }
}

public class DashboardProductorModel
{
    public ProductorPerfil Perfil { get; set; } = new();
    public ProductorResumen Resumen { get; set; } = new();
    public List<ZonaInfo> Zonas { get; set; } = new();
    public List<LotePorVencer> PorVencer { get; set; } = new();
    public List<Existencia> Existencias { get; set; } = new();
}

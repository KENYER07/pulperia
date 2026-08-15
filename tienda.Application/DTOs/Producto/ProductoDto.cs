
namespace tienda.Application.DTOs.Producto
{
    public class ProductoDto
    {
        public int ProductoId { get; set; }
        public string NombreProducto { get; set; } = null!;
        public string Descripcion { get; set; } = null!;

        public decimal Precio { get; set; }
        public int Stock { get; set; }
        public int StockMinimo { get; set; }
        public string CodigoBarra { get; set; } = null!;
        public string Estado { get; set; } = "Activo";
    }
}

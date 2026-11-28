using Inventario.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Impuesto> Impuestos => Set<Impuesto>();
    public DbSet<EntradaInventario> Entradas => Set<EntradaInventario>();
    public DbSet<EntradaLinea> EntradaLineas => Set<EntradaLinea>();
    public DbSet<SecuenciaNcf> Secuencias => Set<SecuenciaNcf>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Vendedor> Vendedores => Set<Vendedor>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<VentaLinea> VentaLineas => Set<VentaLinea>();
    public DbSet<ReembolsoLinea> ReembolsoLineas => Set<ReembolsoLinea>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Empresa>(e =>
        {
            e.ToTable("empresas");
            e.HasKey(x => x.Id);
            e.Property(x => x.NombreEmpresa).IsRequired().HasMaxLength(100);
            e.Property(x => x.NombreAdmin).IsRequired().HasMaxLength(50);
            e.Property(x => x.RncHash).IsRequired().HasMaxLength(255);
            e.Property(x => x.Telefono).HasMaxLength(20);
            e.Property(x => x.Ubicacion).HasMaxLength(150);
            e.Property(x => x.RncEmpresa).HasMaxLength(11);
            e.Property(x => x.Eslogan).HasMaxLength(120);
            e.HasIndex(x => x.NombreAdmin).IsUnique();
        });

        mb.Entity<Impuesto>(e =>
        {
            e.ToTable("impuestos");
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(40);
            e.Property(x => x.Tasa).HasPrecision(5, 4);

            e.HasData(
                new Impuesto { Id = 1, Nombre = "ITBIS 18%", Tasa = 0.18m, Activo = true },
                new Impuesto { Id = 2, Nombre = "ITBIS 16%", Tasa = 0.16m, Activo = true },
                new Impuesto { Id = 3, Nombre = "Exento", Tasa = 0m, Activo = true });
        });

        mb.Entity<EntradaInventario>(e =>
        {
            e.ToTable("entradas_inventario");
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Itbis).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasIndex(x => new { x.EmpresaId, x.Fecha });
            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.EntradaInventarioId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<EntradaLinea>(e =>
        {
            e.ToTable("entrada_lineas");
            e.Property(x => x.Articulo).IsRequired().HasMaxLength(100);
            e.Property(x => x.Emoji).IsRequired().HasMaxLength(16);
            e.Property(x => x.Lote).IsRequired().HasMaxLength(30);
            e.Property(x => x.Cantidad).HasPrecision(18, 3);
            e.Property(x => x.Existencia).HasPrecision(18, 3).IsConcurrencyToken();
            e.Property(x => x.PrecioUnitario).HasPrecision(18, 2);
            e.Property(x => x.PrecioVenta).HasPrecision(18, 2);
            e.Property(x => x.TasaAplicada).HasPrecision(5, 4);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Itbis).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasOne<Impuesto>().WithMany().HasForeignKey(x => x.ImpuestoId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<SecuenciaNcf>(e =>
        {
            e.ToTable("secuencias_ncf");
            e.Property(x => x.Tipo).IsRequired().HasMaxLength(3);
            e.Property(x => x.Descripcion).IsRequired().HasMaxLength(60);
            e.Property(x => x.Siguiente).IsConcurrencyToken();
            e.HasIndex(x => new { x.EmpresaId, x.Tipo, x.Desde }).IsUnique();
            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Cliente>(e =>
        {
            e.ToTable("clientes");
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(100);
            e.Property(x => x.Telefono).HasMaxLength(20);
            e.Property(x => x.Documento).HasMaxLength(11);
            e.HasIndex(x => new { x.EmpresaId, x.Nombre });
            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Vendedor>(e =>
        {
            e.ToTable("vendedores");
            e.Property(x => x.Nombre).IsRequired().HasMaxLength(80);
            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Venta>(e =>
        {
            e.ToTable("ventas");
            e.Property(x => x.TipoNcf).IsRequired().HasMaxLength(3);
            e.Property(x => x.DescripcionComprobante).IsRequired().HasMaxLength(60);
            e.Property(x => x.Ncf).IsRequired().HasMaxLength(11);
            e.Property(x => x.EmpresaNombre).IsRequired().HasMaxLength(100);
            e.Property(x => x.EmpresaTelefono).HasMaxLength(20);
            e.Property(x => x.EmpresaUbicacion).HasMaxLength(150);
            e.Property(x => x.EmpresaRnc).HasMaxLength(11);
            e.Property(x => x.EmpresaEslogan).HasMaxLength(120);
            e.Property(x => x.ClienteNombre).IsRequired().HasMaxLength(100);
            e.Property(x => x.ClienteDocumento).HasMaxLength(11);
            e.Property(x => x.VendedorNombre).IsRequired().HasMaxLength(80);
            e.Property(x => x.FormaPago).IsRequired().HasMaxLength(20);
            e.Property(x => x.Estado).IsRequired().HasMaxLength(10);
            e.Property(x => x.MotivoAnulacion).HasMaxLength(200);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Itbis).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.EfectivoRecibido).HasPrecision(18, 2);
            e.Property(x => x.Cambio).HasPrecision(18, 2);

            e.HasIndex(x => new { x.EmpresaId, x.Ncf }).IsUnique();
            e.HasIndex(x => new { x.EmpresaId, x.FechaHora });

            e.HasOne(x => x.Empresa).WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SecuenciaNcf>().WithMany().HasForeignKey(x => x.SecuenciaNcfId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Cliente>().WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Vendedor>().WithMany().HasForeignKey(x => x.VendedorId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Lineas).WithOne().HasForeignKey(l => l.VentaId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<VentaLinea>(e =>
        {
            e.ToTable("venta_lineas");
            e.Property(x => x.Descripcion).IsRequired().HasMaxLength(100);
            e.Property(x => x.Lote).IsRequired().HasMaxLength(30);
            e.Property(x => x.Cantidad).HasPrecision(18, 3);
            e.Property(x => x.PrecioUnitario).HasPrecision(18, 2);
            e.Property(x => x.TasaAplicada).HasPrecision(5, 4);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Itbis).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.HasOne<EntradaLinea>().WithMany().HasForeignKey(x => x.EntradaLineaId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<ReembolsoLinea>(e =>
        {
            e.ToTable("reembolso_lineas");
            e.Property(x => x.Articulo).IsRequired().HasMaxLength(100);
            e.Property(x => x.Lote).IsRequired().HasMaxLength(30);
            e.Property(x => x.Motivo).IsRequired().HasMaxLength(200);
            e.Property(x => x.CantidadDevuelta).HasPrecision(18, 3);
            e.Property(x => x.SubtotalDevuelto).HasPrecision(18, 2);
            e.Property(x => x.ItbisDevuelto).HasPrecision(18, 2);
            e.Property(x => x.TotalDevuelto).HasPrecision(18, 2);
            e.HasIndex(x => new { x.EmpresaId, x.FechaHora });
            e.HasOne(x => x.Venta).WithMany().HasForeignKey(x => x.VentaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<VentaLinea>().WithMany().HasForeignKey(x => x.VentaLineaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<EntradaLinea>().WithMany().HasForeignKey(x => x.EntradaLineaId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
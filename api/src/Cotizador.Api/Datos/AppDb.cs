using Microsoft.EntityFrameworkCore;

namespace Cotizador.Api.Datos;

public class AppDb(DbContextOptions<AppDb> opciones) : DbContext(opciones)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Cotizacion> Cotizaciones => Set<Cotizacion>();
    public DbSet<ItemCotizacion> ItemsCotizacion => Set<ItemCotizacion>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasIndex(x => x.Correo).IsUnique();
            e.Property(x => x.Correo).HasMaxLength(160);
            e.Property(x => x.Nombre).HasMaxLength(80);
            e.HasOne(x => x.Empresa).WithOne().HasForeignKey<Empresa>(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<Empresa>(e =>
        {
            e.ToTable("empresas");
            e.HasIndex(x => x.UsuarioId).IsUnique();
            e.Property(x => x.RazonSocial).HasMaxLength(160);
            e.Property(x => x.Ruc).HasMaxLength(11);
            e.Property(x => x.Serie).HasMaxLength(6);
        });

        m.Entity<Cliente>(e =>
        {
            e.ToTable("clientes");
            e.HasIndex(x => x.UsuarioId);
            e.Property(x => x.Nombre).HasMaxLength(160);
            e.Property(x => x.Documento).HasMaxLength(11);
        });

        m.Entity<Producto>(e =>
        {
            e.ToTable("productos");
            e.HasIndex(x => new { x.UsuarioId, x.Codigo }).IsUnique();
            e.Property(x => x.Codigo).HasMaxLength(30);
            e.Property(x => x.Descripcion).HasMaxLength(250);
            e.Property(x => x.Unidad).HasMaxLength(10);
            e.Property(x => x.PrecioUnitario).HasPrecision(14, 2);
        });

        m.Entity<Cotizacion>(e =>
        {
            e.ToTable("cotizaciones");
            e.HasIndex(x => new { x.UsuarioId, x.Numero }).IsUnique();
            e.HasIndex(x => new { x.UsuarioId, x.Fecha });
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.CotizacionId).OnDelete(DeleteBehavior.Cascade);
            foreach (var p in new[] { "DescuentoPorcentaje" })
                e.Property(p).HasPrecision(5, 2);
            foreach (var p in new[] { "Subtotal", "Descuento", "BaseImponible", "Igv", "Total" })
                e.Property(p).HasPrecision(14, 2);
        });

        m.Entity<ItemCotizacion>(e =>
        {
            e.ToTable("cotizacion_items");
            e.Property(x => x.Cantidad).HasPrecision(14, 3);
            e.Property(x => x.PrecioUnitario).HasPrecision(14, 2);
            e.Property(x => x.Importe).HasPrecision(14, 2);
        });

        m.Entity<RegistroAuditoria>(e =>
        {
            e.ToTable("auditoria");
            e.HasIndex(x => x.Fecha);
        });
    }
}

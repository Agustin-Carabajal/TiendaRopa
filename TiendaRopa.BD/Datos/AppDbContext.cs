using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.BD.Datos
{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public DbSet<Producto> Productos { get; set; }
        public DbSet<Talle> Talles { get; set; }
        public DbSet<Color> Colores { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Pedido> Pedidos { get; set; }
        public DbSet<Recepcion> Recepciones { get; set; }
        public DbSet<DetallesRecepcion> DetallesRecepciones { get; set; }
        public DbSet<ProductoColor> ProductosColores { get; set; }
        public DbSet<Variante> Variantes { get; set; }
        public DbSet<Envio> Envios { get; set; }
        public DbSet<BannerTienda> BannersTienda => Set<BannerTienda>();
        public DbSet<Promocion> Promociones => Set<Promocion>();
        public DbSet<PromocionProducto> PromocionesProductos => Set<PromocionProducto>();
        public DbSet<TransaccionPago> TransaccionesPago => Set<TransaccionPago>();
        public DbSet<DetallesPedido> DetallesPedidos { get; set; }
        public DbSet<Cliente> Clientes  => Set<Cliente>();
        public DbSet<Pago> Pagos { get; set; }
        public DbSet<PagoVenta> PagosVenta { get; set; }
        public DbSet<Carrito> Carritos => Set<Carrito>();
        public DbSet<Venta> Ventas => Set<Venta>();
        public DbSet<MovimientoCuentaCorriente> MovimientosCuentaCorriente => Set<MovimientoCuentaCorriente>();
        public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
        public DbSet<DetalleVenta> DetallesVenta => Set<DetalleVenta>();

        public DbSet<Etiqueta> Etiquetas { get; set; }
        public DbSet<VarianteEtiqueta> VariantesEtiquetas { get; set; }
        public DbSet<Marca> Marcas { get; set; }

        public AppDbContext(DbContextOptions options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            // 2. Renombrar la columna Id a IdentityId 
            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.Id)
                .HasColumnName("IdentityId");

            // 3. Configurar la relación muchos a muchos entre Variante y Etiqueta
            modelBuilder.Entity<VarianteEtiqueta>()
                .HasIndex(x => new { x.VarianteId, x.EtiquetaId })
                .IsUnique();



            // 4. Desactivar el borrado en cascada global para evitar bloqueos en SQL Server
            var cascadeFKs = modelBuilder.Model.GetEntityTypes()
                .SelectMany(e => e.GetForeignKeys())
                .Where(fk => !fk.IsOwnership && fk.DeleteBehavior == DeleteBehavior.Cascade);

            foreach (var fk in cascadeFKs)
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace OpinionesETL.Worker.Models;

public partial class OpinionesDbContext : DbContext
{
    public OpinionesDbContext()
    {
    }

    public OpinionesDbContext(DbContextOptions<OpinionesDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Clientes> Clientes { get; set; }

    public virtual DbSet<FuenteDatos> FuenteDatos { get; set; }

    public virtual DbSet<Opiniones> Opiniones { get; set; }

    public virtual DbSet<Productos> Productos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Clientes>(entity =>
        {
            entity.HasKey(e => e.IdCliente).HasName("Pk_cliente");

            entity.ToTable("clientes");

            entity.HasIndex(e => e.Email, "UQ_Clientes_Email").IsUnique();

            entity.Property(e => e.IdCliente).ValueGeneratedNever();
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("email");
            entity.Property(e => e.Nombre)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("nombre");
        });

        modelBuilder.Entity<FuenteDatos>(entity =>
        {
            entity.HasKey(e => e.Idfuente).HasName("Pk_fuentedatos");

            entity.ToTable("fuenteDatos");

            entity.Property(e => e.Idfuente)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Fechacarga).HasColumnName("fechacarga");
            entity.Property(e => e.Tipofuente)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("tipofuente");
        });

        modelBuilder.Entity<Opiniones>(entity =>
        {
            entity.HasKey(e => e.IdOpinion);

            entity.HasIndex(e => e.IdCliente, "IX_Opiniones_Cliente");

            entity.HasIndex(e => new { e.IdProducto, e.Fecha }, "IX_Opiniones_Producto_Fecha");

            entity.HasIndex(e => e.CodigoOrigen, "UQ_Opiniones_CodigoOrigen").IsUnique();

            entity.Property(e => e.Clasificacion)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CodigoOrigen)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Comentario)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Fuente)
                .HasMaxLength(30)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Opiniones)
                .HasForeignKey(d => d.IdCliente)
                .HasConstraintName("FK_Opiniones_Clientes");

            entity.HasOne(d => d.IdProductoNavigation).WithMany(p => p.Opiniones)
                .HasForeignKey(d => d.IdProducto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Opiniones_Productos");
        });

        modelBuilder.Entity<Productos>(entity =>
        {
            entity.HasKey(e => e.Idproducto).HasName("Pk_productos");

            entity.ToTable("productos");

            entity.Property(e => e.Idproducto).ValueGeneratedNever();
            entity.Property(e => e.Categoria)
                .HasMaxLength(55)
                .IsUnicode(false)
                .HasColumnName("categoria");
            entity.Property(e => e.Nombre)
                .HasMaxLength(150)
                .IsUnicode(false)
                .HasColumnName("nombre");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

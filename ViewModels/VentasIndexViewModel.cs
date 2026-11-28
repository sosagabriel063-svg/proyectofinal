using Inventario.Models;

namespace Inventario.ViewModels;

public class VentasIndexViewModel
{
    // ---- Configuración ----
    public PerfilEmpresaViewModel Perfil { get; set; } = new();
    public SecuenciaNcfViewModel NuevaSecuencia { get; set; } = new();
    public ClienteViewModel NuevoCliente { get; set; } = new();
    public VendedorViewModel NuevoVendedor { get; set; } = new();

    public List<SecuenciaNcf> Secuencias { get; set; } = new();
    public List<Cliente> Clientes { get; set; } = new();
    public List<Vendedor> Vendedores { get; set; } = new();

    // ---- Facturas ----
    public List<Venta> Ventas { get; set; } = new();

    // ---- Mensajes y paneles abiertos ----
    public List<string> ErroresPerfil { get; set; } = new();
    public List<string> ErroresSecuencia { get; set; } = new();
    public List<string> ErroresCliente { get; set; } = new();
    public List<string> ErroresVendedor { get; set; } = new();

    public bool PerfilCompleto { get; set; }
    public bool AbrirPerfil { get; set; }
    public bool AbrirSecuencias { get; set; }
    public bool AbrirClientes { get; set; }
    public bool AbrirVendedores { get; set; }

    // ---- Calculados para la pantalla de venta ----
    public List<SecuenciaNcf> SecuenciasVigentes { get; set; } = new();
    public List<Vendedor> VendedoresActivos => Vendedores.Where(v => v.Activo).ToList();
    public List<Cliente> ClientesActivos => Clientes.Where(c => c.Activo).ToList();

    public bool ListoParaVender => PerfilCompleto && VendedoresActivos.Count > 0 && SecuenciasVigentes.Count > 0;
}

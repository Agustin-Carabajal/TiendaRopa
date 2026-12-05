using System.ComponentModel.DataAnnotations;

namespace TiendaRopa.Shared.ENUM;

public enum EstadoEnvio
{
    [Display(Name = "En preparación")]
    EnPreparacion,

    [Display(Name = "En camino")]
    EnCamino,

    [Display(Name = "Entregado")]
    Entregado,

    [Display(Name = "Demorado")]
    Demorado,

    [Display(Name = "Cancelado")]
    Cancelado,

    [Display(Name = "Reprogramar")]
    Reprogramar
}

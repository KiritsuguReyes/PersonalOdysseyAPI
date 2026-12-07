using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Notificaciones.Models;

public class FiltroNotificacionesModel : ConsultaPaginadaModel
{
    public bool SoloNoLeidas { get; set; }
}

public class NotificacionModel
{
    public int NotificacionId { get; set; }
    public int ReservaId { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public DateTime EnviadaEn { get; set; }
    public DateTime? LeidaEn { get; set; }
}

/// <summary>
/// Página de avisos con el contador de la campanita.
/// </summary>
public class NotificacionesPaginaModel : PaginaModel<NotificacionModel>
{
    public int NoLeidas { get; set; }
}

public class LecturaMasivaModel
{
    public int CantidadActualizada { get; set; }
    public int NoLeidas { get; set; }
}

using System.Text.Json.Serialization;

namespace InegiDashboard.Models;

/// <summary>
/// Respuesta raíz del endpoint de INDICADORES del INEGI.
/// </summary>
public sealed class InegiIndicatorResponse
{
    [JsonPropertyName("Series")]
    public List<IndicatorSeries> Series { get; set; } = [];
}

/// <summary>
/// Datos de series de tiempo para un solo indicador tal como los devuelve el INEGI.
/// Nota: El *nombre* del indicador NO se incluye aquí; se obtiene únicamente
/// desde el endpoint de metadatos (CL_INDICATOR).
/// </summary>
public sealed class IndicatorSeries
{
    [JsonPropertyName("INDICADOR")]
    public string Indicador { get; set; } = string.Empty;

    [JsonPropertyName("FREQ")]
    public string Frecuencia { get; set; } = string.Empty;

    [JsonPropertyName("LASTUPDATE")]
    public string? UltimaActualizacion { get; set; }

    /// <summary>
    /// El nombre real del campo en el JSON del INEGI es "OBSERVATIONS".
    /// Cada entrada usa "TIME_PERIOD" para el periodo y "OBS_VALUE" para el valor.
    /// </summary>
    [JsonPropertyName("OBSERVATIONS")]
    public List<Observation> Observaciones { get; set; } = [];
}

/// <summary>
/// Una observación individual (periodo + valor) dentro de una serie.
/// </summary>
public sealed class Observation
{
    /// <summary>El campo real en el JSON del INEGI es "TIME_PERIOD" (no "PERIODO").</summary>
    [JsonPropertyName("TIME_PERIOD")]
    public string Periodo { get; set; } = string.Empty;

    [JsonPropertyName("OBS_VALUE")]
    public string Valor { get; set; } = string.Empty;
}

/// <summary>
/// Respuesta raíz del endpoint de catálogos del INEGI (CL_INDICATOR).
/// Proporciona los nombres legibles para los IDs de los indicadores.
/// </summary>
public sealed class InegiMetadataResponse
{
    [JsonPropertyName("CODE")]
    public List<IndicatorCode> Codes { get; set; } = [];
}

/// <summary>
/// Mapea un ID de indicador con su descripción legible.
/// Nota: El JSON usa "value" en minúsculas — manejado por PropertyNameCaseInsensitive.
/// </summary>
public sealed class IndicatorCode
{
    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    [JsonPropertyName("Description")]
    public string Description { get; set; } = string.Empty;
}

// ─── DTOs de Aplicación (devueltos al frontend) ─────────────────────────────

/// <summary>
/// Datos de indicador enriquecidos: combina los valores (INDICATOR) con los nombres (CL_INDICATOR).
/// </summary>
public sealed class IndicatorDto
{
    public string Id { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Frecuencia { get; set; } = string.Empty;
    public string? UltimaActualizacion { get; set; }
    public List<ObservationDto> Observaciones { get; set; } = [];
    public double? UltimoValor { get; set; }
    public string? UltimoPeriodo { get; set; }
}

public sealed class ObservationDto
{
    public string Periodo { get; set; } = string.Empty;
    public double? Valor { get; set; }
}

public sealed class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

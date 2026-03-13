using InegiDashboard.Models;

namespace InegiDashboard.Services;

/// <summary>
/// Contrato para todas las operaciones de indicadores del BIE (Banco de Información Económica) del INEGI.
/// Abstraer esto detrás de una interfaz facilita las pruebas unitarias mediante el uso de Mocks.
/// </summary>
public interface IInegiService
{
    /// <summary>
    /// Recupera los valores crudos de series de tiempo para uno o más indicadores.
    /// Llamada: /INDICATOR/{indicadores}/es/{estado}/true/BISE/2.0/{token}?type=json
    /// </summary>
    /// <param name="indicators">IDs de indicadores separados por comas, ej. "1002000038,6207019009"</param>
    /// <param name="state">Código geográfico del INEGI — "00" para nivel nacional.</param>
    Task<InegiIndicatorResponse?> GetIndicatorValuesAsync(string indicators, string state = "00");

    /// <summary>
    /// Recupera los nombres de visualización y descripciones de los indicadores.
    /// Llamada: /CL_INDICATOR/{indicadores}/es/BISE/2.0/{token}?type=json
    /// </summary>
    /// <param name="indicators">IDs de indicadores separados por comas.</param>
    Task<InegiMetadataResponse?> GetIndicatorMetadataAsync(string indicators);

    /// <summary>
    /// Combina ambas llamadas en paralelo y devuelve DTOs enriquecidos listos para el frontend.
    /// Es el método de alto nivel que consume el controlador.
    /// </summary>
    /// <param name="indicators">IDs de indicadores separados por comas.</param>
    /// <param name="state">Código geográfico del INEGI — "00" para nivel nacional.</param>
    Task<List<IndicatorDto>> GetCombinedDataAsync(string indicators, string state = "00");

    /// <summary>
    /// Devuelve la cadena JSON cruda directamente desde el endpoint INDICATOR del INEGI.
    /// Utilizado para depuración — revela los nombres reales de los campos en la respuesta.
    /// </summary>
    Task<string> GetRawIndicatorResponseAsync(string indicators, string state = "00");
}
using InegiDashboard.Models;
using InegiDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace InegiDashboard.Controllers;

/// <summary>
/// Expone los datos de indicadores económicos del INEGI al frontend.
/// Actúa como una fachada delgada (Thin Facade) sobre <see cref="IInegiService"/>,
/// manteniendo los controladores libres de lógica de negocio.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class InegiController : ControllerBase
{
// Indicadores por defecto especificados en los requerimientos del proyecto
    private const string DefaultIndicators = "6207129061,1002000038,6207019009";

    private readonly IInegiService _inegiService;
    private readonly ILogger<InegiController> _logger;

    public InegiController(IInegiService inegiService, ILogger<InegiController> logger)
    {
        _inegiService = inegiService;
        _logger       = logger;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/inegi/indicators
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna los valores de series de tiempo y metadatos combinados para los indicadores solicitados.
    /// Es el endpoint principal consumido por el dashboard del frontend.
    /// </summary>
    /// <param name="indicators">
    ///   IDs de indicadores del INEGI separados por comas.
    ///   Por defecto usa los tres indicadores principales del proyecto.
    /// </param>
    /// <param name="state">
    ///   Código geográfico del INEGI. "00" = Nivel Nacional.
    ///   Use códigos de dos dígitos para estados individuales (01–32).
    /// </param>
    [HttpGet("indicators")]
    [ProducesResponseType(typeof(ApiResponse<List<IndicatorDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetIndicators(
        [FromQuery] string indicators = DefaultIndicators,
        [FromQuery] string state      = "00")
    {
        _logger.LogInformation(
            "GET /api/inegi/indicators — indicators={Indicators}, state={State}",
            indicators, state);

        try
        {
            var data = await _inegiService.GetCombinedDataAsync(indicators, state);

            return Ok(new ApiResponse<List<IndicatorDto>>
            {
                Success = true,
                Data    = data
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching combined indicators from INEGI");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ApiResponse<object>
                {
                    Success = false,
                    Error   = "Failed to retrieve indicator data. Please try again later."
                });
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/inegi/indicators/values
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna observaciones crudas de series de tiempo (sin enriquecimiento de metadatos).
    /// Útil para depuración o integraciones ligeras.
    /// </summary>
    [HttpGet("indicators/values")]
    [ProducesResponseType(typeof(ApiResponse<InegiIndicatorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetValues(
        [FromQuery] string indicators = DefaultIndicators,
        [FromQuery] string state      = "00")
    {
        try
        {
            var data = await _inegiService.GetIndicatorValuesAsync(indicators, state);
            return Ok(new ApiResponse<InegiIndicatorResponse> { Success = true, Data = data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching raw indicator values from INEGI");
            return StatusCode(500, new ApiResponse<object> { Success = false, Error = ex.Message });
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // GET /api/inegi/indicators/metadata
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Retorna únicamente las entradas del catálogo CL_INDICATOR (mapeo ID → descripción).
    /// </summary>
    [HttpGet("indicators/metadata")]
    [ProducesResponseType(typeof(ApiResponse<InegiMetadataResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetMetadata(
        [FromQuery] string indicators = DefaultIndicators)
    {
        try
        {
            var data = await _inegiService.GetIndicatorMetadataAsync(indicators);
            return Ok(new ApiResponse<InegiMetadataResponse> { Success = true, Data = data });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching indicator metadata from INEGI");
            return StatusCode(500, new ApiResponse<object> { Success = false, Error = ex.Message });
        }
    }
}

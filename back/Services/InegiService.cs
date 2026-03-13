using System.Text.Json;
using InegiDashboard.Models;

namespace InegiDashboard.Services;

/// <summary>
/// Se comunica con la REST API de INEGI BIE 2.0 y mapea los resultados a DTOs de la aplicación.
/// </summary>
public sealed class InegiService : IInegiService
{
    private readonly HttpClient _httpClient;
    private readonly string _token;
    private readonly string _baseUrl;
    private readonly ILogger<InegiService> _logger;

    // Configuración compartida para la deserialización de JSON
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public InegiService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<InegiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        // Recupera la configuración desde appsettings.json
        var section = configuration.GetSection("Inegi");
        _token   = section["Token"]   ?? throw new InvalidOperationException("Inegi:Token no está configurado.");
        _baseUrl = section["BaseUrl"] ?? throw new InvalidOperationException("Inegi:BaseUrl no está configurado.");
    }

    /// <inheritdoc />
    public async Task<InegiIndicatorResponse?> GetIndicatorValuesAsync(
        string indicators, string state = "00")
    {
        var url = $"{_baseUrl}/INDICATOR/{indicators}/es/{state}/true/BISE/2.0/{_token}?type=json";
        _logger.LogInformation("Obteniendo valores de INDICADORES — ids: {Indicators}, estado: {State}", indicators, state);
        return await GetAndDeserializeAsync<InegiIndicatorResponse>(url);
    }

    /// <inheritdoc />
    public async Task<InegiMetadataResponse?> GetIndicatorMetadataAsync(string indicators)
    {
        var url = $"{_baseUrl}/CL_INDICATOR/{indicators}/es/BISE/2.0/{_token}?type=json";
        _logger.LogInformation("Obteniendo metadatos CL_INDICATOR — ids: {Indicators}", indicators);
        return await GetAndDeserializeAsync<InegiMetadataResponse>(url);
    }

    /// <inheritdoc />
    public async Task<List<IndicatorDto>> GetCombinedDataAsync(
        string indicators, string state = "00")
    {
        // Iniciamos ambas peticiones en paralelo para optimizar el rendimiento
        var valuesTask   = GetIndicatorValuesAsync(indicators, state);
        var metadataTask = GetIndicatorMetadataAsync(indicators);

        // Esperamos a que ambas terminen
        await Task.WhenAll(valuesTask, metadataTask);

        var valuesResponse   = valuesTask.Result;
        var metadataResponse = metadataTask.Result;

        if (valuesResponse?.Series is null or { Count: 0 })
            return [];

        // Creamos un diccionario para búsqueda rápida de nombres de indicadores (O(1))
        var descriptions = metadataResponse?.Codes
            .ToDictionary(c => c.Value, c => c.Description, StringComparer.OrdinalIgnoreCase)
            ?? [];

        // Mapeamos cada serie del INEGI a nuestro DTO simplificado
        return valuesResponse.Series
            .Select(series => MapToDto(series, descriptions))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<string> GetRawIndicatorResponseAsync(string indicators, string state = "00")
    {
        var url = $"{_baseUrl}/INDICATOR/{indicators}/es/{state}/true/BISE/2.0/{_token}?type=json";
        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    // ─── Helpers Privados ─────────────────────────────────────────────────────

    /// <summary>
    /// Maneja la llamada HTTP, asegura el éxito de la respuesta y deserializa el JSON.
    /// </summary>
    private async Task<T?> GetAndDeserializeAsync<T>(string url)
    {
        try
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode(); // Lanza excepción si hay error (404, 500, etc.)
            
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(content, JsonOptions);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de HTTP al llamar al API de INEGI. URL: {Url}", url);
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error al deserializar JSON de INEGI. URL: {Url}", url);
            throw;
        }
    }

    /// <summary>
    /// Transforma una serie cruda del INEGI y sus nombres en un IndicatorDto listo para el Frontend.
    /// </summary>
    private static IndicatorDto MapToDto(
        IndicatorSeries series,
        Dictionary<string, string> descriptions)
    {
        // Transformamos observaciones: parseamos el valor string a double (manejando el formato de punto decimal)
        var observations = series.Observaciones
            .Select(obs => new ObservationDto
            {
                Periodo = obs.Periodo,
                Valor   = double.TryParse(obs.Valor,
                              System.Globalization.NumberStyles.Any,
                              System.Globalization.CultureInfo.InvariantCulture,
                              out var parsed) ? parsed : null
            })
            .OrderBy(o => o.Periodo)
            .ToList();

        // Identificamos el valor más reciente para el resumen del Dashboard
        var latest = observations.LastOrDefault(o => o.Valor.HasValue);

        descriptions.TryGetValue(series.Indicador, out var nombre);

        return new IndicatorDto
        {
            Id                  = series.Indicador,
            Nombre              = nombre ?? series.Indicador,
            Frecuencia          = series.Frecuencia,
            UltimaActualizacion = series.UltimaActualizacion,
            Observaciones       = observations,
            UltimoValor         = latest?.Valor,
            UltimoPeriodo       = latest?.Periodo
        };
    }
}
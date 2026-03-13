# INFONAVIT — Dashboard de Indicadores Económicos

> Dashboard full-stack que consume la API del Banco de Información Económica (BIE 2.0) del INEGI para estimar el universo de prospectos de crédito hipotecario INFONAVIT en México, segmentado por rango de edad y nivel de bienestar económico.

---

## Índice

1. [Descripción del Proyecto](#descripción-del-proyecto)
2. [Arquitectura del Sistema](#arquitectura-del-sistema)
3. [Estructura de Carpetas](#estructura-de-carpetas)
4. [Backend — .NET 9 Web API](#backend--net-9-web-api)
5. [Frontend — Quasar + Vue 3](#frontend--quasar--vue-3)
6. [Indicadores INEGI Utilizados](#indicadores-inegi-utilizados)
7. [Flujo de Datos](#flujo-de-datos)
8. [Instalación y Ejecución](#instalación-y-ejecución)
9. [Variables de Configuración](#variables-de-configuración)
10. [Decisiones de Diseño Clave](#decisiones-de-diseño-clave)

---

## Descripción del Proyecto

El sistema responde a una necesidad de **Analítica Avanzada** de INFONAVIT: cuantificar cuántas personas en México tienen edad y condición económica favorable para adquirir un crédito hipotecario.

**Fórmula de estimación de prospectos efectivos:**

```
Prospectos Efectivos = Población (20–34 años) × % No pobre / No vulnerable
```

Los datos provienen de dos fuentes del INEGI:
- **Censo de Población y Vivienda 2020** — conteos por grupo de edad (indicadores `1002000070`, `1002000073`, `1002000076`)
- **CONEVAL vía INEGI BIE** — porcentaje de población no pobre y no vulnerable por entidad (`8999998764`)

---

## Arquitectura del Sistema

```
┌─────────────────────────────────────────────────────────┐
│                    Navegador (Cliente)                  │
│              Quasar Framework v2 / Vue 3                │
│         localhost:9000  (quasar dev)                    │
└───────────────────┬─────────────────────────────────────┘
                    │  HTTP  (Axios · puerto 9000→5000)
                    ▼
┌─────────────────────────────────────────────────────────┐
│               Backend — .NET 9 Web API                  │
│          localhost:5000  (dotnet run)                   │
│                                                         │
│  InegiController  →  IInegiService  →  InegiService     │
│       (fachada)          (contrato)       (HTTP proxy)  │
└───────────────────┬─────────────────────────────────────┘
                    │  HTTPS  (HttpClient tipado)
                    ▼
┌─────────────────────────────────────────────────────────┐
│       INEGI BIE 2.0 REST API  (datos reales)            │
│   inegi.org.mx/app/api/indicadores/desarrolladores/…   │
│                                                         │
│  /INDICATOR/{ids}/{lang}/{state}/…/{token}?type=json    │
│  /CL_INDICATOR/{ids}/{lang}/…/{token}?type=json         │
└─────────────────────────────────────────────────────────┘
```

**Principio central**: el backend actúa como **proxy delgado** (*thin proxy*). No almacena datos ni aplica lógica de negocio compleja — su único propósito es proteger el token de INEGI, resolver CORS y normalizar el JSON del INEGI a un contrato estable para el frontend.

---

## Estructura de Carpetas

```
INEGI/
├── Back/                          # Backend .NET 9
│   ├── Controllers/
│   │   └── InegiController.cs     # 3 endpoints REST documentados
│   ├── Models/
│   │   └── InegiModels.cs         # DTOs, modelos INEGI y ApiResponse<T>
│   ├── Services/
│   │   ├── IInegiService.cs       # Interfaz (contrato) del servicio
│   │   └── InegiService.cs        # Implementación: llamadas HTTP al INEGI
│   ├── Program.cs                 # Composición raíz: DI, CORS, Swagger
│   ├── appsettings.example.json   # Plantilla segura para configuración
│   └── Back.csproj                # .NET 9, Swashbuckle 6.8
│
├── Front/                         # Frontend Quasar v2 / Vue 3
│   ├── src/
│   │   ├── boot/
│   │   │   └── axios.js           # Instancia Axios con baseURL del backend
│   │   ├── services/
│   │   │   └── api.js             # Capa de servicio: inegiApi.*
│   │   ├── layouts/
│   │   │   └── MainLayout.vue     # Header rojo INFONAVIT + footer gris
│   │   ├── pages/
│   │   │   └── Dashboard.vue      # Página principal: estado, cálculos, layout
│   │   └── components/
│   │       ├── StatsCards.vue     # KPIs y tarjetas por grupo de edad
│   │       ├── IndicatorChart.vue # Gráfico de dona (Chart.js) por edad
│   │       ├── MexicoMap.vue      # Mapa coroplético interactivo (Leaflet)
│   │       └── StateComparisonChart.vue  # Ranking estatal de bienestar
│   ├── quasar.config.js           # Paleta INFONAVIT, dark: false
│   └── package.json
│
├── .gitignore                     # Excluye bin/, obj/, node_modules/, tokens
└── README.md
```

---

## Backend — .NET 9 Web API

### `Program.cs` — Composición Raíz

Registra tres servicios clave siguiendo el patrón de **Inyección de Dependencias** de ASP.NET Core:

```csharp
// HttpClient Tipado: gestiona ciclo de vida de sockets, timeout de 30 s
builder.Services.AddHttpClient<IInegiService, InegiService>(client =>
    client.Timeout = TimeSpan.FromSeconds(30));

// CORS: permite peticiones desde Quasar (9000) y Vite (3000)
policy.WithOrigins("http://localhost:9000", "http://localhost:3000")
      .AllowAnyHeader().AllowAnyMethod();
```

### `InegiController.cs` — API REST

| Endpoint | Parámetros | Descripción |
|---|---|---|
| `GET /api/inegi/indicators` | `indicators`, `state` | **Principal**: datos + metadatos combinados |
| `GET /api/inegi/indicators/values` | `indicators`, `state` | Series de tiempo crudas |
| `GET /api/inegi/indicators/metadata` | `indicators` | Solo catálogo CL_INDICATOR |

El controlador es una **fachada delgada**: delega toda la lógica a `IInegiService` y envuelve la respuesta en `ApiResponse<T>`.

Swagger disponible en: `http://localhost:5000/swagger`

### `InegiService.cs` — Patrón Proxy + Paralelismo

El método principal lanza **dos peticiones HTTP en paralelo** usando `Task.WhenAll`:

```csharp
public async Task<List<IndicatorDto>> GetCombinedDataAsync(string indicators, string state)
{
    // Ambas peticiones al INEGI se ejecutan en paralelo
    var valuesTask   = GetIndicatorValuesAsync(indicators, state);   // /INDICATOR/...
    var metadataTask = GetIndicatorMetadataAsync(indicators);        // /CL_INDICATOR/...

    await Task.WhenAll(valuesTask, metadataTask);

    // Unión: O(1) por lookup con Dictionary<indicatorId, nombre>
    var descriptions = metadataResponse.Codes
        .ToDictionary(c => c.Value, c => c.Description);

    return valuesResponse.Series
        .Select(series => MapToDto(series, descriptions))
        .ToList();
}
```

**Parsing de valores**: usa `CultureInfo.InvariantCulture` para convertir el string `"OBS_VALUE"` del INEGI a `double?`, manejando correctamente el punto decimal internacional.

### `InegiModels.cs` — Mapeo de JSON

El JSON del INEGI usa nombres de campo en mayúsculas que difieren de las convenciones de C#. Se resuelve con `[JsonPropertyName]`:

```csharp
// JSON del INEGI:  { "OBSERVATIONS": [ { "TIME_PERIOD": "2020", "OBS_VALUE": "12345.6" } ] }
[JsonPropertyName("OBSERVATIONS")]
public List<Observation> Observaciones { get; set; } = [];

[JsonPropertyName("TIME_PERIOD")]
public string Periodo { get; set; } = string.Empty;

[JsonPropertyName("OBS_VALUE")]
public string Valor { get; set; } = string.Empty;
```

**`ApiResponse<T>`** — sobre estándar devuelto al frontend:

```csharp
public sealed class ApiResponse<T>
{
    public bool     Success   { get; set; }
    public T?       Data      { get; set; }
    public string?  Error     { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
```

---

## Frontend — Quasar + Vue 3

### `src/services/api.js` — Capa de Servicio

Centraliza todos los endpoints en un único objeto `inegiApi`, desacoplando los componentes de los detalles HTTP:

```javascript
export const inegiApi = {
  getIndicators (indicators, state = '00') {
    return api.get('/api/inegi/indicators', { params: { indicators, state } })
  },
  // ...
}
```

### `Dashboard.vue` — Estado Global y Cálculos

Es la única página del dashboard. Gestiona el estado global y realiza los cálculos de negocio:

**Indicadores activos:**
```javascript
const DEFAULT_INDICATORS = '1002000070,1002000073,1002000076,8999998764'
const POPULATION_IDS = new Set(['1002000070', '1002000073', '1002000076'])
```

**Separación de tipos** — evita mezclar unidades (conteo vs porcentaje):
```javascript
const enrichedIndicators = computed(() =>
  indicators.value.map(ind => ({
    ...ind,
    nombre: AGE_SHORT[ind.id] || ind.nombre,
    type:   POPULATION_IDS.has(ind.id) ? 'population' : 'percentage'
  }))
)
```

**Fórmula central:**
```javascript
const effectiveProspects = computed(() =>
  totalProspects.value * (noPobreVulnerablePct.value / 100)
)
```

El cambio de estado (`selectedState`) dispara automáticamente `fetchData()` via `watch`.

### `StatsCards.vue` — KPIs

Recibe `indicators[]` con el campo `type` añadido por Dashboard y renderiza:
1. **Tarjeta hero** — total de prospectos potenciales (20–34 años)
2. **Tarjeta efectivos** — total × % no pobre
3. **3 tarjetas por grupo de edad** — con barra de progreso y cálculo de efectivos por grupo
4. **Tarjeta contextual** — indicador `8999998764` con `q-circular-progress`

### `IndicatorChart.vue` — Gráfico de Dona

Usa **Chart.js v4** con imports tree-shaken. Implementa un **plugin personalizado** para dibujar el total en el centro del anillo:

```javascript
const centerLabelPlugin = {
  id: 'centerLabel',
  afterDraw (chart) {
    const total = chart.data.datasets[0].data.reduce((a, b) => a + (b || 0), 0)
    const label = total.toLocaleString('es-MX', { notation: 'compact' })
    ctx.fillText(label, cx, cy - 12)  // Número en rojo INFONAVIT
    ctx.fillText('prospectos', cx, cy + 14)
  }
}
Chart.register(centerLabelPlugin)
```

**Requerimiento crítico de Chart.js**: el contenedor padre necesita `height` explícito y el chart debe tener `maintainAspectRatio: false`.

### `MexicoMap.vue` — Mapa Coroplético

- **Leaflet** cargado con `import()` dinámico (evita errores SSR)
- GeoJSON con **3 URLs de respaldo** + `AbortController` de 12 s por timeout
- 32 llamadas en **lotes de 6** para no saturar el API del INEGI
- Escala de color: degradado de rojo INFONAVIT (`#FFEBEE` → `#B71C1C`)
- Evento `update:selectedState` sincronizado con el `q-select` del Dashboard

```javascript
async function fetchWithTimeout (url, ms = 12000) {
  const ctrl = new AbortController()
  const timer = setTimeout(() => ctrl.abort(), ms)
  try {
    const res = await fetch(url, { signal: ctrl.signal })
    return await res.json()
  } finally {
    clearTimeout(timer)
  }
}
```

### `StateComparisonChart.vue` — Ranking Estatal

Carga los 32 estados en paralelo (lotes de 6) y renderiza un gráfico de barras horizontales ordenado por porcentaje de bienestar.

**Renderizado incremental** — muestra datos conforme llegan:
```javascript
// Cada lote actualiza stateValues y llama render()
if (hasData.value) render()
```

**Fix crítico aplicado**: `await nextTick()` antes de crear la instancia de Chart.js, para garantizar que el `<canvas>` esté montado en el DOM cuando la visibilidad del elemento cambia via `v-if`/`v-else`.

```javascript
async function render () {
  await nextTick()          // Esperar a que Vue actualice el DOM
  if (!canvasRef.value || !hasData.value) return
  chartInst?.destroy()
  chartInst = new Chart(canvasRef.value, { ... })
}
```

---

## Indicadores INEGI Utilizados

| ID | Descripción | Fuente | Unidad |
|---|---|---|---|
| `1002000070` | Población de 20 a 24 años | Censo 2020 | Personas |
| `1002000073` | Población de 25 a 29 años | Censo 2020 | Personas |
| `1002000076` | Población de 30 a 34 años | Censo 2020 | Personas |
| `8999998764` | Población no pobre y no vulnerable | CONEVAL vía BIE | Porcentaje |

**URLs del API INEGI BIE 2.0:**
```
# Valores + series de tiempo
GET .../INDICATOR/{ids}/es/{stateCode}/true/BISE/2.0/{token}?type=json

# Metadatos (nombres de indicadores)
GET .../CL_INDICATOR/{ids}/es/BISE/2.0/{token}?type=json
```

Códigos geográficos: `00` = Nacional, `01`–`32` = entidades federativas.

---

## Flujo de Datos

```
onMounted (Dashboard.vue)
    │
    ▼
inegiApi.getIndicators('1002000070,1002000073,1002000076,8999998764', '00')
    │
    ▼
GET /api/inegi/indicators?indicators=...&state=00
    │
    ├──► Task.WhenAll([
    │       GET /INDICATOR/{ids}/es/00/…     ← valores numéricos
    │       GET /CL_INDICATOR/{ids}/es/…     ← nombres de indicadores
    │    ])
    │
    ▼
InegiService.MapToDto()  ← une valores + nombres + parsea double
    │
    ▼
ApiResponse<List<IndicatorDto>>  → frontend
    │
    ▼
enrichedIndicators (computed)  ← añade type: 'population' | 'percentage'
    │
    ├──► StatsCards       (todos los indicadores enriquecidos)
    ├──► IndicatorChart   (solo type === 'population')
    └──► MexicoMap        (solo type === 'population')

StateComparisonChart (independiente: hace sus propias 32 llamadas por estado)
```

---

## Instalación y Ejecución

### Requisitos Previos

| Herramienta | Versión mínima |
|---|---|
| .NET SDK | 9.0 |
| Node.js | 18 LTS |
| npm | 9+ |

### 1. Clonar el repositorio

```bash
git clone https://github.com/kosmolovacodev/INEGI-Dashboard.git
cd INEGI-Dashboard
```

### 2. Configurar el Backend

```bash
cd Back

# Copiar la plantilla de configuración
cp appsettings.example.json appsettings.json

# Editar appsettings.json y reemplazar YOUR_INEGI_TOKEN_HERE con tu token real
# Obtén tu token gratuito en: https://www.inegi.org.mx/app/api/denue/v1/tokenVerify.aspx
```

Contenido de `appsettings.json` (ya tiene la URL base correcta, solo cambia el token):
```json
{
  "Inegi": {
    "Token": "TU_TOKEN_AQUI",
    "BaseUrl": "https://www.inegi.org.mx/app/api/indicadores/desarrolladores/jsonxml"
  }
}
```

```bash
# Instalar dependencias y levantar
dotnet restore
dotnet run
# Servidor disponible en: http://localhost:5000
# Swagger en:             http://localhost:5000/swagger
```

### 3. Configurar el Frontend

```bash
cd ../Front

# Instalar dependencias
npm install

# Levantar en modo desarrollo
npx quasar dev
# App disponible en: http://localhost:9000
```

### Verificación Rápida

```bash
# Comprobar que el backend responde correctamente:
curl "http://localhost:5000/api/inegi/indicators?indicators=1002000070&state=00"

# Respuesta esperada:
# { "success": true, "data": [ { "id": "1002000070", "ultimoValor": 10743420, ... } ] }
```

---

## Variables de Configuración

### Backend (`Back/appsettings.json`)

| Clave | Descripción | Dónde obtenerlo |
|---|---|---|
| `Inegi:Token` | Token de autenticación del API BIE 2.0 | [Portal de desarrolladores INEGI](https://www.inegi.org.mx/app/api/indicadores/manual/) |
| `Inegi:BaseUrl` | URL base del API (no cambiar) | Fijo en el ejemplo |

> `appsettings.json` está en `.gitignore` — **nunca se sube al repositorio**.

### Frontend (`Front/.env`)

El frontend no requiere variables de entorno para desarrollo local. El archivo `boot/axios.js` apunta a `http://localhost:5000` por defecto.

---

## Decisiones de Diseño Clave

### Separación `population` vs `percentage`
Los 4 indicadores tienen unidades distintas (personas vs porcentaje). Se añade el campo `type` en el frontend al momento del enriquecimiento para evitar sumar o graficar unidades incompatibles.

### Proxy Thin en el Backend
El token del INEGI nunca sale del servidor. El frontend solo conoce la URL del backend local, no la del INEGI ni el token.

### Paralelismo con `Task.WhenAll`
Las dos llamadas al INEGI (valores y metadatos) son independientes. Ejecutarlas en paralelo reduce la latencia de respuesta a la mitad aproximadamente.

### Renderizado Incremental del Mapa Estatal
Las 32 llamadas al API del INEGI se agrupan en lotes de 6 (`Promise.allSettled`). Cada lote que completa actualiza el gráfico en pantalla, dando feedback visual progresivo en lugar de esperar el resultado completo.

### `nextTick()` antes de Chart.js
Cuando la visibilidad del `<canvas>` está controlada por `v-if`/`v-else`, Vue actualiza el DOM de forma asíncrona. Llamar `new Chart(canvasRef.value, ...)` sin esperar al siguiente ciclo resulta en un canvas `null`. La solución es `await nextTick()` al inicio de `render()`.

### Paleta de Color INFONAVIT
| Variable | Hex | Uso |
|---|---|---|
| Rojo principal | `#dd0528` | Header, KPIs, bordes activos, barras seleccionadas |
| Rojo oscuro | `#a8001c` | Bordes de elementos activos |
| Gris | `#333333` | Textos secundarios, ejes de gráficos |
| Blanco | `#FFFFFF` | Fondos, texto sobre fondo rojo |

---

*Datos proporcionados por INEGI — Banco de Información Económica (BIE) API v2.0*

using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Ape04.WinForms.Api.Configuracion;
using Ape04.WinForms.Api.Sesion;

namespace Ape04.WinForms.Api.Http;

/// <summary>
/// Único punto de comunicación HTTP con NGINX. Los formularios nunca crean
/// HttpClient ni leen cabeceras: usan los servicios, que usan esta clase.
/// - Timeout de 10 s por petición, con cancelación.
/// - Respuestas decodificadas como UTF-8.
/// - Lector de errores tolerante.
/// - Evento SesionExpirada ante un 401 en peticiones autenticadas.
/// </summary>
public sealed class ApiClient : IDisposable
{
    private readonly HttpClient _http;
    private readonly SesionUsuario _sesion;

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public Uri BaseUrl { get; }

    /// <summary>Se dispara (en el hilo de la llamada) cuando el servidor rechaza el token.</summary>
    public event EventHandler<ErrorApi>? SesionExpirada;

    public ApiClient(ApiConfig config, SesionUsuario sesion)
    {
        BaseUrl = config.BaseUrl;
        _sesion = sesion;
        _http = new HttpClient
        {
            BaseAddress = config.BaseUrl,
            Timeout = Timeout.InfiniteTimeSpan // se controla por petición con CancellationToken
        };
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/problem+json"));
    }

    public Task<Resultado<T>> GetAsync<T>(string ruta, CancellationToken ct = default) =>
        EnviarAsync<T>(() => new HttpRequestMessage(HttpMethod.Get, ruta), autenticada: true, esLogin: false, ct);

    public Task<Resultado<T>> PostJsonAsync<T>(string ruta, object cuerpo, CancellationToken ct = default) =>
        EnviarAsync<T>(() => new HttpRequestMessage(HttpMethod.Post, ruta)
        {
            Content = new StringContent(JsonSerializer.Serialize(cuerpo, Json), Encoding.UTF8, "application/json")
        }, autenticada: true, esLogin: false, ct);

    /// <summary>Login: x-www-form-urlencoded y SIN cabecera Authorization (NGINX inyecta el Basic del cliente).</summary>
    public Task<Resultado<T>> PostFormSinTokenAsync<T>(string ruta, IDictionary<string, string> campos, CancellationToken ct = default) =>
        EnviarAsync<T>(() => new HttpRequestMessage(HttpMethod.Post, ruta)
        {
            Content = new FormUrlEncodedContent(campos)
        }, autenticada: false, esLogin: true, ct);

    private async Task<Resultado<T>> EnviarAsync<T>(Func<HttpRequestMessage> crear, bool autenticada, bool esLogin, CancellationToken ct)
    {
        using var peticion = crear();
        var metodo = peticion.Method.Method;
        var ruta = peticion.RequestUri?.OriginalString;

        if (autenticada)
        {
            var token = _sesion.Token;
            if (token is null)
            {
                var vencida = LectorErrores.Leer(401, null, metodo, ruta);
                SesionExpirada?.Invoke(this, vencida);
                return Resultado<T>.Falla(vencida);
            }
            peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var limite = new CancellationTokenSource(ApiConfig.TiempoEspera);
        using var enlazado = CancellationTokenSource.CreateLinkedTokenSource(ct, limite.Token);

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await _http.SendAsync(peticion, HttpCompletionOption.ResponseContentRead, enlazado.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return Resultado<T>.Falla(LectorErrores.Cancelado(metodo, ruta));
        }
        catch (OperationCanceledException)
        {
            return Resultado<T>.Falla(LectorErrores.TiempoAgotado(metodo, ruta));
        }
        catch (HttpRequestException ex)
        {
            return Resultado<T>.Falla(LectorErrores.SinConexion(metodo, ruta, ex.Message));
        }

        using (respuesta)
        {
            var status = (int)respuesta.StatusCode;
            string cuerpo;
            try
            {
                // Siempre UTF-8, aunque el Content-Type no declare charset.
                var bytes = await respuesta.Content.ReadAsByteArrayAsync(enlazado.Token).ConfigureAwait(false);
                cuerpo = Encoding.UTF8.GetString(bytes);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return Resultado<T>.Falla(LectorErrores.Cancelado(metodo, ruta));
            }
            catch (OperationCanceledException)
            {
                return Resultado<T>.Falla(LectorErrores.TiempoAgotado(metodo, ruta));
            }
            catch (HttpRequestException ex)
            {
                return Resultado<T>.Falla(LectorErrores.SinConexion(metodo, ruta, ex.Message));
            }

            if (respuesta.IsSuccessStatusCode)
            {
                try
                {
                    var valor = JsonSerializer.Deserialize<T>(cuerpo, Json);
                    if (valor is null)
                        return Resultado<T>.Falla(LectorErrores.RespuestaInvalida(status, metodo, ruta, "Cuerpo vacío"));
                    var location = respuesta.Headers.Location?.OriginalString;
                    return Resultado<T>.Ok(valor, status, location);
                }
                catch (JsonException ex)
                {
                    return Resultado<T>.Falla(LectorErrores.RespuestaInvalida(status, metodo, ruta, ex.Message));
                }
            }

            var error = LectorErrores.Leer(status, cuerpo, metodo, ruta, esLogin);
            if (autenticada && status == 401)
                SesionExpirada?.Invoke(this, error);
            return Resultado<T>.Falla(error);
        }
    }

    public void Dispose() => _http.Dispose();
}

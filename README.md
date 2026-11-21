# ape04-winforms · AutoGestión Administración (Windows Forms, .NET 8)

Cliente de escritorio de **administración** de la Guía Práctica 4 (UTA). Crea vehículos y compradores y consulta vehículos, compradores y ventas sobre los servicios **reales**, siempre a través de **NGINX** (`http://127.0.0.1:8090`).

> Este cliente **no registra ventas**: no tiene botones ni métodos para hacerlo. Esa función es exclusiva de la PWA, y además el backend solo la permite al rol OPERADOR.

## Funciones y pruebas de la guía

| Prueba | Función | Endpoint |
|---|---|---|
| P02 | Crear vehículo | `POST /api/vehiculos` |
| P03 | Listar vehículos (filtro por marca) | `GET /api/vehiculos[?marca=]` |
| P04 | Crear comprador | `POST /api/compradores` |
| P05 | Listar compradores (paginado) | `GET /api/compradores?limit=&offset=` |
| P06 | Listar y consultar ventas (solo lectura) | `GET /api/ventas`, `GET /api/ventas/{id}` |
| — | Inicio de sesión e identidad | `POST /oauth/token`, `GET /api/identidad` |

## Requisitos

- Windows 10/11.
- .NET SDK 8 con el runtime **Microsoft.WindowsDesktop.App 8.x** (`dotnet --list-runtimes`).
- Visual Studio 2022 Community (opcional) con la carga de trabajo "Desarrollo de escritorio de .NET".
- Backend en ejecución: MySQL, RabbitMQ, API Java A (8092) y B (8093), notificaciones (8095), FastAPI (8000) y NGINX (8090).

## Estructura

```
ape04-winforms/
├── Ape04.WinForms.sln
└── src/
    ├── Ape04.WinForms.Api/          # Comunicación HTTP (sin formularios)
    │   ├── Configuracion/ApiConfig.cs     URL base y timeout de 10 s
    │   ├── Http/ApiClient.cs              Único punto HTTP: Bearer, UTF-8, cancelación
    │   ├── Http/LectorErrores.cs          Lector tolerante de problem+json
    │   ├── Http/ErrorApi.cs, Resultado.cs, TipoError.cs
    │   ├── Sesion/SesionUsuario.cs        Token solo en memoria
    │   ├── Modelos/Modelos.cs             DTO según las muestras reales
    │   ├── Servicios/Servicios.cs         Auth, Vehículos, Compradores, Ventas (solo GET)
    │   └── Validacion/Reglas.cs           Reglas de formato y depuradores de entrada
    └── Ape04.WinForms.App/          # Interfaz (Windows Forms)
        ├── Program.cs, Contexto.cs
        ├── Formularios/                   LoginForm, MainForm (+ parciales por sección), AyudaForm
        ├── Vistas/                        VehiculosView, CompradoresView, VentasView
        ├── UI/                            Tema, tarjetas, campos, avisos, estados, tablas
        └── appsettings.example.json       Plantilla sin valores sensibles
```

La interfaz nunca crea `HttpClient` ni lee cabeceras: llama a los servicios de `Ape04.WinForms.Api`.

## Configuración

Solo se configura la URL de NGINX. **No hay contraseñas, tokens ni el secreto del cliente OAuth** (NGINX inyecta la cabecera Basic en `/oauth/token`).

Orden de prioridad:
1. Variable de entorno `APE04_API_URL`.
2. `src/Ape04.WinForms.App/appsettings.json` (copiado de la plantilla; está en `.gitignore`).
3. Valor por defecto `http://127.0.0.1:8090`.

```powershell
Copy-Item src\Ape04.WinForms.App\appsettings.example.json src\Ape04.WinForms.App\appsettings.json   # opcional
$env:APE04_API_URL = "http://127.0.0.1:8090"                                                          # opcional
```

## Compilar y ejecutar

```powershell
dotnet build Ape04.WinForms.sln
dotnet run --project src\Ape04.WinForms.App
```

En Visual Studio: abrir `Ape04.WinForms.sln`; el proyecto de inicio es `Ape04.WinForms.App`. Pulsar F5.

Usuarios de prueba: `usuario_admin` (ADMIN, crea y consulta) y `usuario_consulta` (CONSULTA, solo consulta; el formulario aparece bloqueado). Las contraseñas se escriben en la pantalla de inicio de sesión y no están en el código.

## Seguridad

- Token JWT solo en memoria (`SesionUsuario`); nunca en disco, registros, la URL ni la pantalla.
- La contraseña se borra del campo tras cada intento.
- No hay refresh: ante un 401 o al cumplirse los 30 minutos se pide iniciar sesión otra vez sin cerrar la ventana, así que lo escrito se conserva. Aviso 2 minutos antes del vencimiento.
- El rol solo habilita o deshabilita controles (ayuda de UX). El backend es la autoridad: un 403 se muestra con su mensaje.

## Manejo de errores

| Caso | Mensaje mostrado |
|---|---|
| 401 | "Su sesión venció o no es válida. Inicie sesión de nuevo." (en el login: "Usuario o contraseña incorrectos.") |
| 403 | "Su rol no permite esta acción." |
| 404 | `detail` del servidor o "No se encontró el recurso." |
| 409 | `detail` del servidor, y se marca el campo afectado (placa, chasis o documento) |
| 422 | Campos marcados con mensajes propios en español |
| 502/503 | "El servicio no está disponible. Intente de nuevo en unos segundos." + Reintentar |
| Sin conexión | "No se pudo conectar con el servidor. Verifique que NGINX y los servicios estén en ejecución." + Reintentar |
| Más de 10 s | "El servidor tardó más de 10 segundos en responder." + Reintentar |

Cada error incluye **"Ver detalles técnicos"** con el código HTTP, el `codigo` del servidor, `detail`, la petición y el `traceId`.

## Reglas de entrada (prevención de errores)

Las teclas no válidas se bloquean y el texto pegado se depura.

| Campo | Regla |
|---|---|
| Placa | `AAA-9999`, mayúsculas; el guion se agrega solo |
| Chasis | 17 letras o números, en mayúsculas |
| Año | Entre 1900 y el año actual + 1 |
| Color / Nombre | Solo letras y espacios |
| Precio | Mayor que 0, máximo 2 decimales (punto o coma) |
| Documento | 10 números |
| Correo | `^[^@\s]+@[^@\s]+\.[^@\s]+$` |

## Atajos

`Ctrl+1/2/3` secciones · `F5` actualizar · `F1` ayuda · `Enter` buscar o iniciar sesión · `Esc` cancelar confirmación o quitar filtro.

## Heurísticas de Nielsen aplicadas

| Heurística | Dónde se aplica |
|---|---|
| 1. Visibilidad del estado | Cabecera con usuario, rol y tiempo de sesión; paneles de carga; contador "Mostrando 1–20 de 33 · actualizado"; barra de estado con la última petición y su código HTTP |
| 2. Correspondencia con el mundo real | Español del dominio, dinero en USD, fechas locales dd/MM/yyyy HH:mm, estados con nombres legibles |
| 3. Control y libertad | Confirmación en línea con Cancelar, Esc, "Quitar filtro", cancelar la verificación del login, volver a iniciar sesión sin perder datos |
| 4. Consistencia y estándares | Misma paleta, tarjetas, botones y posiciones en las tres secciones (lista a la izquierda, formulario a la derecha) y en los cuatro clientes |
| 5. Prevención de errores | Teclas bloqueadas, texto pegado depurado, validación al salir del campo, confirmación antes de guardar o limpiar, bloqueo del doble envío |
| 6. Reconocimiento antes que recuerdo | Etiquetas visibles, ayuda bajo cada campo con ejemplo, filtros visibles, menú con íconos y atajos |
| 7. Flexibilidad y eficiencia | Atajos de teclado, Enter para buscar, doble clic para consultar una venta |
| 8. Diseño estético y minimalista | Pocas opciones por pantalla, jerarquía tipográfica, espacio en blanco |
| 9. Diagnóstico y recuperación | Mensaje claro con causa y solución, campo marcado, Reintentar, detalles técnicos plegables, datos conservados |
| 10. Ayuda y documentación | Ventana de ayuda (F1), botón "?" con el significado de cada estado de venta, notas por rol |

Principios adicionales: **Fitts** (botones de 40 px o más y menú de 48 px), **Hick** (tres secciones), **Gestalt** (tarjetas y agrupación por proximidad), **accesibilidad** (contraste de 4.5:1 o más, insignias con símbolo y texto además del color, foco visible, nombres accesibles, navegación con teclado).

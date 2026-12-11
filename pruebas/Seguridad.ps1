<#
.SYNOPSIS
  Pruebas de seguridad contra una instalación en marcha (PowerShell 5.1 y 7).

.EXAMPLE
  .\pruebas\Seguridad.ps1
  .\pruebas\Seguridad.ps1 -Url http://localhost:3000 -ProbarBloqueo

.NOTES
  Crea dos cuentas de prueba. Usar solo contra instalaciones propias.
  La prueba de fuerza bruta deja la IP limitada en login durante 1 minuto.
  -ProbarBloqueo suma ~3 min para verificar el bloqueo de cuenta.
#>
param(
  [string]$Url = 'http://localhost:3000',
  [switch]$ProbarBloqueo
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$Url = $Url.TrimEnd('/')
$resultados = New-Object System.Collections.Generic.List[object]

function Nuevo-Cliente([switch]$SinCookies) {
  $handler = New-Object System.Net.Http.HttpClientHandler
  if ($SinCookies) { $handler.UseCookies = $false }
  else { $handler.CookieContainer = New-Object System.Net.CookieContainer; $handler.UseCookies = $true }
  $handler.AllowAutoRedirect = $false
  $http = New-Object System.Net.Http.HttpClient($handler)
  $http.Timeout = [TimeSpan]::FromSeconds(30)
  return $http
}

function Llamar($http, [string]$metodo, [string]$ruta, $cuerpo = $null, [hashtable]$encabezados = @{}) {
  $msg = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($metodo)), "$Url$ruta")
  foreach ($k in $encabezados.Keys) { [void]$msg.Headers.TryAddWithoutValidation($k, $encabezados[$k]) }
  if ($null -ne $cuerpo) {
    $json = if ($cuerpo -is [string]) { $cuerpo } else { $cuerpo | ConvertTo-Json -Depth 8 -Compress }
    $msg.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
  }
  $r = $http.SendAsync($msg).GetAwaiter().GetResult()
  $texto = $r.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  $datos = $null
  $inicio = if ($texto) { $texto.TrimStart() } else { '' }
  if ($inicio.StartsWith('[')) {
    try { $datos = @($texto | ConvertFrom-Json | ForEach-Object { $_ }) } catch { }
  } elseif ($inicio.StartsWith('{')) {
    try { $datos = $texto | ConvertFrom-Json } catch { }
  }
  $cookies = @()
  $valores = $null
  if ($r.Headers.TryGetValues('Set-Cookie', [ref]$valores)) { $cookies = @($valores) }
  [pscustomobject]@{ Estado = [int]$r.StatusCode; Datos = $datos; Texto = $texto; Respuesta = $r; Cookies = $cookies }
}

function Verificar([string]$punto, [string]$prueba, [bool]$ok, [string]$detalle = '') {
  $resultados.Add([pscustomobject]@{ Punto = $punto; Prueba = $prueba; Resultado = $(if ($ok) { 'OK' } else { 'FALLA' }); Detalle = $detalle })
  $color = if ($ok) { 'Green' } else { 'Red' }
  Write-Host ("[{0}] {1,-4} {2}" -f $(if ($ok) { 'OK' } else { 'XX' }), $punto, $prueba) -ForegroundColor $color
  if (-not $ok -and $detalle) { Write-Host "          $detalle" -ForegroundColor DarkGray }
}

$sufijo = [guid]::NewGuid().ToString('N').Substring(0, 8)
$claveA = "Prueba-$([guid]::NewGuid().ToString('N').Substring(0, 12))"
$claveB = "Prueba-$([guid]::NewGuid().ToString('N').Substring(0, 12))"
$correoA = "seguridad.a.$sufijo@ejemplo.test"
$correoB = "seguridad.b.$sufijo@ejemplo.test"

Write-Host "`nCotizador MVP · pruebas de seguridad contra $Url`n" -ForegroundColor Yellow

$anonimo = Nuevo-Cliente
try { $salud = Llamar $anonimo 'GET' '/api/salud' } catch { Write-Host "No responde $Url. ¿Ejecutaste 'docker compose up -d --build'?" -ForegroundColor Red; exit 2 }
if ($salud.Estado -ne 200) { Write-Host "La API no está lista (HTTP $($salud.Estado))." -ForegroundColor Red; exit 2 }
$config = (Llamar $anonimo 'GET' '/api/config/publica').Datos
if ($config.turnstileSiteKey) { Write-Host 'Turnstile (CAPTCHA) está activo: desactívalo en tu .env de pruebas para correr este script.' -ForegroundColor Red; exit 2 }
if (-not $config.registroHabilitado) { Write-Host 'El registro está desactivado (REGISTRO_HABILITADO=false). Actívalo para las pruebas.' -ForegroundColor Red; exit 2 }

foreach ($ruta in '/api/cotizaciones', '/api/clientes', '/api/productos', '/api/empresa', '/api/resumen', '/api/auth/yo') {
  $r = Llamar $anonimo 'GET' $ruta
  Verificar '#3' "Sin sesión: GET $ruta responde 401" ($r.Estado -eq 401) "HTTP $($r.Estado)"
}
$sinCookies = Nuevo-Cliente -SinCookies
$falsa = Llamar $sinCookies 'GET' '/api/auth/yo' $null @{ Cookie = 'cotizador.sesion=CfDJ8falsificada' }
Verificar '#3' 'Cookie de sesión inventada es rechazada (401)' ($falsa.Estado -eq 401) "HTTP $($falsa.Estado)"

$A = Nuevo-Cliente
$B = Nuevo-Cliente
$regA = Llamar $A 'POST' '/api/auth/registro' @{ nombre = 'Usuario A'; correo = $correoA; clave = $claveA; rol = 'Admin'; esAdmin = $true; role = 'admin' }
Verificar '#2' 'Registro con campos de rol extra se acepta sin otorgar rol' ($regA.Estado -eq 200) "HTTP $($regA.Estado) $($regA.Texto)"
$yo = Llamar $A 'GET' '/api/auth/yo'
$propiedades = if ($yo.Datos) { @($yo.Datos.PSObject.Properties.Name) } else { @() }
Verificar '#2' 'El perfil no expone ni guarda un rol' (($propiedades -join ',') -eq 'nombre,correo,empresa') "Propiedades: $($propiedades -join ', ')"

$regB = Llamar $B 'POST' '/api/auth/registro' @{ nombre = 'Usuario B'; correo = $correoB; clave = $claveB }
if ($regA.Estado -ne 200 -or $regB.Estado -ne 200) { Write-Host 'No se pudieron crear las cuentas de prueba. Si viste 429, espera 1 minuto y repite.' -ForegroundColor Red; exit 2 }

# Cookie de sesión
$cookie = ($regA.Cookies | Where-Object { $_ -like 'cotizador.sesion=*' } | Select-Object -First 1)
Verificar 'Ses' 'Cookie de sesión HttpOnly' ($cookie -match '(?i)httponly') $cookie
Verificar 'Ses' 'Cookie de sesión SameSite=Strict' ($cookie -match '(?i)samesite=strict') $cookie
$segura = $cookie -match '(?i);\s*secure'
if ($Url -like 'https://*') { Verificar 'Ses' 'Cookie de sesión Secure (HTTPS)' $segura $cookie }
else { Write-Host ("[--] Ses  Cookie Secure: {0} (en http local es normal sin Secure; en producción usa HTTPS y COOKIE_SEGURA=true)" -f $(if ($segura) { 'sí' } else { 'no' })) -ForegroundColor DarkYellow }

$cliA = (Llamar $A 'POST' '/api/clientes' @{ nombre = 'Cliente de A'; documento = '20123456789'; contacto = ''; telefono = ''; correo = ''; direccion = '' }).Datos
$proA = (Llamar $A 'POST' '/api/productos' @{ codigo = "P-$sufijo"; descripcion = 'Producto de A'; unidad = 'UND'; precioUnitario = 100 }).Datos

$cot = Llamar $A 'POST' '/api/cotizaciones' @{
  clienteId = $cliA.id; validezDias = 15; afectoIgv = $true; descuentoPorcentaje = 0; condiciones = ''; notas = ''
  items = @(@{ productoId = $proA.id; cantidad = 1; precioUnitario = 0.01; descripcion = 'manipulado' })
}
$detalle = (Llamar $A 'GET' "/api/cotizaciones/$($cot.Datos.id)").Datos
Verificar '#6' 'Precio enviado por el cliente se ignora: total = S/ 118.00 (100 + IGV)' ($detalle.total -eq 118) "Total guardado: $($detalle.total)"
Verificar '#6' 'La descripción del ítem sale del catálogo, no del cliente' ($detalle.items[0].descripcion -eq 'Producto de A') $detalle.items[0].descripcion

$base = @{ clienteId = $cliA.id; validezDias = 15; afectoIgv = $true; condiciones = ''; notas = '' }
$r = Llamar $A 'POST' '/api/cotizaciones' ($base + @{ descuentoPorcentaje = 150; items = @(@{ productoId = $proA.id; cantidad = 1 }) })
Verificar '#6' 'Descuento de 150% rechazado (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$r = Llamar $A 'POST' '/api/cotizaciones' ($base + @{ descuentoPorcentaje = 0; items = @(@{ productoId = $proA.id; cantidad = -5 }) })
Verificar '#6' 'Cantidad negativa rechazada (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$r = Llamar $A 'POST' '/api/cotizaciones' ($base + @{ descuentoPorcentaje = 0; items = @(@{ descripcion = 'Línea libre'; cantidad = 1; precioUnitario = -50 }) })
Verificar '#6' 'Precio negativo en línea libre rechazado (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$r = Llamar $A 'POST' '/api/cotizaciones' ($base + @{ descuentoPorcentaje = 0; items = @(@{ descripcion = 'Enorme'; cantidad = 9999999; precioUnitario = 99999999 }) })
Verificar '#6' 'Monto fuera de rango rechazado sin error 500' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$r = Llamar $A 'PATCH' "/api/cotizaciones/$($cot.Datos.id)/estado" '{"estado":99}'
Verificar '#6' 'Estado inexistente rechazado (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"

$idCot = $cot.Datos.id
$pruebasIdor = @(
  @('GET', "/api/cotizaciones/$idCot", $null, 'leer la cotización de A'),
  @('GET', "/api/cotizaciones/$idCot/pdf", $null, 'descargar el PDF de A'),
  @('PATCH', "/api/cotizaciones/$idCot/estado", @{ estado = 'Rechazada' }, 'cambiar el estado de la cotización de A'),
  @('POST', "/api/cotizaciones/$idCot/duplicar", $null, 'duplicar la cotización de A'),
  @('DELETE', "/api/cotizaciones/$idCot", $null, 'eliminar la cotización de A'),
  @('PUT', "/api/clientes/$($cliA.id)", @{ nombre = 'Hackeado'; documento = ''; contacto = ''; telefono = ''; correo = ''; direccion = '' }, 'editar el cliente de A'),
  @('DELETE', "/api/clientes/$($cliA.id)", $null, 'eliminar el cliente de A'),
  @('PUT', "/api/productos/$($proA.id)", @{ codigo = 'X'; descripcion = 'Hackeado'; unidad = 'UND'; precioUnitario = 1 }, 'editar el producto de A'),
  @('DELETE', "/api/productos/$($proA.id)", $null, 'eliminar el producto de A')
)
foreach ($p in $pruebasIdor) {
  $r = Llamar $B $p[0] $p[1] $p[2]
  Verificar '#1' "B no puede $($p[3]) (404)" ($r.Estado -eq 404) "HTTP $($r.Estado)"
}
$r = Llamar $B 'POST' '/api/cotizaciones' @{ clienteId = $cliA.id; validezDias = 15; afectoIgv = $true; descuentoPorcentaje = 0; items = @(@{ descripcion = 'x'; cantidad = 1; precioUnitario = 1 }) }
Verificar '#1' 'B no puede cotizar usando el cliente de A (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$cliB = (Llamar $B 'POST' '/api/clientes' @{ nombre = 'Cliente de B'; documento = ''; contacto = ''; telefono = ''; correo = ''; direccion = '' }).Datos
$r = Llamar $B 'POST' '/api/cotizaciones' @{ clienteId = $cliB.id; validezDias = 15; afectoIgv = $true; descuentoPorcentaje = 0; items = @(@{ productoId = $proA.id; cantidad = 1 }) }
Verificar '#1' 'B no puede cotizar con el producto de A (400)' ($r.Estado -eq 400) "HTTP $($r.Estado)"
$listaB = (Llamar $B 'GET' '/api/cotizaciones').Datos
Verificar '#1' 'El listado de B no incluye cotizaciones de A' ($listaB.total -eq 0) "B ve $($listaB.total) cotizaciones"
$sigue = (Llamar $A 'GET' "/api/clientes").Datos | Where-Object { $_.id -eq $cliA.id }
Verificar '#1' 'Los datos de A siguen intactos' ($sigue.nombre -eq 'Cliente de A') $sigue.nombre

foreach ($ataque in "' OR 1=1 --", "%", "_", "'; DROP TABLE clientes; --") {
  $r = Llamar $B 'GET' "/api/clientes?q=$([uri]::EscapeDataString($ataque))"
  $n = @($r.Datos).Count
  Verificar '#13' "Búsqueda con «$ataque» no filtra datos ni falla" ($r.Estado -eq 200 -and $n -eq 0) "HTTP $($r.Estado), $n resultados"
}
$r = Llamar $A 'GET' '/api/clientes'
Verificar '#13' 'La tabla de clientes sigue existiendo' ($r.Estado -eq 200) "HTTP $($r.Estado)"

$xss = '<script>alert(1)</script><img src=x onerror=alert(2)>'
$r = Llamar $A 'POST' '/api/clientes' @{ nombre = $xss; documento = ''; contacto = ''; telefono = ''; correo = ''; direccion = '' }
Verificar '#11' 'Texto con HTML se guarda como texto literal (Svelte lo escapa al mostrarlo)' ($r.Estado -eq 201 -and $r.Datos.nombre -eq $xss) "HTTP $($r.Estado)"
$pagina = Llamar $anonimo 'GET' '/login'
$csp = ''
$v = $null
if ($pagina.Respuesta.Headers.TryGetValues('Content-Security-Policy', [ref]$v)) { $csp = @($v) -join ' ' }
$scriptSrc = ([regex]::Match($csp, "script-src[^;]*")).Value
Verificar '#11' 'Content-Security-Policy presente' ($csp -ne '') 'Sin encabezado CSP'
Verificar '#11' "CSP sin 'unsafe-inline' ni 'unsafe-eval' en script-src" ($scriptSrc -and $scriptSrc -notmatch 'unsafe-inline|unsafe-eval') $scriptSrc
foreach ($h in @{ 'X-Frame-Options' = 'DENY'; 'X-Content-Type-Options' = 'nosniff' }.GetEnumerator()) {
  $v = $null
  $valor = if ($pagina.Respuesta.Headers.TryGetValues($h.Key, [ref]$v)) { @($v) -join '' } else { '' }
  Verificar '#11' "Encabezado $($h.Key): $($h.Value)" ($valor -eq $h.Value) "Valor: '$valor'"
}
$fuente = Llamar $anonimo 'GET' '/'
Verificar '#11' 'El HTML no contiene datos de usuarios (app de una sola página)' ($fuente.Texto -notmatch 'Cliente de A') ''

$tareas = @()
for ($i = 0; $i -lt 15; $i++) {
  $json = (@{ clienteId = $cliA.id; validezDias = 15; afectoIgv = $true; descuentoPorcentaje = 0; items = @(@{ productoId = $proA.id; cantidad = 1 }) } | ConvertTo-Json -Depth 5 -Compress)
  $contenido = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8, 'application/json')
  $tareas += $A.PostAsync("$Url/api/cotizaciones", $contenido)
}
[System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tareas)
$numeros = @()
foreach ($t in $tareas) {
  $cuerpo = $t.Result.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if ($t.Result.IsSuccessStatusCode) { $numeros += ($cuerpo | ConvertFrom-Json).numero }
}
$unicos = @($numeros | Sort-Object -Unique)
Verificar '#8' '15 cotizaciones simultáneas: todas creadas' ($numeros.Count -eq 15) "Creadas: $($numeros.Count) de 15"
Verificar '#8' '15 cotizaciones simultáneas: sin números repetidos' ($unicos.Count -eq $numeros.Count) "Números: $($numeros -join ', ')"

$raiz = Split-Path -Parent $PSScriptRoot
if (Test-Path (Join-Path $raiz '.git')) {
  Push-Location $raiz
  try {
    $envVersionados = git ls-files | Where-Object { $_ -match '(^|/)\.env($|\.)' -and $_ -notmatch '\.env\.example$' }
    Verificar '#5' 'Ningún archivo .env versionado en Git' (-not $envVersionados) ($envVersionados -join ', ')
    $historial = git log --all --pretty=format: --name-only | Where-Object { $_ -match '(^|/)\.env$' } | Sort-Object -Unique
    Verificar '#5' 'Ningún .env en el historial de Git' (-not $historial) "Rota las claves: $($historial -join ', ')"
    $patrones = 'Password=(?!\$\{)[^;"\s]{4,}|sk_live_|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----'
    $hallazgos = git grep -I -n -P $patrones -- . ':!pruebas/Seguridad.ps1' 2>$null
    Verificar '#4' 'Sin contraseñas ni claves escritas en el código' (-not $hallazgos) ($hallazgos -join ' | ')
  } finally { Pop-Location }
} else {
  Write-Host '[--] #4/#5 Inicializa Git (git init) para revisar .env y claves en el repositorio.' -ForegroundColor DarkYellow
}

$atacante = Nuevo-Cliente
$estados = @()
for ($i = 0; $i -lt 8; $i++) { $estados += (Llamar $atacante 'POST' '/api/auth/login' @{ correo = $correoA; clave = "incorrecta$i" }).Estado }
Verificar '#9' '8 intentos seguidos de login: el servidor corta con 429' ($estados -contains 429) "Respuestas: $($estados -join ', ')"
Verificar '#9' 'Contraseña incorrecta nunca inicia sesión' (-not ($estados -contains 200)) "Respuestas: $($estados -join ', ')"

if ($ProbarBloqueo) {
  Write-Host '   Probando bloqueo de cuenta (unos 3 minutos)...' -ForegroundColor DarkGray
  $fallos = ($estados | Where-Object { $_ -eq 401 }).Count
  $bloqueada = $false
  while (-not $bloqueada) {
    Start-Sleep -Seconds 61
    for ($i = 0; $i -lt 5; $i++) {
      $r = Llamar $atacante 'POST' '/api/auth/login' @{ correo = $correoA; clave = "otra$i" }
      if ($r.Estado -eq 401) { $fallos++ }
      if ($r.Texto -match 'bloqueada') { $bloqueada = $true; break }
      if ($r.Estado -eq 429 -and $r.Texto -notmatch 'bloqueada') { break }
    }
    if ($fallos -gt 15) { break }
  }
  Start-Sleep -Seconds 61
  $r = Llamar $atacante 'POST' '/api/auth/login' @{ correo = $correoA; clave = $claveA }
  Verificar '#9' 'Tras 5 fallos, la cuenta queda bloqueada aunque la contraseña sea correcta' ($bloqueada -and $r.Estado -eq 429 -and $r.Texto -match 'bloqueada') "HTTP $($r.Estado) $($r.Texto)"
}

$fallas = @($resultados | Where-Object Resultado -eq 'FALLA')
Write-Host ''
Write-Host ("{0} comprobaciones · {1} OK · {2} con falla" -f $resultados.Count, ($resultados.Count - $fallas.Count), $fallas.Count) -ForegroundColor $(if ($fallas.Count) { 'Red' } else { 'Green' })
Write-Host 'No cubiertos por este script: #7 webhooks de pago y #10 chatbot (la app no los tiene), #12 subida de archivos (no hay),'
Write-Host '#14 respaldos (ejecuta scripts/respaldo.sh y prueba restaurar) y #15 logs (revisa: docker compose logs api | Select-String AUDITORIA).'
Write-Host "Cuentas de prueba creadas: $correoA y $correoB"
if ($fallas.Count) { exit 1 } else { exit 0 }

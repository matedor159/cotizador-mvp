# Versiones

Todas las versiones se publican en [Releases](https://github.com/matedor159/cotizador-mvp/releases).

## 1.0.0 · 11/12/2026

Primera versión pública.

### Nuevo
- Cuentas con registro, inicio de sesión y bloqueo temporal tras 5 intentos fallidos.
- **Mi empresa:** razón social, RUC, dirección, serie de numeración y condiciones por defecto.
- **Clientes** y **catálogo de productos y servicios** con búsqueda.
- **Cotizaciones** con ítems de catálogo o líneas libres, descuento e IGV del 18%.
- Numeración automática por serie (`COT-000001`).
- Estados Borrador, Enviada, Aceptada y Rechazada, y opción **Duplicar**.
- **PDF** de la cotización con los datos de la empresa.
- **Resumen** con monto cotizado, monto aceptado, tasa de aceptación y gráficos del período.
- Tema claro y oscuro.

### Técnico
- Instalación con Docker Compose (PostgreSQL 16, ASP.NET Core 8 y SvelteKit).
- Integración continua: compilación, pruebas y escaneo de secretos en cada cambio.
- Script de respaldo de la base de datos y script de pruebas de seguridad.

## Próximamente
- Logo de la empresa en el PDF.
- Envío de la cotización por correo y enlace para WhatsApp.
- Exportación a Excel.

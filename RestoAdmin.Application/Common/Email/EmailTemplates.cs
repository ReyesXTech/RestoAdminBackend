using System.Net;

namespace RestoAdmin.Application.Common.Email;

/// <summary>
/// Plantillas de correo.
///
/// Se usa un layout de tablas con estilos en línea (no hay CSS externo): es lo
/// único que Gmail, Outlook y Apple Mail renderizan igual. Sin imágenes
/// externas, porque la mayoría de clientes las bloquea por defecto.
/// </summary>
public static class EmailTemplates
{
    private const string Brand = "RestoAdmin";
    private const string ContactEmail = "rafa.ale.reyes.trabajo@gmail.com";

    private const string PageBg = "#f3f4f6";
    private const string CardBg = "#ffffff";
    private const string HeaderBg = "#0b0f14";
    private const string Gold = "#e8b04b";
    private const string Ink = "#111827";
    private const string Body = "#374151";
    private const string Muted = "#6b7280";
    private const string Line = "#e5e7eb";

    private const string BodyFont = "Arial,Helvetica,sans-serif";

    // ─────────────────────────────────────────────────────────────
    //  Layout común
    // ─────────────────────────────────────────────────────────────
    private static string Layout(string preheader, string title, string content) => $@"<!DOCTYPE html>
<html lang=""es"">
<head>
  <meta charset=""utf-8"">
  <meta name=""viewport"" content=""width=device-width,initial-scale=1"">
  <meta name=""color-scheme"" content=""light"">
  <title>{Html(title)}</title>
</head>
<body style=""margin:0;padding:0;background:{PageBg};"">
  <div style=""display:none;max-height:0;overflow:hidden;opacity:0;color:transparent;"">
    {Html(preheader)}
  </div>

  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background:{PageBg};"">
    <tr>
      <td align=""center"" style=""padding:36px 12px;"">
        <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" border=""0""
               style=""width:100%;max-width:600px;background:{CardBg};border:1px solid {Line};border-radius:14px;overflow:hidden;"">

          <!-- Cabecera -->
          <tr>
            <td style=""background:{HeaderBg};padding:22px 32px;"">
              <span style=""font-family:Georgia,'Times New Roman',serif;font-size:23px;color:#ffffff;letter-spacing:-0.3px;"">{Brand}</span>
              <span style=""display:inline-block;width:7px;height:7px;border-radius:50%;background:{Gold};margin-left:7px;vertical-align:middle;""></span>
            </td>
          </tr>

          <!-- Contenido -->
          <tr>
            <td style=""padding:34px 32px 10px 32px;font-family:{BodyFont};"">
              {content}
            </td>
          </tr>

          <!-- Pie -->
          <tr>
            <td style=""padding:18px 32px 22px 32px;border-top:1px solid {Line};background:#f9fafb;font-family:{BodyFont};"">
              <p style=""margin:0;font-size:12px;line-height:1.6;color:{Muted};"">
                <strong style=""color:#4b5563;"">{Brand}</strong> · Pedidos por WhatsApp, 24/7<br>
                ¿Dudas? Escríbenos a
                <a href=""mailto:{ContactEmail}"" style=""color:#2563eb;text-decoration:none;"">{ContactEmail}</a>
              </p>
            </td>
          </tr>
        </table>

        <p style=""margin:14px 0 0 0;font-family:{BodyFont};font-size:11px;color:#9ca3af;"">
          Este correo se envió automáticamente. Si no esperabas recibirlo, puedes ignorarlo.
        </p>
      </td>
    </tr>
  </table>
</body>
</html>";

    private static string Heading(string text) =>
        $@"<h1 style=""margin:0 0 18px 0;font-family:{BodyFont};font-size:22px;line-height:1.3;font-weight:bold;color:{Ink};"">
             {Html(text)}
           </h1>";

    private static string Paragraph(string html) =>
        $@"<p style=""margin:0 0 14px 0;font-family:{BodyFont};font-size:15px;line-height:1.6;color:{Body};"">
             {html}
           </p>";

    private static string Button(string url, string label) => $@"
      <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""margin:26px 0 22px 0;"">
        <tr>
          <td style=""background:{Gold};border-radius:10px;"">
            <a href=""{Html(url)}""
               style=""display:inline-block;padding:14px 26px;font-family:{BodyFont};font-size:15px;font-weight:bold;color:#17110a;text-decoration:none;border-radius:10px;"">
              {Html(label)}
            </a>
          </td>
        </tr>
      </table>";

    private static string FallbackLink(string url) => $@"
      <p style=""margin:0 0 8px 0;font-family:{BodyFont};font-size:12px;line-height:1.6;color:{Muted};"">
        Si el botón no funciona, copia este enlace en tu navegador:<br>
        <a href=""{Html(url)}"" style=""color:#2563eb;word-break:break-all;"">{Html(url)}</a>
      </p>";

    private static string Html(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    // ─────────────────────────────────────────────────────────────
    //  Correos
    // ─────────────────────────────────────────────────────────────
    public static string PasswordReset(string fullName, string link) => Layout(
        preheader: "Crea una contraseña nueva para RestoAdmin. El enlace caduca en 1 hora.",
        title: "Restablece tu contraseña",
        content:
            Heading("Restablece tu contraseña") +
            Paragraph($"Hola {Html(fullName)},") +
            Paragraph("Pediste restablecer la contraseña de tu panel de RestoAdmin. " +
                      "Pulsa el botón para crear una nueva. El enlace caduca en <strong>1 hora</strong> y solo se puede usar una vez.") +
            Button(link, "Crear contraseña nueva") +
            FallbackLink(link) +
            Paragraph($"<span style=\"color:{Muted};font-size:13px;\">Si no fuiste tú, ignora este correo: tu contraseña no cambia.</span>"));

    public static string Invitation(string fullName, string restaurantName, string link) => Layout(
        preheader: $"Te invitaron a {restaurantName} en RestoAdmin. Crea tu contraseña.",
        title: $"Te invitaron a {restaurantName}",
        content:
            Heading($"Te invitaron a {restaurantName}") +
            Paragraph($"Hola {Html(fullName)},") +
            Paragraph($"<strong style=\"color:{Ink};\">{Html(restaurantName)}</strong> te dio acceso a su panel de pedidos en RestoAdmin. " +
                      "Crea tu contraseña para entrar: el enlace caduca en <strong>7 días</strong>.") +
            Button(link, "Crear mi contraseña") +
            FallbackLink(link) +
            Paragraph($"<span style=\"color:{Muted};font-size:13px;\">Si no esperabas esta invitación, ignora este correo.</span>"));

    public static string TenantRequestReceived(
        string restaurant,
        string contact,
        string email,
        string phone,
        string? message,
        string? ipAddress,
        string panelUrl) => Layout(
        preheader: $"Nueva solicitud de alta: {restaurant}",
        title: "Nueva solicitud de alta",
        content:
            Heading("Nueva solicitud de alta") +
            Paragraph($"<strong style=\"color:{Ink};\">{Html(restaurant)}</strong> quiere empezar a usar RestoAdmin.") +
            $@"
            <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""margin:6px 0 4px 0;border-top:1px solid {Line};"">
              {DetailRow("Contacto", Html(contact))}
              {DetailRow("Email", $@"<a href=""mailto:{Html(email)}"" style=""color:#2563eb;text-decoration:none;"">{Html(email)}</a>")}
              {DetailRow("WhatsApp", Html(phone))}
              {(string.IsNullOrWhiteSpace(message) ? "" : DetailRow("Mensaje", Html(message)))}
              {(string.IsNullOrWhiteSpace(ipAddress) ? "" : DetailRow("IP", Html(ipAddress)))}
            </table>" +
            Button(panelUrl, "Revisar en el panel") +
            FallbackLink(panelUrl));

    private static string DetailRow(string label, string valueHtml) => $@"
      <tr>
        <td style=""padding:9px 0;font-family:{BodyFont};font-size:13px;color:{Muted};border-bottom:1px solid #f3f4f6;width:120px;vertical-align:top;"">
          {Html(label)}
        </td>
        <td style=""padding:9px 0;font-family:{BodyFont};font-size:14px;color:{Ink};border-bottom:1px solid #f3f4f6;vertical-align:top;"">
          {valueHtml}
        </td>
      </tr>";
}

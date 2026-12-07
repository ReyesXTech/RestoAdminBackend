namespace RestoAdmin.Application.Common.Email;

/// <summary>
/// Plantillas de correo. HTML sencillo y en línea (los clientes de correo
/// ignoran hojas de estilo externas).
/// </summary>
public static class EmailTemplates
{
    public static string PasswordReset(string fullName, string link) => $@"
<div style=""font-family:-apple-system,Segoe UI,Roboto,sans-serif;max-width:560px;margin:0 auto;padding:24px;color:#1f2937"">
  <h2 style=""color:#111827"">Restablece tu contraseña</h2>
  <p>Hola {System.Net.WebUtility.HtmlEncode(fullName)},</p>
  <p>Pediste restablecer la contraseña de <strong>RestoAdmin</strong>.
     El enlace caduca en <strong>1 hora</strong> y solo se puede usar una vez.</p>
  <p style=""margin:28px 0"">
    <a href=""{link}"" style=""background:#2563eb;color:#fff;padding:12px 22px;border-radius:8px;text-decoration:none;font-weight:600"">
      Restablecer contraseña
    </a>
  </p>
  <p style=""font-size:13px;color:#6b7280"">
    Si no fuiste tú, ignora este correo: tu contraseña no cambia.
  </p>
</div>";
    public static string Invitation(string fullName, string restaurantName, string link) => $@"
<div style=""font-family:-apple-system,Segoe UI,Roboto,sans-serif;max-width:560px;margin:0 auto;padding:24px;color:#1f2937"">
  <h2 style=""color:#111827"">Te invitaron a RestoAdmin</h2>
  <p>Hola {System.Net.WebUtility.HtmlEncode(fullName)},</p>
  <p><strong>{System.Net.WebUtility.HtmlEncode(restaurantName)}</strong> te invitó a su panel de pedidos.
     Crea tu contraseña para entrar. El enlace caduca en <strong>7 días</strong>.</p>
  <p style=""margin:28px 0"">
    <a href=""{link}"" style=""background:#2563eb;color:#fff;padding:12px 22px;border-radius:8px;text-decoration:none;font-weight:600"">
      Crear mi contraseña
    </a>
  </p>
  <p style=""font-size:13px;color:#6b7280"">
    Si no esperabas esta invitación, ignora este correo.
  </p>
</div>";
}

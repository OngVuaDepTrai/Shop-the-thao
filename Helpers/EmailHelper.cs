using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Web;

namespace ShopTheThao.Helpers
{
    public static class EmailHelper
    {
        public static void SendPasswordResetEmail(string toEmail, string fullName, string token, string resetUrl)
        {
            var host = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
            var portStr = ConfigurationManager.AppSettings["SmtpPort"] ?? "587";
            var fromEmail = (ConfigurationManager.AppSettings["SmtpEmail"] ?? "").Trim();
            var appPassword = (ConfigurationManager.AppSettings["SmtpAppPassword"] ?? "").Replace(" ", "").Trim();
            var fromName = ConfigurationManager.AppSettings["SmtpFromName"] ?? "SportHub";

            if (string.IsNullOrEmpty(fromEmail) || string.IsNullOrEmpty(appPassword))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình tài khoản Gmail gửi thư trong Web.config (SmtpEmail và SmtpAppPassword).");
            }

            if (!int.TryParse(portStr, out int port))
            {
                port = 587;
            }

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var safeName = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(fullName) ? "bạn" : fullName);
            var safeToken = HttpUtility.HtmlEncode(token);
            var safeUrl = HttpUtility.HtmlAttributeEncode(resetUrl);

            var body = $@"
<!DOCTYPE html>
<html lang=""vi"">
<head><meta charset=""utf-8"" /></head>
<body style=""margin:0;padding:0;background:#F7F2EB;font-family:'Segoe UI',Arial,sans-serif;color:#1C1410;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""520"" cellpadding=""0"" cellspacing=""0"" style=""max-width:520px;background:#FFFFFF;border-radius:14px;border:1px solid #E7DDD3;overflow:hidden;"">
          <tr>
            <td style=""background:#16120E;padding:24px 32px;color:#FFFFFF;"">
              <div style=""font-size:20px;font-weight:700;letter-spacing:2px;"">SPORTHUB<span style=""color:#EA580C;"">.</span></div>
              <div style=""font-size:12px;color:#B8ABA0;margin-top:4px;"">Khôi phục mật khẩu tài khoản</div>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px 32px;"">
              <p style=""margin:0 0 12px;font-size:15px;"">Xin chào <strong>{safeName}</strong>,</p>
              <p style=""margin:0 0 20px;font-size:14px;line-height:1.6;color:#574B43;"">
                Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản SportHub của bạn. Vui lòng sử dụng mã token dưới đây để đổi mật khẩu mới:
              </p>
              <div style=""background:#FFF7ED;border:1px dashed #EA580C;border-radius:10px;padding:18px;text-align:center;margin-bottom:20px;"">
                <div style=""font-size:11px;text-transform:uppercase;letter-spacing:1.5px;color:#9A3412;margin-bottom:6px;font-weight:600;"">Mã xác nhận (Token)</div>
                <div style=""font-size:30px;font-weight:800;letter-spacing:6px;color:#EA580C;font-family:Consolas,monospace;"">{safeToken}</div>
              </div>
              <p style=""margin:0 0 18px;text-align:center;"">
                <a href=""{safeUrl}"" style=""display:inline-block;background:#EA580C;color:#FFFFFF;text-decoration:none;font-weight:600;font-size:14px;padding:12px 24px;border-radius:8px;"">
                  Đặt lại mật khẩu ngay
                </a>
              </p>
              <p style=""margin:0 0 8px;font-size:13px;line-height:1.6;color:#786B62;"">
                • Mã token có hiệu lực trong vòng <strong>15 phút</strong> và chỉ sử dụng được một lần.
              </p>
              <p style=""margin:0;font-size:13px;line-height:1.6;color:#786B62;"">
                • Nếu bạn không thực hiện yêu cầu này, hãy bỏ qua email này để bảo mật tài khoản.
              </p>
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";

            using (var message = new MailMessage())
            {
                message.From = new MailAddress(fromEmail, fromName, Encoding.UTF8);
                message.To.Add(new MailAddress(toEmail));
                message.Subject = "[SportHub] Mã xác nhận đặt lại mật khẩu";
                message.SubjectEncoding = Encoding.UTF8;
                message.Body = body;
                message.BodyEncoding = Encoding.UTF8;
                message.IsBodyHtml = true;

                using (var smtp = new SmtpClient(host, port))
                {
                    smtp.EnableSsl = true;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(fromEmail, appPassword);
                    smtp.Timeout = 15000;
                    smtp.Send(message);
                }
            }
        }
    }
}

using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using System.Linq;

namespace ark.net.util
{
    public class EmailUtil
    {
        string _email; string _pw; string _from; string _display; string _subject; string _smtp; int _port;

        /// <summary>
        /// TLS mode for the SMTP connection. Defaults to <see cref="SecureSocketOptions.SslOnConnect"/> on port 465
        /// and <see cref="SecureSocketOptions.StartTls"/> otherwise, so the connection fails instead of sending
        /// credentials in clear text when TLS is unavailable or stripped.
        /// </summary>
        public SecureSocketOptions SocketOptions { get; set; }

        /// <example>
        /// new EmailUtil("sender@example.com", password, "noreply@example.com", "My App", "Subject", "smtp.example.com", 587)
        /// </example>
        public EmailUtil(string email, string pw, string from, string display, string subject, string smtp, int port)
        {
            _email = email;
            _pw = pw;
            _from = from;
            _display = display;
            _subject = subject;
            _smtp = smtp;
            _port = port;
            SocketOptions = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        }
        public void SendEmail(string to, string htmlString)
        {
            SendEmail(to, htmlString, _subject, _display);
        }
        public void SendEmail(string to, string htmlString, string subject)
        {
            SendEmail(to, htmlString, subject, _display);
        }
        public void SendEmail(string to, string htmlString, string subject, string display)
        {
            SendEmail(new string[] { to }, new string[] { }, new string[] { }, htmlString, subject, display);
        }
        /// <summary>
        /// Sends an HTML email.
        /// <paramref name="htmlString"/> is sent as-is: HTML-encode any user-supplied values placed in it.
        /// Invalid "to" addresses throw; invalid "cc"/"bcc" addresses are skipped.
        /// </summary>
        public void SendEmail(string[] to, string[] cc, string[] bcc, string htmlString, string subject, string display)
        {
            var email = new MimeMessage();
            email.Sender = MailboxAddress.Parse(_email);
            email.From.Add(new MailboxAddress(display, _from));
            (to ?? new string[] { }).Where(t => !string.IsNullOrEmpty(t)).Select(t => t.Trim()).ToList().ForEach(t =>
            {
                email.To.Add(MailboxAddress.Parse(t));
            });
            (cc ?? new string[] { }).Where(t => !string.IsNullOrEmpty(t)).Select(t => t.Trim()).ToList().ForEach(t =>
            {
                if (MailboxAddress.TryParse(t, out var tt)) email.Cc.Add(tt);
            });
            (bcc ?? new string[] { }).Where(t => !string.IsNullOrEmpty(t)).Select(t => t.Trim()).ToList().ForEach(t =>
            {
                if (MailboxAddress.TryParse(t, out var tt)) email.Bcc.Add(tt);
            });
            email.Subject = subject;
            var builder = new BodyBuilder();
            builder.HtmlBody = htmlString;
            email.Body = builder.ToMessageBody();
            using var smtp = new SmtpClient();
            smtp.Connect(_smtp, _port, SocketOptions);
            smtp.Authenticate(_email, _pw);
            smtp.Send(email);
            smtp.Disconnect(true);
        }
        /// <summary>
        /// Simple Method validates the email format
        /// </summary>
        /// <param name="email">ex: user@example.com, invalid_email </param>
        /// <returns>returns true/false</returns>
        public static bool IsValidFormat(string email)
        {
            try
            {
                var tt = new System.Net.Mail.MailAddress(email);
                return tt.Address == email;
            }
            catch (System.Exception)
            {
                return false;
            }
        }
    }
}

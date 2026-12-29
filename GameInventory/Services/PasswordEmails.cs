using System.Net;

namespace GameInventory.Services;

/// <summary>An email's subject plus its plain-text and HTML versions.</summary>
public record EmailContent(string Subject, string Text, string Html);

/// <summary>
/// Wording and layout of the password emails. Styles are inline and the layout
/// uses tables because many email apps ignore anything more modern.
/// </summary>
public static class PasswordEmails
{
    public static EmailContent ResetLink(string email, string resetUrl, int validMinutes)
    {
        var validFor = validMinutes == 1 ? "1 minute" : $"{validMinutes} minutes";

        var text =
            $"""
            Reset your password

            We received a request to reset the password for your Game Inventory account ({email}).

            Open this link to choose a new password:
            {resetUrl}

            The link works once and expires in {validFor}.

            Didn't ask for this? You can ignore this email. Your password won't change.

            Game Inventory
            """;

        var url = WebUtility.HtmlEncode(resetUrl);
        var html = Layout(
            "Reset your password",
            $"The link expires in {validFor}.",
            $"""
            <p style="margin:0 0 24px;">We received a request to reset the password for your Game Inventory account (<strong>{WebUtility.HtmlEncode(email)}</strong>).</p>
            {Button("Choose a new password", url)}
            <p style="margin:0 0 24px;">The link works once and expires in {validFor}.</p>
            <p style="margin:0 0 24px;">Didn't ask for this? You can ignore this email. Your password won't change.</p>
            <p style="margin:0;font-size:12px;line-height:18px;color:#6b6570;">Button not working? Copy this link into your browser:<br>
            <a href="{url}" style="color:#5b4b9a;word-break:break-all;">{url}</a></p>
            """);

        return new EmailContent("Reset your Game Inventory password", text, html);
    }

    public static EmailContent PasswordChanged(string email, string forgotPasswordUrl)
    {
        var text =
            $"""
            Your password was changed

            The password for your Game Inventory account ({email}) was just changed.

            If this was you, there's nothing else to do.

            If it wasn't you, reset your password now:
            {forgotPasswordUrl}

            Game Inventory
            """;

        var html = Layout(
            "Your password was changed",
            "If this was you, there's nothing else to do.",
            $"""
            <p style="margin:0 0 24px;">The password for your Game Inventory account (<strong>{WebUtility.HtmlEncode(email)}</strong>) was just changed.</p>
            <p style="margin:0 0 24px;">If this was you, there's nothing else to do.</p>
            <p style="margin:0 0 16px;">If it wasn't you, reset your password now:</p>
            {Button("Reset my password", WebUtility.HtmlEncode(forgotPasswordUrl))}
            """);

        return new EmailContent("Your Game Inventory password was changed", text, html);
    }

    /// <param name="url">Already HTML-encoded.</param>
    private static string Button(string label, string url) =>
        $"""
        <table role="presentation" cellpadding="0" cellspacing="0" style="margin:0 0 24px;"><tr>
        <td style="background:#b3a8de;"><a href="{url}" style="display:inline-block;padding:14px 24px;color:#17131f;font-weight:bold;text-decoration:none;">{label}</a></td>
        </tr></table>
        """;

    /// <param name="preview">The snippet inboxes show next to the subject.</param>
    private static string Layout(string heading, string preview, string content) =>
        $"""
        <!DOCTYPE html>
        <html lang="en">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{heading}</title></head>
        <body style="margin:0;padding:0;background:#f4f1f5;">
        <div style="display:none;max-height:0;overflow:hidden;">{preview}</div>
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#f4f1f5;"><tr><td align="center" style="padding:32px 16px;">
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;font-family:Helvetica,Arial,sans-serif;font-size:15px;line-height:23px;color:#2a262c;">
        <tr><td style="background:#121012;padding:20px 32px;color:#f4f1f5;font-size:16px;font-weight:bold;">Game Inventory</td></tr>
        <tr><td style="background:#ffffff;padding:32px;">
        <h1 style="margin:0 0 16px;font-size:22px;line-height:28px;color:#121012;">{heading}</h1>
        {content}
        </td></tr>
        </table>
        </td></tr></table>
        </body>
        </html>
        """;
}

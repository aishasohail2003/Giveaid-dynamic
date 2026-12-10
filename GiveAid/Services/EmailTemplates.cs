using System.Net;

namespace GiveAid.Web.Services;

// Builds the HTML for every email the website sends
public static class EmailTemplates
{
    private const string Brand = "#6e1b2e";   // Give-AID burgundy
    private const string Dark = "#2e2026";

    private static string E(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    // Shared layout: header, white content card, footer.
    // Table-based with inline CSS, so it renders in Gmail, Outlook and mobile apps.
    private static string Wrap(string title, string contentHtml) => $@"
<!DOCTYPE html>
<html>
<body style=""margin:0;padding:0;background:#f7f1e8;font-family:Segoe UI,Arial,sans-serif;"">
  <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background:#f7f1e8;padding:24px 0;"">
    <tr><td align=""center"">
      <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;background:#ffffff;border-radius:8px;overflow:hidden;"">
        <tr>
          <td style=""background:{Brand};padding:24px 32px;"">
            <span style=""color:#ffffff;font-size:26px;font-weight:700;letter-spacing:1px;"">Give-AID</span><br/>
            <span style=""color:#f7f1e8;font-size:13px;"">Together we help the needy</span>
          </td>
        </tr>
        <tr>
          <td style=""padding:32px;color:{Dark};font-size:15px;line-height:1.6;"">
            <h2 style=""margin:0 0 16px 0;font-size:20px;color:{Brand};"">{E(title)}</h2>
            {contentHtml}
          </td>
        </tr>
        <tr>
          <td style=""background:#efe3d2;padding:20px 32px;font-size:12px;color:#6b7b7f;text-align:center;border-top:1px solid #e3d3bd;"">
            &copy; {DateTime.Now.Year} Give-AID. All rights reserved.<br/>
            You received this email because of activity on the Give-AID website.
          </td>
        </tr>
      </table>
    </td></tr>
  </table>
</body>
</html>";

    // Call-to-action button
    private static string Button(string text, string url) =>
        $@"<p style=""margin:24px 0;""><a href=""{E(url)}"" style=""background:{Brand};color:#ffffff;text-decoration:none;padding:12px 28px;border-radius:5px;font-weight:600;display:inline-block;"">{E(text)}</a></p>";

    // 1) Sent to the visitor after the Contact form is submitted
    public static string ContactAcknowledgement(string name, string subject) => Wrap(
        "We received your message",
        $@"<p>Dear {E(name)},</p>
           <p>Thank you for contacting Give-AID. We have received your message regarding
           <strong>&ldquo;{E(subject)}&rdquo;</strong> and our team will reply as soon as possible.</p>
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 2) Sent to the admin inbox when a Contact form arrives.
    //    Reply-To is set to the visitor by the controller, so one click answers them.
    public static string ContactNotification(string name, string email, string subject,
        string message, DateTime? sentOn = null) => Wrap(
        "New message from the Contact page",
        $@"<table role=""presentation"" cellpadding=""6"" cellspacing=""0"" style=""width:100%;font-size:14px;"">
             <tr><td style=""width:90px;color:#6b7b7f;"">From</td><td><strong>{E(name)}</strong> &lt;{E(email)}&gt;</td></tr>
             <tr><td style=""color:#6b7b7f;"">Subject</td><td>{E(subject)}</td></tr>
             <tr><td style=""color:#6b7b7f;"">Received</td><td>{(sentOn ?? DateTime.Now):dd MMM yyyy, hh:mm tt}</td></tr>
           </table>
           <div style=""margin-top:16px;padding:16px;background:#efe3d2;border-left:4px solid {Brand};white-space:pre-wrap;"">{E(message)}</div>
           <p style=""font-size:13px;color:#6b7b7f;"">Press Reply to answer {E(name)} directly.</p>");

    // 3) Welcome email after registration
    public static string Welcome(string name, string siteUrl) => Wrap(
        "Welcome to Give-AID",
        $@"<p>Dear {E(name)},</p>
           <p>Thank you for joining Give-AID. Your account is ready, and you can now donate to the
           causes you care about, raise queries and take part in our programs.</p>
           {Button("Visit Give-AID", siteUrl)}
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 4) Friend invitation
    public static string Invitation(string friendName, string inviterName, string? personalMessage, string registerUrl) => Wrap(
        $"{inviterName} invited you to join Give-AID",
        $@"<p>Hi {E(friendName)},</p>
           <p><strong>{E(inviterName)}</strong> thinks you would like to be part of Give-AID,
           a network of NGOs raising funds for children, education, health and other welfare causes.</p>
           {(string.IsNullOrWhiteSpace(personalMessage) ? "" :
              $@"<div style=""padding:14px 16px;background:#efe3d2;border-left:4px solid {Brand};font-style:italic;"">{E(personalMessage)}</div>")}
           {Button("Join the cause", registerUrl)}
           <p>Every contribution, big or small, helps someone in need.</p>");

    // 5) Donation receipt
    public static string DonationReceipt(string name, decimal amount, string cause, string transactionRef, DateTime date, string cardLast4) => Wrap(
        "Thank you for your donation",
        $@"<p>Dear {E(name)},</p>
           <p>Your generous donation has been received. Here is your receipt:</p>
           <table role=""presentation"" width=""100%"" cellpadding=""10"" cellspacing=""0"" style=""border:1px solid #e3d3bd;border-radius:6px;font-size:14px;"">
             <tr style=""background:#efe3d2;""><td>Transaction ID</td><td align=""right""><strong>{E(transactionRef)}</strong></td></tr>
             <tr><td>Date</td><td align=""right"">{date:dd MMM yyyy, hh:mm tt}</td></tr>
             <tr style=""background:#efe3d2;""><td>Cause</td><td align=""right"">{E(cause)}</td></tr>
             <tr><td>Card</td><td align=""right"">ending in {E(cardLast4)}</td></tr>
             <tr style=""background:#efe3d2;""><td><strong>Amount</strong></td><td align=""right""><strong style=""color:{Brand};font-size:16px;"">Rs. {amount:N2}</strong></td></tr>
           </table>
           <p>With your support, we can reach more people who need help.</p>
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 6) Admin reply to a user query
    public static string QueryReply(string name, string originalSubject, string reply) => Wrap(
        "Reply to your query",
        $@"<p>Dear {E(name)},</p>
           <p>Here is our response to your query <strong>&ldquo;{E(originalSubject)}&rdquo;</strong>:</p>
           <div style=""padding:16px;background:#efe3d2;border-left:4px solid {Brand};white-space:pre-wrap;"">{E(reply)}</div>
           <p>If you need anything else, just raise another query from the Help Centre.</p>
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");
    // Verification code, sent while the person is registering
    public static string VerificationCode(string name, string code, int minutesValid) => Wrap(
        "Verify your email address",
        $@"<p>Dear {E(name)},</p>
       <p>Thank you for registering with Give-AID. Enter this code on the website to verify your email address:</p>
       <p style=""margin:24px 0;text-align:center;"">
         <span style=""display:inline-block;background:#efe3d2;border:2px dashed {Brand};border-radius:8px;padding:14px 28px;font-size:34px;font-weight:700;letter-spacing:10px;color:{Brand};"">{E(code)}</span>
       </p>
       <p>This code expires in <strong>{minutesValid} minutes</strong>. If you did not try to register, you can safely ignore this email.</p>
       <p style=""font-size:13px;color:#6b7b7f;"">For your security, never share this code with anyone.</p>
       <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // Sent when someone uses "Forgot password" on the login page
    public static string PasswordResetCode(string name, string code, int minutesValid) => Wrap(
        "Reset your Give-AID password",
        $@"<p>Dear {E(name)},</p>
       <p>We received a request to reset the password for your Give-AID account.
       Enter this code on the website to choose a new password:</p>
       <p style=""margin:24px 0;text-align:center;"">
         <span style=""display:inline-block;background:#efe3d2;border:2px dashed {Brand};border-radius:8px;padding:14px 28px;font-size:34px;font-weight:700;letter-spacing:10px;color:{Brand};"">{E(code)}</span>
       </p>
       <p>This code expires in <strong>{minutesValid} minutes</strong>. If you did not ask to reset your password, you can safely ignore this email &mdash; your password will not change.</p>
       <p style=""font-size:13px;color:#6b7b7f;"">For your security, never share this code with anyone.</p>
       <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // Sent whenever a password is changed, so the owner notices unauthorised changes
    public static string PasswordChanged(string name, DateTime changedOn, string loginUrl) => Wrap(
        "Your Give-AID password was changed",
        $@"<p>Dear {E(name)},</p>
       <p>The password for your Give-AID account was <strong>changed successfully</strong> on
       <strong>{changedOn:dd MMM yyyy, hh:mm tt}</strong>.</p>
       <p>If you made this change, no further action is needed. You can sign in with your new password below.</p>
       {Button("Sign in to Give-AID", loginUrl)}
       <p style=""font-size:13px;color:#6b7b7f;"">If you did <strong>not</strong> change your password, please reset it immediately using
       the &ldquo;Forgot password&rdquo; link on the sign-in page, or contact our support team.</p>
       <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // Sent once the code is confirmed and the account exists
    public static string RegistrationSuccess(string name, string email, string siteUrl, string loginUrl) => Wrap(
        "Registration successful",
        $@"<p>Dear {E(name)},</p>
       <p>Your email has been verified and your Give-AID registration is <strong>successful</strong>.
       You can now donate to the causes you care about, raise queries and take part in our programs.</p>
       <table role=""presentation"" width=""100%"" cellpadding=""10"" cellspacing=""0"" style=""border:1px solid #e3d3bd;border-radius:6px;font-size:14px;"">
         <tr style=""background:#efe3d2;""><td>Name</td><td align=""right""><strong>{E(name)}</strong></td></tr>
         <tr><td>Email</td><td align=""right""><strong>{E(email)}</strong></td></tr>
       </table>
       {Button("Sign in to Give-AID", loginUrl)}
       <p style=""font-size:13px;color:#6b7b7f;"">Or visit us any time at <a href=""{E(siteUrl)}"" style=""color:{Brand};"">{E(siteUrl)}</a>.</p>
       <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 7) To the NGO right after it submits the registration request
    public static string NgoRequestReceived(string contactPerson, string organization) => Wrap(
        "We received your registration request",
        $@"<p>Dear {E(contactPerson)},</p>
           <p>Thank you for asking to register <strong>{E(organization)}</strong> with Give-AID.
           Your request is now <strong>pending review</strong> by our team.</p>
           <p>We will email you at this address as soon as a decision has been made.
           Until then your organisation is not shown on the website.</p>
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 8) To the admin inbox when a request arrives.
    //    Reply-To is set to the NGO by the controller, so one click answers them.
    public static string NgoRequestAdminNotice(string organization, string contactPerson, string email,
        string phone, string city, string description, DateTime submittedOn, string reviewUrl) => Wrap(
        "New NGO registration request",
        $@"<table role=""presentation"" cellpadding=""6"" cellspacing=""0"" style=""width:100%;font-size:14px;"">
             <tr><td style=""width:110px;color:#6b7b7f;"">Organisation</td><td><strong>{E(organization)}</strong></td></tr>
             <tr><td style=""color:#6b7b7f;"">Contact</td><td>{E(contactPerson)} &lt;{E(email)}&gt;</td></tr>
             <tr><td style=""color:#6b7b7f;"">Phone</td><td>{E(phone)}</td></tr>
             <tr><td style=""color:#6b7b7f;"">City</td><td>{E(city)}</td></tr>
             <tr><td style=""color:#6b7b7f;"">Received</td><td>{submittedOn:dd MMM yyyy, hh:mm tt}</td></tr>
           </table>
           <div style=""margin-top:16px;padding:16px;background:#f7faf9;border-left:4px solid {Brand};white-space:pre-wrap;"">{E(description)}</div>
           {Button("Review this request", reviewUrl)}
           <p style=""font-size:13px;color:#6b7b7f;"">The NGO stays hidden on the website until you approve it.
           Press Reply to write to {E(contactPerson)} directly.</p>");

    // 9) To the NGO when the admin approves the request
    public static string NgoApproved(string contactPerson, string organization, string partnersUrl) => Wrap(
        "Your NGO has been approved",
        $@"<p>Dear {E(contactPerson)},</p>
           <p>Good news! Your registration request for <strong>{E(organization)}</strong> has been
           <strong style=""color:{Brand};"">approved</strong>, and your organisation is now part of the Give-AID network.</p>
           <p>You can see it listed on our Our Partners page.</p>
           {Button("See the Our Partners page", partnersUrl)}
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");

    // 10) To the NGO when the admin rejects the request
    public static string NgoRejected(string contactPerson, string organization, string reason) => Wrap(
        "Update on your registration request",
        $@"<p>Dear {E(contactPerson)},</p>
           <p>Thank you for your interest in joining Give-AID. After reviewing the request for
           <strong>{E(organization)}</strong>, we are unable to approve it at this time.</p>
           <p><strong>Reason:</strong></p>
           <div style=""padding:16px;background:#f7faf9;border-left:4px solid {Brand};white-space:pre-wrap;"">{E(reason)}</div>
           <p>If you can address this, you are welcome to submit a new request, or reply to this
           email if you have questions.</p>
           <p>Warm regards,<br/><strong>The Give-AID Team</strong></p>");
}

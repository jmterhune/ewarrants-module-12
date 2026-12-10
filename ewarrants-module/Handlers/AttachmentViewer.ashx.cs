using tjc.Modules.eWarrants.Components;
using System;
using System.Web;

namespace tjc.Modules.eWarrants.Handlers
{
    /// <summary>
    /// Summary Displays attachments in the browser
    /// </summary>
    public class AttachmentViewer : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            try
            {
                // Code-level authorization (see CVE-2026-105519): signed in, and either the uploader,
                // a site admin, or someone who can view a warrant the attachment belongs to.
                DotNetNuke.Entities.Users.UserInfo user = WarrantAccess.GetSignedInUser(context);
                if (user == null)
                {
                    WarrantAccess.Deny(context, false);
                    return;
                }
                if (!Int32.TryParse(context.Request.QueryString["aid"], out int attachmentId))
                    throw new ArgumentException("Could Convert AttachmentID Query String to Integer");
                var ctl = new AttachmentController();
                Attachment attachment = ctl.GetAttachment(attachmentId);
                if (attachment == null || !CanViewAttachment(user, attachment, ctl))
                {
                    WarrantAccess.Deny(context, true);
                    return;
                }
                context.Response.Clear();
                context.Response.ContentType = "application/pdf";
                context.Response.AddHeader("content-disposition", "inline; filename=" + attachment.Description + ".pdf");
                context.Response.TransmitFile(attachment.FileName);
                context.Response.End();
                context.Response.Flush();              
            }
            catch (Exception ex)
            {
                context.Response.Write(" <html><body><h1>Error Processing File</h1><p>An error occurred processing the requested file.</p></body></html>");
                context.Response.Flush();
                context.Response.End();
                DotNetNuke.Services.Exceptions.Exceptions.LogException(ex);
            }
        }

        private static bool CanViewAttachment(DotNetNuke.Entities.Users.UserInfo user, Attachment attachment, AttachmentController ctl)
        {
            if (attachment.UserID == user.UserID || WarrantAccess.IsSiteAdmin(user)) return true;
            var wCtl = new WarrantController();
            foreach (AttachmentWarrantXref xref in ctl.GetAttachmentWarrantXrefs(attachment.FileID))
            {
                if (WarrantAccess.CanViewWarrant(user, wCtl.GetWarrant(xref.WarrantID))) return true;
            }
            return false;
        }

        public bool IsReusable
        {
            get
            {
                return false;
            }
        }
    }
}
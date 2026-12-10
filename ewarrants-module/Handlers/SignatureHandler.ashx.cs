using DotNetNuke.Entities.Users;
using DotNetNuke.Services.Exceptions;
using DotNetNuke.Web.Api.Internal;
using System;
using System.IO;
using System.Net;
using System.Web;
using tjc.Modules.eWarrants.Components;

namespace tjc.Modules.eWarrants.Handlers
{
    public class SignatureHandler : IHttpHandler
    {
        private readonly Encryptor encryptor = new Encryptor();
        private readonly FileController ctl = new FileController();
        private readonly UserInfo objUser = UserController.Instance.GetCurrentUserInfo();

        public void ProcessRequest(HttpContext context)
        {
            try
            {
                if (objUser == null || objUser.UserID <= 0)
                    throw new UnauthorizedAccessException("User not authenticated.");

                var actionType = context.Request.Params["actionType"];
                if (!string.IsNullOrEmpty(actionType))
                {
                    if (actionType == "delete")
                    {
                        var fileIdParam = context.Request.Params["fileId"];
                        if (string.IsNullOrEmpty(fileIdParam) || !Int32.TryParse(fileIdParam, out int fileId))
                            throw new ArgumentException("Invalid file ID for deletion.");

                        ValidateAntiForgeryToken(context);
                        // Only signature/initial images may be deleted here, and only by their
                        // uploader, a site admin or the module's admin judge (see CVE-2026-105519).
                        var existing = ctl.GetFile(fileId);
                        if (existing == null || existing.FileType != FileType.nonwarrant || !CanManageSignature(context, existing))
                            throw new HttpException(403, "Access denied.");
                        ctl.DeleteFile(fileId);
                        context.Response.ContentType = "text/plain";
                        context.Response.Write("Success");
                    }
                    else if (actionType == "insert")
                    {
                        if (context.Request.Files.Count == 0)
                            throw new ArgumentException("No file provided for upload.");

                        ValidateAntiForgeryToken(context);
                        var file = context.Request.Files[0];
                        if (string.IsNullOrEmpty(file.FileName) || file.ContentLength == 0)
                            throw new ArgumentException("Invalid or empty file.");

                        var fileId = InsertSignatureFile(file, objUser.UserID, true);
                        context.Response.ContentType = "text/plain";
                        context.Response.Write(fileId.ToString());
                    }
                    else
                    {
                        throw new ArgumentException("Invalid action type.");
                    }
                }
                else
                {
                    var encryptedValue = context.Request.QueryString["enc"];
                    if (string.IsNullOrEmpty(encryptedValue))
                        throw new ArgumentException("Invalid encryption string.");

                    if (!Int32.TryParse(encryptor.QueryStringDecode(encryptedValue, objUser.Username), out int fileId))
                        throw new ArgumentException("Could not convert decrypted FileID to integer.");

                    // The link token alone is not enough: only the judge who owns the signature, its
                    // uploader, a site admin or the module's admin judge may see the decrypted image.
                    var signatureFile = ctl.GetFile(fileId);
                    if (signatureFile == null || signatureFile.FileType != FileType.nonwarrant
                        || !(CanManageSignature(context, signatureFile) || IsOwnSignature(fileId)))
                        throw new HttpException(403, "Access denied.");
                    var imageData = GetImage(fileId);
                    context.Response.ContentType = "image/png";
                    context.Response.BinaryWrite(imageData);
                    context.Response.Flush();
                }
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
                context.Response.ContentType = "text/plain";
                context.Response.StatusCode = ex is HttpException ? (int)((HttpException)ex).GetHttpCode() : (int)HttpStatusCode.BadRequest;
                context.Response.Write(ex is HttpException ? "Error: " + ex.Message : "Error processing the request.");
                context.Response.End();
            }
        }

        public bool IsReusable => false;

        /// <summary>Uploader, site admin, or admin judge of the module named by "mid".</summary>
        private bool CanManageSignature(HttpContext context, Components.File file)
        {
            if (file.UploadedBy == objUser.UserID || WarrantAccess.IsSiteAdmin(objUser)) return true;
            Int32.TryParse(context.Request.Params["mid"], out int moduleId);
            return moduleId > 0 && WarrantAccess.IsAdminJudge(objUser, moduleId);
        }

        /// <summary>True when the file is the signed-in judge's own signature or initials.</summary>
        private bool IsOwnSignature(int fileId)
        {
            Judge judge = new JudgeController().GetJudge(objUser.UserID);
            return judge != null && (judge.SignatureFileID == fileId || judge.InitialFileID == fileId);
        }

        private byte[] GetImage(int id)
        {
            if (id <= 0)
                throw new ArgumentException("Invalid file ID.");

            var objWarrantImage = ctl.GetFile(id) ?? throw new InvalidOperationException("Signature file not found.");
            return encryptor.DecryptStream(objWarrantImage.Bytes);
        }

        private int InsertSignatureFile(HttpPostedFile file, int userID, bool persist)
        {
            if (file == null || userID <= 0)
                throw new ArgumentException("Invalid file or user ID.");

            var extension = Path.GetExtension(file.FileName)?.ToLower();
            //if (extension != ".png")
            //    throw new ArgumentException("Only PNG files are allowed for signatures.");

            var imageData = GetImageBytes(file.InputStream);
            var objFile = new Components.File
            {
                Bytes = imageData,
                UploadedBy = userID,
                Persist = persist,
                FileType = FileType.nonwarrant,
                UploadedDate = DateTime.Now
            };
            ctl.CreateFile(objFile);
            return objFile.FileID;
        }

        private byte[] GetImageBytes(Stream stream)
        {
            if (stream == null || stream.Length == 0)
                throw new ArgumentException("Empty file stream.");

            var buffer = new byte[stream.Length];
            stream.Read(buffer, 0, (int)stream.Length);
            return encryptor.EncryptStream(buffer);
        }

        private void ValidateAntiForgeryToken(HttpContext context)
        {
            var token = context.Request.Headers["RequestVerificationToken"];
            if (string.IsNullOrEmpty(token))
                throw new HttpException((int)HttpStatusCode.Forbidden, "Missing anti-forgery token.");
            var cookieToken = context.Request.Cookies["__RequestVerificationToken"]?.Value;
            if (string.IsNullOrEmpty(cookieToken))
                throw new HttpException((int)HttpStatusCode.Forbidden, "Missing anti-forgery cookie.");

            try
            {
                AntiForgery.Instance.Validate(cookieToken, token);
            }
            catch
            {
                throw new HttpException((int)HttpStatusCode.Forbidden, "Invalid anti-forgery token.");
            }
        }
    }
}
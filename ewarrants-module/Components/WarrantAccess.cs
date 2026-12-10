using DotNetNuke.Common.Utilities;
using DotNetNuke.Entities.Modules;
using DotNetNuke.Entities.Users;
using DotNetNuke.Services.Exceptions;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;

namespace tjc.Modules.eWarrants.Components
{
    /// <summary>
    /// Code-level authorization for the eWarrants handlers and pages. Every check here runs in
    /// code on each request, so access never depends on web.config or IIS URL rules (see
    /// CVE-2026-105519), and never trusts a user id, module id or file path sent by the browser.
    /// The rules mirror the warrant list: approved judges and admin judges see every warrant on
    /// their module, sergeants see their agencies' warrants, officers see their own.
    /// </summary>
    internal static class WarrantAccess
    {
        public const string TempSessionFolder = "~/ImageCache/TempSession/";

        /// <summary>The signed-in DNN user, or null for anonymous requests.</summary>
        public static UserInfo GetSignedInUser(HttpContext context)
        {
            if (context == null || !context.Request.IsAuthenticated) return null;
            UserInfo user = UserController.Instance.GetCurrentUserInfo();
            return user != null && user.UserID > 0 ? user : null;
        }

        public static bool IsSiteAdmin(UserInfo user)
        {
            return user != null && (user.IsSuperUser || user.IsInRole("Administrators"));
        }

        /// <summary>A module setting, checking tab-module settings first, as PortalModuleBase.Settings does.</summary>
        public static string GetModuleSetting(int moduleId, string key)
        {
            if (moduleId <= 0) return "";
            ModuleInfo module = ModuleController.Instance.GetModule(moduleId, Null.NullInteger, false);
            if (module == null) return "";
            object value = module.TabModuleSettings[key] ?? module.ModuleSettings[key];
            return value == null ? "" : value.ToString().Trim();
        }

        /// <summary>
        /// True when the user has a judge record on the module whose approval key was issued by the
        /// admin judge (the same test as ewarrantsModuleBase.IsJudge and the DocViewer page).
        /// </summary>
        public static bool IsApprovedJudge(UserInfo user, int moduleId)
        {
            if (user == null || moduleId <= 0) return false;
            string adminJudgeRole = GetModuleSetting(moduleId, "AdminJudge");
            if (adminJudgeRole.Length == 0) return false;
            try
            {
                Judge judge = new JudgeController().GetJudge(user.UserID, moduleId);
                if (judge == null || string.IsNullOrEmpty(judge.ApprovalKey)) return false;
                int.TryParse(new Encryptor().QueryStringDecode(judge.ApprovalKey, adminJudgeRole), out int judgeUserId);
                return judgeUserId == user.UserID;
            }
            catch (Exception ex)
            {
                Exceptions.LogException(ex);
                return false;
            }
        }

        public static bool IsAdminJudge(UserInfo user, int moduleId)
        {
            if (user == null) return false;
            string adminJudgeRole = GetModuleSetting(moduleId, "AdminJudge");
            return adminJudgeRole.Length > 0 && user.IsInRole(adminJudgeRole);
        }

        /// <summary>Only an approved judge on the warrant's own module may sign or reject it.</summary>
        public static bool CanReviewWarrant(UserInfo user, Warrant warrant)
        {
            return user != null && warrant != null && IsApprovedJudge(user, warrant.ModuleID);
        }

        /// <summary>
        /// Who may accept (Complete) or send back a signed warrant on the officer side: the officer who
        /// created it, a sergeant in its agency, or a site admin.
        /// </summary>
        public static bool CanAgencyReviewWarrant(UserInfo user, Warrant warrant)
        {
            if (user == null || warrant == null) return false;
            if (IsSiteAdmin(user) || warrant.CreatedByUserID == user.UserID) return true;
            string sergeantRole = GetModuleSetting(warrant.ModuleID, "SergeantRole");
            return sergeantRole.Length > 0 && user.IsInRole(sergeantRole)
                && new AgencyController().GetUserAgencyXref(user.UserID, warrant.AgencyID) != null;
        }

        /// <summary>Who may read a warrant, its file and its attachments.</summary>
        public static bool CanViewWarrant(UserInfo user, Warrant warrant)
        {
            if (user == null || warrant == null) return false;
            if (IsSiteAdmin(user) || warrant.CreatedByUserID == user.UserID) return true;
            if (IsApprovedJudge(user, warrant.ModuleID) || IsAdminJudge(user, warrant.ModuleID)) return true;
            string sergeantRole = GetModuleSetting(warrant.ModuleID, "SergeantRole");
            if (sergeantRole.Length > 0 && user.IsInRole(sergeantRole)
                && new AgencyController().GetUserAgencyXref(user.UserID, warrant.AgencyID) != null)
                return true;
            return false;
        }

        /// <summary>
        /// True when the path is a file directly inside the TempSession folder (or its "burned"
        /// subfolder when allowBurned is set) whose name begins with the given ASP.NET session id.
        /// Used to stop the browser from pointing the server at other files.
        /// </summary>
        public static bool IsSessionTempFile(string appRelativePath, string sessionId, bool allowBurned)
        {
            if (string.IsNullOrEmpty(appRelativePath) || string.IsNullOrEmpty(sessionId)) return false;
            string path = appRelativePath.Replace('\\', '/');
            string name;
            if (path.StartsWith(TempSessionFolder, StringComparison.OrdinalIgnoreCase))
                name = path.Substring(TempSessionFolder.Length);
            else
                return false;
            if (allowBurned && name.StartsWith("burned/", StringComparison.OrdinalIgnoreCase))
                name = name.Substring("burned/".Length);
            return IsSafeFileName(name) && name.StartsWith(sessionId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>A bare file name: letters, digits, dash, underscore and dots, no path or wildcards.</summary>
        public static bool IsSafeFileName(string name)
        {
            return !string.IsNullOrEmpty(name) && name.Length <= 200 && !name.Contains("..")
                && Regex.IsMatch(name, @"^[A-Za-z0-9_\-\.]+$");
        }

        /// <summary>Ends the request with the given status code (401 when not signed in, 403 otherwise).</summary>
        public static void Deny(HttpContext context, bool signedIn)
        {
            context.Response.Clear();
            context.Response.StatusCode = signedIn ? 403 : 401;
            context.Response.ContentType = "text/plain";
            context.Response.Write(signedIn ? "Access denied." : "You must be signed in.");
            context.ApplicationInstance.CompleteRequest();
        }
    }
}

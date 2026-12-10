using Atalasoft.Imaging.Codec;
using Atalasoft.Imaging.Codec.Pdf;
using Atalasoft.Imaging.WebControls;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Web;

namespace tjc.Modules.eWarrants.Handlers
{
    /// <summary>
    /// Summary description for WebDocumentViewerHandler
    /// </summary>
    public class WebDocumentViewerHandler : WebDocumentRequestHandler, IHttpHandler
    {
        // Re-implements IHttpHandler so every request is checked in code before Atalasoft serves or
        // saves a document (see CVE-2026-105519). Documents are only ever this session's temp files.
        void IHttpHandler.ProcessRequest(HttpContext context)
        {
            if (tjc.Modules.eWarrants.Components.WarrantAccess.GetSignedInUser(context) == null)
            {
                tjc.Modules.eWarrants.Components.WarrantAccess.Deny(context, false);
                return;
            }
            base.ProcessRequest(context);
        }

        bool IHttpHandler.IsReusable
        {
            get { return false; }
        }

        // This is a special storage we will be using to map client files back to file names
        private readonly ConcurrentDictionary<string, string> _renamedFilesMap = new ConcurrentDictionary<string, string>();

        static WebDocumentViewerHandler()
        {
            Atalasoft.Imaging.Codec.RegisteredDecoders.Decoders.Add(new Atalasoft.Imaging.Codec.Pdf.PdfDecoder() { Resolution = 200, RenderSettings = new RenderSettings() { AnnotationSettings = AnnotationRenderSettings.None } });
        }

        public WebDocumentViewerHandler()
        {
        }
    }
}
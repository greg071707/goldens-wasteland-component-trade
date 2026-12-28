// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NLog;

namespace GwFactionIcons
{
    // Saves approved pictures in the GitHub repo so the GW Faction Icons mod rebuilds and publishes itself.
    // Runs off the game thread; reports back through the callback (which the caller puts back on the game thread).
    public static class PictureUpload
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static bool Configured(IconsConfig c) { return !string.IsNullOrWhiteSpace(c.GitHubToken) && !string.IsNullOrWhiteSpace(c.GitHubRepo); }

        private static WebClient Client(IconsConfig c)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var wc = new WebClient { Encoding = Encoding.UTF8 };
            wc.Headers[HttpRequestHeader.UserAgent] = "GwFactionIcons";
            if (c != null)
            {
                wc.Headers[HttpRequestHeader.Authorization] = "Bearer " + c.GitHubToken.Trim();
                wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
            }
            return wc;
        }

        private static string Ext(byte[] b)
        {
            if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
            if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b.Length > 6 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F') return ".gif";
            if (b.Length > 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return ".webp";
            return null;
        }

        private static string Api(IconsConfig c, string file)
        {
            return "https://api.github.com/repos/" + c.GitHubRepo.Trim() + "/contents/" + c.GitHubFolder.Trim('/') + "/" + file;
        }

        private static string ShaOf(IconsConfig c, string file)
        {
            try
            {
                using (var wc = Client(c))
                    return (string)JObject.Parse(wc.DownloadString(Api(c, file) + "?ref=" + Uri.EscapeDataString(c.GitHubBranch)))["sha"];
            }
            catch (WebException) { return null; } // not there
        }

        // Downloads the picture and commits it as <code>.<ext>. done(ok, message).
        public static void Upload(IconsConfig c, string code, string url, string who, Action<bool, string> done)
        {
            Task.Run(() =>
            {
                try
                {
                    Uri u;
                    if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http"))
                    { done(false, "That isn't a link. Right-click the picture in Discord > Copy Link."); return; }
                    byte[] data;
                    using (var wc = Client(null)) data = wc.DownloadData(u);
                    if (data.Length > c.MaxPictureMB * 1024 * 1024) { done(false, "Picture is over " + c.MaxPictureMB + " MB."); return; }
                    var ext = Ext(data);
                    if (ext == null) { done(false, "That link isn't a PNG, JPG, GIF or WEBP picture."); return; }

                    // One picture per code: remove an older one with another extension.
                    foreach (var e in new[] { ".png", ".jpg", ".gif", ".webp" })
                        if (e != ext) Delete(c, code + e, "Replace picture " + code);

                    var file = code + ext;
                    var body = new JObject
                    {
                        ["message"] = "Faction icon " + code + " approved by " + who,
                        ["content"] = Convert.ToBase64String(data),
                        ["branch"] = c.GitHubBranch
                    };
                    var sha = ShaOf(c, file);
                    if (sha != null) body["sha"] = sha;
                    using (var wc = Client(c))
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        wc.UploadString(Api(c, file), "PUT", body.ToString(Formatting.None));
                    }
                    done(true, "Picture saved. The mod rebuilds and publishes itself in a few minutes; the icon goes live after the next restart.");
                }
                catch (WebException e)
                {
                    var status = e.Response is HttpWebResponse r ? (int)r.StatusCode : 0;
                    Log.Warn("GwFactionIcons: picture upload failed: " + status + " " + e.Message);
                    done(false, status == 401 || status == 403 || status == 404
                        ? "GitHub refused the save (token missing access?). Upload " + code + ".png by hand."
                        : "Couldn't get or save the picture (" + e.Message + "). Discord links expire: copy a fresh one.");
                }
                catch (Exception e)
                {
                    Log.Warn(e, "GwFactionIcons: picture upload failed");
                    done(false, "Picture save failed: " + e.Message);
                }
            });
        }

        // Removes a picture (revoked icons). Quietly does nothing if it isn't there.
        public static bool Delete(IconsConfig c, string file, string message)
        {
            var sha = ShaOf(c, file);
            if (sha == null) return false;
            var body = new JObject { ["message"] = message, ["sha"] = sha, ["branch"] = c.GitHubBranch };
            using (var wc = Client(c))
            {
                wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                wc.UploadString(Api(c, file), "DELETE", body.ToString(Formatting.None));
            }
            return true;
        }

        public static void DeleteAll(IconsConfig c, string code)
        {
            Task.Run(() =>
            {
                try { foreach (var e in new[] { ".png", ".jpg", ".gif", ".webp" }) Delete(c, code + e, "Faction icon " + code + " removed"); }
                catch (Exception e) { Log.Warn(e, "GwFactionIcons: picture delete failed"); }
            });
        }
    }
}

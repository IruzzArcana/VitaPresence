using DiscordRPC;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PresenceCommon.Types;
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace PresenceCommon
{
    public static class Utils
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private static string _cachedTitleId = "";
        private static string _cachedIconUrl = "";

        public static string UploadIconToLitterbox(string titleId, IPAddress vitaIp)
        {
            var imageBytes = _httpClient.GetByteArrayAsync($"http://{vitaIp}:{0xCAFE}/{titleId}.png").GetAwaiter().GetResult();

            string boundary = "----VitaPresence" + DateTime.Now.Ticks.ToString("x");
            using (var form = new MultipartFormDataContent(boundary))
            {
                // Remove quotes from boundary that C# adds automatically
                form.Headers.Remove("Content-Type");
                form.Headers.TryAddWithoutValidation("Content-Type", "multipart/form-data; boundary=" + boundary);

                var reqType = new StringContent("fileupload");
                reqType.Headers.ContentType = null;
                form.Add(reqType, "reqtype");

                var time = new StringContent("24h");
                time.Headers.ContentType = null;
                form.Add(time, "time");

                var imageContent = new ByteArrayContent(imageBytes);
                imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
                form.Add(imageContent, "fileToUpload", $"{titleId}.png");

                var response = _httpClient.PostAsync("https://litterbox.catbox.moe/resources/internals/api.php", form).GetAwaiter().GetResult();
                return response.Content.ReadAsStringAsync().GetAwaiter().GetResult().Trim();
            }
        }

        public static RichPresence CreateDiscordPresence(Title title, Timestamps time, IPAddress vitaIp, string state = "")
        {
            RichPresence presence = new RichPresence()
            {
                State = state
            };
            Assets assets = new Assets { };
            if (string.IsNullOrEmpty(title.TitleName) || string.IsNullOrEmpty(title.TitleID))
            {
                assets.LargeImageText = "LiveArea";
                presence.Details = "In the LiveArea";
            }
            else
            {
                assets.LargeImageText = title.TitleName;
                presence.Details = $"{title.TitleName}";
            }
            try
            {
                if (_cachedTitleId != title.TitleID)
                {
                    _cachedIconUrl = UploadIconToLitterbox(title.TitleID, vitaIp);
                    _cachedTitleId = title.TitleID;
                }
                assets.LargeImageKey = _cachedIconUrl;
            }
            catch (Exception)
            {
                assets.LargeImageKey = "playstation_app_icon";
            }
            presence.Assets = assets;
            presence.Timestamps = time;

            return presence;
        }
    }
}

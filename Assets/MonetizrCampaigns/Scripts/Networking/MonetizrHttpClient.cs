using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Core;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Missions;
using Monetizr.SDK.Rewards;
using Monetizr.SDK.Utils;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Monetizr.SDK.Networking
{
    /// <summary>
    /// Requests to the Monetizr API (settings, campaigns, claim, reset) and to the fallback ad endpoints (endpoint, VAST).
    /// They all go through UnityWebRequest, the platform's own network stack (NSURLSession on iOS), which copes with
    /// IPv6-only networks, VPN and DNS profiles, and a network that is still coming up when the app starts. The managed
    /// HttpClient used before did its own DNS and TLS on iOS, and failed there with NameResolutionFailure on some devices.
    /// Call it from the main thread, like any UnityWebRequest.
    /// </summary>
    internal class MonetizrHttpClient
    {
        // The API gives up on a slow request after ~31 s (500) and sometimes answers 200 just past 30 s: wait a bit longer.
        internal const int DefaultTimeoutSeconds = 40;

        public string userAgent;

        internal string currentApiKey;
        internal SettingsDictionary<string, string> GlobalSettings { get; set; } = new SettingsDictionary<string, string>();

        private string _baseApiUrl = "https://api.themonetizr.com";
        private string CampaignsApiUrl => _baseApiUrl + "/api/campaigns";
        private string SettingsApiUrl => _baseApiUrl + "/settings";
        private readonly string _baseTestApiUrl = "https://api-test.themonetizr.com";
        private readonly int _timeoutSeconds;

        // Requests in progress. Close aborts them (API key change, restart, quit).
        private static readonly HashSet<UnityWebRequest> PendingRequests = new HashSet<UnityWebRequest>();

        public MonetizrHttpClient (string apiKey, int timeout = DefaultTimeoutSeconds)
        {
            currentApiKey = apiKey;
            _timeoutSeconds = timeout;
        }

        internal void SetUserAgent (string _userAgent) 
        { 
            this.userAgent = _userAgent; 
        }

        internal void SetTestMode(bool testEnvironment)
        {
            if (testEnvironment) _baseApiUrl = _baseTestApiUrl;
        }

        internal void Close()
        {
            foreach (UnityWebRequest request in PendingRequests.ToArray()) request.Abort();
        }

        /// <summary>
        /// Sends one request. A failed request does not throw: <see cref="ApiResponse.failure"/> says why.
        /// Throws OperationCanceledException only when <paramref name="ct"/> is cancelled.
        /// </summary>
        internal static async Task<ApiResponse> SendAsync (string method, string url, IEnumerable<KeyValuePair<string, string>> headers, string jsonBody, int timeoutSeconds, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            ApiResponse response = new ApiResponse();
            UnityWebRequest request;

            try
            {
                UploadHandler upload = jsonBody != null ? new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody)) : null;
                request = new UnityWebRequest(url, method, new DownloadHandlerBuffer(), upload);
            }
            catch (Exception e)
            {
                response.failure = RequestFailure.Blocked;
                response.error = e.Message;
                return response;
            }

            using (request)
            {
                request.timeout = Mathf.Max(1, timeoutSeconds);
                if (jsonBody != null) request.SetRequestHeader("Content-Type", "application/json; charset=utf-8");

                if (headers != null)
                {
                    foreach (KeyValuePair<string, string> header in headers) request.SetRequestHeader(header.Key, header.Value ?? "");
                }

                UnityWebRequestAsyncOperation operation;

                try
                {
                    operation = request.SendWebRequest();
                }
                catch (InvalidOperationException e)
                {
                    // Plain http while "Allow downloads over HTTP" is off (the Unity 6 default, and ATS on iOS).
                    response.failure = RequestFailure.Blocked;
                    response.error = e.Message;
                    return response;
                }

                PendingRequests.Add(request);
                TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
                operation.completed += _ => done.TrySetResult(true);
                if (operation.isDone) done.TrySetResult(true);

                try
                {
                    // The token can fire on another thread (CancelAfter): there, only complete the task.
                    // The request is aborted below, back on the main thread.
                    using (ct.Register(() => done.TrySetCanceled()))
                    {
                        await done.Task;
                    }
                }
                catch (OperationCanceledException)
                {
                    request.Abort();
                    throw new OperationCanceledException(ct);
                }
                finally
                {
                    PendingRequests.Remove(request);
                }

                response.statusCode = request.responseCode;
                response.text = request.downloadHandler?.text ?? "";
                response.error = request.error ?? "";
                response.failure = ClassifyFailure(request.result, request.error);
                return response;
            }
        }

        /// <summary>Why a finished UnityWebRequest failed, from its result and error message (the same messages on every platform).</summary>
        internal static RequestFailure ClassifyFailure (UnityWebRequest.Result result, string error)
        {
            switch (result)
            {
                case UnityWebRequest.Result.Success:
                    return RequestFailure.None;
                case UnityWebRequest.Result.ProtocolError:
                case UnityWebRequest.Result.DataProcessingError:
                    return RequestFailure.Http;
            }

            string message = (error ?? "").ToLowerInvariant();
            if (message.Contains("resolve")) return RequestFailure.Dns;
            if (message.Contains("timeout") || message.Contains("timed out")) return RequestFailure.Timeout;
            if (message.Contains("ssl") || message.Contains("tls") || message.Contains("certificate")) return RequestFailure.Tls;
            if (message.Contains("abort")) return RequestFailure.Cancelled;
            return RequestFailure.Connection;
        }

        private static string Describe (ApiResponse response)
        {
            string what = response.failure == RequestFailure.Http ? $"HTTP {response.statusCode}" : $"{response.failure} failure";
            return string.IsNullOrEmpty(response.error) ? what : $"{what} ({response.error})";
        }

        // Fallback endpoint URLs carry the device IP and location in their query: keep it out of the logs.
        private static string WithoutQuery (string url)
        {
            int query = url.IndexOf('?');
            return query < 0 ? url : url.Substring(0, query);
        }

        /// <summary>GET without the SDK headers (fallback ad endpoints). Returns (false, "") when anything fails.</summary>
        public static async Task<(bool isSuccess,string content)> DownloadUrlAsString (string url)
        {
            ApiResponse response = await SendAsync("GET", url, null, null, DefaultTimeoutSeconds);

            if (!response.IsSuccess)
            {
                MonetizrLogger.PrintError($"Request failed: {Describe(response)} - GET {WithoutQuery(url)}");
                return (false, "");
            }

            MonetizrLogger.Print($"Download response is: {response.text} {response.statusCode}");
            if (response.text.Length == 0) return (false,"");
            return (true, response.text);
        }

        /// <summary>
        /// GET to the Monetizr API. Returns "" when the server answers with an error status.
        /// Throws <see cref="ApiRequestException"/> when the server could not be reached at all.
        /// </summary>
        internal async Task<string> GetResponseStringFromUrl (string url)
        {
            MonetizrLogger.Print($"Sent request: GET {url}");
            float start = Time.realtimeSinceStartup;
            ApiResponse response = await SendAsync("GET", url, NetworkingUtils.GenerateRequestHeaders(currentApiKey), null, _timeoutSeconds);
            string seconds = (Time.realtimeSinceStartup - start).ToString("0.0", CultureInfo.InvariantCulture);

            if (response.failure != RequestFailure.None && response.failure != RequestFailure.Http)
            {
                throw new ApiRequestException(response.failure, $"{Describe(response)} after {seconds} s - GET {WithoutQuery(url)} (connection: {NetworkingUtils.GetInternetConnectionType()})");
            }

            MonetizrLogger.Print($"Response is: {response.statusCode} ({seconds} s)");
            MonetizrLogger.Print(response.text);

            if (response.failure == RequestFailure.Http)
            {
                MonetizrLogger.PrintError($"GetStringFromUrl failed with code {response.statusCode} for {url}");
                return "";
            }

            return response.text;
        }

        public static async Task<byte[]> DownloadAssetData (string url, Action onDownloadFailed = null)
        {
            if (LocalTestCampaignManager.IsLocalAsset(url))
            {
                MonetizrLogger.Print("LOCALTEST ASSET: " + url);
                return LocalTestCampaignManager.LoadLocalAsset(url);
            }

            UnityWebRequest uwr = UnityWebRequest.Get(url);
            uwr.timeout = 10;

            var operation = uwr.SendWebRequest();
            var tcs = new TaskCompletionSource<bool>();
            operation.completed += _ => tcs.TrySetResult(true);
            if (operation.isDone)tcs.TrySetResult(true);
            await tcs.Task;

            if (uwr.result == UnityWebRequest.Result.ConnectionError || uwr.result == UnityWebRequest.Result.ProtocolError || uwr.result == UnityWebRequest.Result.DataProcessingError)
            {
                MonetizrLogger.PrintError("Asset failed downloading. Error: " + uwr.error + " / URL: " + url, true);
                onDownloadFailed?.Invoke();
                return null;
            }

            return uwr.downloadHandler.data;
        }

        internal async Task GetGlobalSettings ()
        {
            GlobalSettings = await DownloadGlobalSettings();
            GlobalSettings = ParameterChecker.TEMPORARY_ConvertNewParameters(GlobalSettings);
            _baseApiUrl = GlobalSettings.GetParam("base_api_endpoint",_baseApiUrl);
            MonetizrLogger.Print($"Api endpoint: {_baseApiUrl}");
        }

        private async Task<SettingsDictionary<string, string>> DownloadGlobalSettings ()
        {
            string responseString = await GetResponseStringFromUrl(SettingsApiUrl);

            if (string.IsNullOrEmpty(responseString))
            {
                MonetizrLogger.PrintError("Global Settings were not obtained", true);
                return new SettingsDictionary<string, string>();
            }

            MonetizrLogger.Print("Global Settings: " + responseString, true);
            return new SettingsDictionary<string, string>(MonetizrUtils.ParseContentString(responseString));
        }

        internal async Task<List<ServerCampaign>> GetList ()
        {
            string responseString = await GetResponseStringFromUrl(CampaignsApiUrl);
            if (string.IsNullOrEmpty(responseString)) return new List<ServerCampaign>();

            Campaigns.Campaigns campaigns = JsonUtility.FromJson<Campaigns.Campaigns>("{\"campaigns\":" + responseString + "}");
            if (campaigns == null) return new List<ServerCampaign>();

            MonetizrLogger.Print("Received Campaigns Count: " + campaigns.campaigns.Count);
            return campaigns.campaigns;
        }

        internal async Task ResetCampaign (string campaignId, CancellationToken ct, Action onSuccess = null, Action onFailure = null)
        {
            string url = $"{CampaignsApiUrl}/{campaignId}/reset";
            ApiResponse response = await SendAsync("GET", url, NetworkingUtils.GenerateRequestHeaders(currentApiKey), null, _timeoutSeconds, ct);
            MonetizrLogger.Print($"Reset response: {response.IsSuccess} -- {Describe(response)} -- {response.text}");

            if (response.IsSuccess)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onFailure?.Invoke();
            }
        }

        internal async Task ClaimReward (ServerCampaign challenge, CancellationToken ct, Action onSuccess = null, Action onFailure = null)
        {
            string url = $"{CampaignsApiUrl}/{challenge.id}/claim";
            string content = string.Empty;

            if (MonetizrManager.temporaryEmail != null && MonetizrManager.temporaryEmail.Length > 0)
            {
                bool ingame = MonetizrInstance.Instance.temporaryRewardTypeSelection == RewardSelectionType.Product ? false : true;
                Reward reward = challenge.rewards.Find((Reward r) => { return r.in_game_only == ingame; });

                if (reward == null)
                {
                    MonetizrLogger.PrintError($"Product reward doesn't found for campaign {ingame}");
                    onFailure?.Invoke();
                    return;
                }

                MonetizrLogger.Print($"Reward {reward.id} found in_game_only {reward.in_game_only}");
                content = $"{{\"email\":\"{MonetizrManager.temporaryEmail}\",\"reward_id\":\"{reward.id}\"}}";
                MonetizrManager.temporaryEmail = "";
            }

            MonetizrLogger.Print($"Request: POST {url} content:\n[{content}]");
            ApiResponse response = await SendAsync("POST", url, NetworkingUtils.GenerateRequestHeaders(currentApiKey), content, _timeoutSeconds, ct);
            if (response.IsSuccess)
            {
                MonetizrLogger.Print($"Response: {response.statusCode} -- {response.text}");
                onSuccess?.Invoke();
            }
            else
            {
                MonetizrLogger.PrintError($"Claim failed: {Describe(response)} -- {response.text}");
                onFailure?.Invoke();
            }
        }

        public static async Task<string> DownloadVastXmlAsync (string vastUrl, int timeoutMs = 5000)
        {
            if (string.IsNullOrEmpty(vastUrl))
            {
                MonetizrLogger.Print("VastDownloader - VAST URL is null or empty.");
                return null;
            }

            // Its own timeout: this used to change the timeout of the HttpClient shared with every API request.
            MonetizrLogger.Print($"VastDownloader - Downloading VAST from: {vastUrl}");
            ApiResponse response = await SendAsync("GET", vastUrl, null, null, Mathf.CeilToInt(timeoutMs / 1000f));

            if (!response.IsSuccess)
            {
                MonetizrLogger.Print($"VastDownloader - Failed to download VAST: {Describe(response)}");
                return null;
            }

            MonetizrLogger.Print($"VastDownloader - VAST XML: " + response.text);
            return response.text;
        }

    }

}
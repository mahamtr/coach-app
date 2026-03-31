using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CoachApp.Modules.Connectors;
using Microsoft.Extensions.Options;

namespace CoachApp.Infrastructure.Garmin;

internal sealed class GarminPrivateApiClient
{
    private const string ClientId = "GCM_ANDROID_DARK";
    private const string AndroidAudience = "GARMIN_CONNECT_MOBILE_ANDROID_DI";
    private const string OAuthConsumerUrl = "https://thegarth.s3.amazonaws.com/oauth_consumer.json";
    private const string SsoMobileUserAgent = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_7 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148";
    private const string ApiUserAgent = "GCM-iOS-5.22.1.4";
    private const string OAuthUserAgent = "com.garmin.android.apps.connectmobile";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly GarminOptions options;
    private readonly CookieContainer cookieContainer;
    private readonly HttpClient httpClient;
    private readonly string domain;

    private GarminPrivateApiClient(GarminOptions options, string domain, CookieContainer cookieContainer)
    {
        this.options = options;
        this.domain = domain;
        this.cookieContainer = cookieContainer;
        var handler = new HttpClientHandler
        {
            CookieContainer = cookieContainer,
            AutomaticDecompression = DecompressionMethods.All
        };
        httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
        };
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(ApiUserAgent);
    }

    public static GarminPrivateApiClient Create(GarminOptions options, bool isChinaAccount)
    {
        var domain = isChinaAccount ? options.ChinaDomain : options.Domain;
        return new GarminPrivateApiClient(options, domain, new CookieContainer());
    }

    public static GarminPrivateApiClient FromPendingMfaState(GarminOptions options, PendingMfaState state)
    {
        var cookieContainer = new CookieContainer();
        foreach (var cookie in state.Cookies)
        {
            cookieContainer.Add(new Cookie(cookie.Name, cookie.Value, cookie.Path, cookie.Domain));
        }

        return new GarminPrivateApiClient(options, state.Domain, cookieContainer);
    }

    public static GarminPrivateApiClient FromAccount(GarminOptions options, GarminConnectorAccount account)
    {
        return new GarminPrivateApiClient(options, account.Domain, new CookieContainer());
    }

    public async Task<GarminLoginAttemptResult> StartLoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var loginParams = new Dictionary<string, string>
        {
            ["clientId"] = ClientId,
            ["locale"] = "en-US",
            ["service"] = $"https://mobile.integration.{domain}/gcm/android"
        };

        var response = await SendJsonAsync(
            HttpMethod.Post,
            BuildUri($"https://sso.{domain}/mobile/api/login", loginParams),
            new
            {
                username = email,
                password,
                rememberMe = false,
                captchaToken = ""
            },
            CreateSsoHeaders(),
            cancellationToken);

        var type = response["responseStatus"]?["type"]?.GetValue<string>() ?? "UNKNOWN";
        if (string.Equals(type, "SUCCESSFUL", StringComparison.OrdinalIgnoreCase))
        {
            var ticket = response["serviceTicketId"]?.GetValue<string>() ?? throw new InvalidOperationException("Garmin login did not return a service ticket.");
            return await CompleteLoginAsync(ticket, cancellationToken);
        }

        if (string.Equals(type, "MFA_REQUIRED", StringComparison.OrdinalIgnoreCase))
        {
            var state = new PendingMfaState(
                domain,
                response["customerMfaInfo"]?["mfaLastMethodUsed"]?.GetValue<string>() ?? "email",
                loginParams,
                ReadCookies());
            return GarminLoginAttemptResult.NeedsMfa(state);
        }

        var message = response["responseStatus"]?["message"]?.GetValue<string>() ?? "Garmin login failed.";
        throw new InvalidOperationException(message);
    }

    public async Task<GarminLoginAttemptResult> CompleteMfaAsync(PendingMfaState pendingMfaState, string code, CancellationToken cancellationToken)
    {
        var response = await SendJsonAsync(
            HttpMethod.Post,
            BuildUri($"https://sso.{domain}/mobile/api/mfa/verifyCode", pendingMfaState.LoginParams),
            new
            {
                mfaMethod = pendingMfaState.MfaMethod,
                mfaVerificationCode = code,
                rememberMyBrowser = false,
                reconsentList = Array.Empty<string>(),
                mfaSetup = false
            },
            CreateSsoHeaders(),
            cancellationToken);

        var ticket = response["serviceTicketId"]?.GetValue<string>() ?? throw new InvalidOperationException("Garmin MFA verification did not return a service ticket.");
        return await CompleteLoginAsync(ticket, cancellationToken);
    }

    public async Task RefreshAccessTokenAsync(GarminConnectorAccount account, CancellationToken cancellationToken)
    {
        if (account.OAuth2AccessTokenExpiresUtc.HasValue && account.OAuth2AccessTokenExpiresUtc > DateTimeOffset.UtcNow.AddMinutes(2))
        {
            return;
        }

        var consumer = await GetOAuthConsumerAsync(cancellationToken);
        var response = await SendOAuth1Async(
            HttpMethod.Post,
            $"https://connectapi.{account.Domain}/oauth-service/oauth/exchange/user/2.0",
            consumer.ConsumerKey,
            consumer.ConsumerSecret,
            account.OAuth1Token,
            account.OAuth1TokenSecret,
            string.IsNullOrWhiteSpace(account.MfaToken)
                ? new Dictionary<string, string>()
                : new Dictionary<string, string> { ["mfa_token"] = account.MfaToken },
            cancellationToken);

        var token = await ParseJsonAsync(response, cancellationToken)
            ?? throw new InvalidOperationException("Garmin token refresh did not return a token payload.");
        ApplyOAuth2Tokens(account, token);
    }

    public async Task<JsonArray> GetActivitiesByDateAsync(GarminConnectorAccount account, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        await RefreshAccessTokenAsync(account, cancellationToken);

        var start = 0;
        const int limit = 100;
        var results = new JsonArray();

        while (true)
        {
            var uri = BuildUri($"https://connectapi.{account.Domain}/activitylist-service/activities/search/activities", new Dictionary<string, string>
            {
                ["startDate"] = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["endDate"] = endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["start"] = start.ToString(CultureInfo.InvariantCulture),
                ["limit"] = limit.ToString(CultureInfo.InvariantCulture),
                ["sortOrder"] = "asc"
            });

            var node = await SendAuthorizedAsync(account, HttpMethod.Get, uri, null, cancellationToken);
            if (node is not JsonArray page || page.Count == 0)
            {
                break;
            }

            foreach (var item in page)
            {
                results.Add(item?.DeepClone());
            }

            if (page.Count < limit)
            {
                break;
            }

            start += limit;
        }

        return results;
    }

    public Task<JsonNode?> GetActivityAsync(GarminConnectorAccount account, string activityId, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(account, HttpMethod.Get, $"https://connectapi.{account.Domain}/activity-service/activity/{activityId}", null, cancellationToken);
    }

    public Task<JsonNode?> GetActivityDetailsAsync(GarminConnectorAccount account, string activityId, CancellationToken cancellationToken)
    {
        var uri = BuildUri($"https://connectapi.{account.Domain}/activity-service/activity/{activityId}/details", new Dictionary<string, string>
        {
            ["maxChartSize"] = "2000",
            ["maxPolylineSize"] = "4000"
        });
        return SendAuthorizedAsync(account, HttpMethod.Get, uri, null, cancellationToken);
    }

    public async Task<ActivityFileDownload?> DownloadPrimaryActivityFileAsync(GarminConnectorAccount account, string activityId, CancellationToken cancellationToken)
    {
        await RefreshAccessTokenAsync(account, cancellationToken);

        foreach (var candidate in new[]
        {
            new { Path = $"/download-service/files/activity/{activityId}", FileType = "original", Extension = ".zip", ContentType = "application/zip" },
            new { Path = $"/download-service/export/tcx/activity/{activityId}", FileType = "tcx", Extension = ".tcx", ContentType = "application/xml" }
        })
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"https://connectapi.{account.Domain}{candidate.Path}");
                request.Headers.Authorization = new AuthenticationHeaderValue(account.OAuth2TokenType, account.OAuth2AccessToken);
                request.Headers.UserAgent.ParseAdd(ApiUserAgent);

                using var response = await httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    continue;
                }

                var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                return new ActivityFileDownload(candidate.FileType, candidate.Extension, candidate.ContentType, bytes);
            }
            catch
            {
                // Try the next preferred format.
            }
        }

        return null;
    }

    public Task<JsonNode?> GetSleepDataAsync(GarminConnectorAccount account, DateOnly day, CancellationToken cancellationToken)
    {
        var uri = BuildUri($"https://connectapi.{account.Domain}/wellness-service/wellness/dailySleepData/{account.DisplayName}", new Dictionary<string, string>
        {
            ["date"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["nonSleepBufferMinutes"] = "60"
        });
        return SendAuthorizedAsync(account, HttpMethod.Get, uri, null, cancellationToken);
    }

    public Task<JsonNode?> GetRestingHeartRateDataAsync(GarminConnectorAccount account, DateOnly day, CancellationToken cancellationToken)
    {
        var date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var uri = BuildUri($"https://connectapi.{account.Domain}/userstats-service/wellness/daily/{account.DisplayName}", new Dictionary<string, string>
        {
            ["fromDate"] = date,
            ["untilDate"] = date,
            ["metricId"] = "60"
        });
        return SendAuthorizedAsync(account, HttpMethod.Get, uri, null, cancellationToken);
    }

    public Task<JsonNode?> GetStressDataAsync(GarminConnectorAccount account, DateOnly day, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(account, HttpMethod.Get, $"https://connectapi.{account.Domain}/wellness-service/wellness/dailyStress/{day:yyyy-MM-dd}", null, cancellationToken);
    }

    public Task<JsonNode?> GetBodyBatteryAsync(GarminConnectorAccount account, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var uri = BuildUri($"https://connectapi.{account.Domain}/wellness-service/wellness/bodyBattery/reports/daily", new Dictionary<string, string>
        {
            ["startDate"] = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["endDate"] = endDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        });
        return SendAuthorizedAsync(account, HttpMethod.Get, uri, null, cancellationToken);
    }

    public Task<JsonNode?> GetProfileAsync(GarminConnectorAccount account, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(account, HttpMethod.Get, $"https://connectapi.{account.Domain}/userprofile-service/socialProfile", null, cancellationToken);
    }

    public Task<JsonNode?> GetUserSettingsAsync(GarminConnectorAccount account, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(account, HttpMethod.Get, $"https://connectapi.{account.Domain}/userprofile-service/userprofile/user-settings", null, cancellationToken);
    }

    public Task<JsonNode?> UploadWorkoutAsync(GarminConnectorAccount account, JsonObject workoutPayload, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(account, HttpMethod.Post, $"https://connectapi.{account.Domain}/workout-service/workout", workoutPayload, cancellationToken);
    }

    public Task<JsonNode?> ScheduleWorkoutAsync(GarminConnectorAccount account, string workoutId, DateOnly date, CancellationToken cancellationToken)
    {
        return SendAuthorizedAsync(
            account,
            HttpMethod.Post,
            $"https://connectapi.{account.Domain}/workout-service/schedule/{workoutId}",
            new JsonObject { ["date"] = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) },
            cancellationToken);
    }

    private async Task<GarminLoginAttemptResult> CompleteLoginAsync(string ticket, CancellationToken cancellationToken)
    {
        var consumer = await GetOAuthConsumerAsync(cancellationToken);

        try
        {
            await SendAsync(
                HttpMethod.Get,
                $"https://sso.{domain}/portal/sso/embed",
                null,
                new Dictionary<string, string>
                {
                    ["User-Agent"] = SsoMobileUserAgent,
                    ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
                    ["Accept-Language"] = "en-US,en;q=0.9",
                    ["Sec-Fetch-Mode"] = "navigate",
                    ["Sec-Fetch-Dest"] = "document",
                    ["Sec-Fetch-Site"] = "same-origin"
                },
                cancellationToken);
        }
        catch
        {
            // Best effort only.
        }

        var preauthResponse = await SendOAuth1Async(
            HttpMethod.Get,
            $"https://connectapi.{domain}/oauth-service/oauth/preauthorized",
            consumer.ConsumerKey,
            consumer.ConsumerSecret,
            null,
            null,
            new Dictionary<string, string>
            {
                ["ticket"] = ticket,
                ["login-url"] = $"https://mobile.integration.{domain}/gcm/android",
                ["accepts-mfa-tokens"] = "true"
            },
            cancellationToken);

        var oauth1Fields = ParseQueryString(await preauthResponse.Content.ReadAsStringAsync(cancellationToken));
        var oauth1Token = oauth1Fields.TryGetValue("oauth_token", out var oauthToken) ? oauthToken : throw new InvalidOperationException("Garmin OAuth1 token was missing.");
        var oauth1Secret = oauth1Fields.TryGetValue("oauth_token_secret", out var oauthSecret) ? oauthSecret : throw new InvalidOperationException("Garmin OAuth1 token secret was missing.");
        var mfaToken = oauth1Fields.TryGetValue("mfa_token", out var parsedMfaToken) ? parsedMfaToken : string.Empty;

        var exchangeResponse = await SendOAuth1Async(
            HttpMethod.Post,
            $"https://connectapi.{domain}/oauth-service/oauth/exchange/user/2.0",
            consumer.ConsumerKey,
            consumer.ConsumerSecret,
            oauth1Token,
            oauth1Secret,
            string.IsNullOrWhiteSpace(mfaToken)
                ? new Dictionary<string, string> { ["audience"] = AndroidAudience }
                : new Dictionary<string, string> { ["audience"] = AndroidAudience, ["mfa_token"] = mfaToken },
            cancellationToken);
        var oauth2Token = await ParseJsonAsync(exchangeResponse, cancellationToken)
            ?? throw new InvalidOperationException("Garmin OAuth2 exchange did not return a token payload.");

        var temporaryAccount = new GarminConnectorAccount
        {
            AthleteId = string.Empty,
            ExternalAthleteId = string.Empty,
            Email = string.Empty,
            Domain = domain,
            OAuthConsumerKey = consumer.ConsumerKey,
            OAuthConsumerSecret = consumer.ConsumerSecret,
            OAuth1Token = oauth1Token,
            OAuth1TokenSecret = oauth1Secret,
            MfaToken = mfaToken
        };
        ApplyOAuth2Tokens(temporaryAccount, oauth2Token);

        var profile = await GetProfileAsync(temporaryAccount, cancellationToken) as JsonObject;
        var settings = await GetUserSettingsAsync(temporaryAccount, cancellationToken) as JsonObject;

        return GarminLoginAttemptResult.Completed(
            temporaryAccount,
            profile,
            settings);
    }

    private async Task<JsonNode?> SendAuthorizedAsync(GarminConnectorAccount account, HttpMethod method, string uri, JsonNode? payload, CancellationToken cancellationToken)
    {
        await RefreshAccessTokenAsync(account, cancellationToken);

        using var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue(account.OAuth2TokenType, account.OAuth2AccessToken);
        request.Headers.UserAgent.ParseAdd(ApiUserAgent);

        if (payload is not null)
        {
            request.Content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
        }

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await ParseJsonAsync(response, cancellationToken);
    }

    private async Task<JsonObject> SendJsonAsync(HttpMethod method, string uri, object payload, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json")
        };

        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await ParseJsonAsync(response, cancellationToken) as JsonObject) ?? new JsonObject();
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, HttpContent? content, IReadOnlyDictionary<string, string> headers, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = content };
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return response;
    }

    private async Task<HttpResponseMessage> SendOAuth1Async(
        HttpMethod method,
        string baseUri,
        string consumerKey,
        string consumerSecret,
        string? token,
        string? tokenSecret,
        IDictionary<string, string> parameters,
        CancellationToken cancellationToken)
    {
        var uri = method == HttpMethod.Get ? BuildUri(baseUri, parameters) : baseUri;
        using var request = new HttpRequestMessage(method, uri);
        request.Headers.TryAddWithoutValidation("User-Agent", OAuthUserAgent);

        if (method == HttpMethod.Post)
        {
            request.Content = new FormUrlEncodedContent(parameters);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
        }

        var authorization = OAuth1SignatureHelper.CreateAuthorizationHeader(method.Method, baseUri, parameters, consumerKey, consumerSecret, token, tokenSecret);
        request.Headers.TryAddWithoutValidation("Authorization", authorization);

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return response;
    }

    private async Task<OAuthConsumer> GetOAuthConsumerAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(OAuthConsumerUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        var consumer = await ParseJsonAsync(response, cancellationToken) as JsonObject;
        return new OAuthConsumer(
            consumer?["consumer_key"]?.GetValue<string>() ?? throw new InvalidOperationException("Garmin OAuth consumer key missing."),
            consumer?["consumer_secret"]?.GetValue<string>() ?? throw new InvalidOperationException("Garmin OAuth consumer secret missing."));
    }

    private IReadOnlyList<SerializableCookie> ReadCookies()
    {
        var cookies = new List<SerializableCookie>();
        foreach (Cookie cookie in cookieContainer.GetCookies(new Uri($"https://sso.{domain}")))
        {
            cookies.Add(new SerializableCookie(cookie.Name, cookie.Value, cookie.Domain, cookie.Path));
        }

        return cookies;
    }

    private static void ApplyOAuth2Tokens(GarminConnectorAccount account, JsonNode token)
    {
        var accessExpiresIn = token["expires_in"]?.GetValue<int>() ?? 0;
        var refreshExpiresIn = token["refresh_token_expires_in"]?.GetValue<int>() ?? 0;
        account.OAuth2AccessToken = token["access_token"]?.GetValue<string>() ?? string.Empty;
        account.OAuth2RefreshToken = token["refresh_token"]?.GetValue<string>() ?? string.Empty;
        account.OAuth2TokenType = token["token_type"]?.GetValue<string>() ?? "Bearer";
        account.OAuth2AccessTokenExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(accessExpiresIn);
        account.OAuth2RefreshTokenExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(refreshExpiresIn);
    }

    private static async Task<JsonNode?> ParseJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    private static IReadOnlyDictionary<string, string> CreateSsoHeaders()
    {
        return new Dictionary<string, string>
        {
            ["User-Agent"] = SsoMobileUserAgent,
            ["Accept"] = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
            ["Accept-Language"] = "en-US,en;q=0.9",
            ["Sec-Fetch-Mode"] = "navigate",
            ["Sec-Fetch-Dest"] = "document"
        };
    }

    private static string BuildUri(string baseUri, IEnumerable<KeyValuePair<string, string>> query)
    {
        var separator = baseUri.Contains('?') ? "&" : "?";
        return baseUri + separator + string.Join("&", query.Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value)}"));
    }

    private static Dictionary<string, string> ParseQueryString(string value)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in value.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pieces = part.Split('=', 2);
            var key = Uri.UnescapeDataString(pieces[0]);
            var parsedValue = pieces.Length > 1 ? Uri.UnescapeDataString(pieces[1]) : string.Empty;
            result[key] = parsedValue;
        }

        return result;
    }

    internal sealed record PendingMfaState(
        string Domain,
        string MfaMethod,
        IReadOnlyDictionary<string, string> LoginParams,
        IReadOnlyList<SerializableCookie> Cookies);

    internal sealed record SerializableCookie(string Name, string Value, string Domain, string Path);
    internal sealed record OAuthConsumer(string ConsumerKey, string ConsumerSecret);
    internal sealed record ActivityFileDownload(string FileType, string Extension, string ContentType, byte[] Content);
}

internal sealed class GarminLoginAttemptResult
{
    private GarminLoginAttemptResult(bool requiresMfa, GarminPrivateApiClient.PendingMfaState? pendingMfaState, GarminConnectorAccount? authenticatedState, JsonObject? profile, JsonObject? settings)
    {
        RequiresMfa = requiresMfa;
        PendingMfaState = pendingMfaState;
        AuthenticatedState = authenticatedState;
        Profile = profile;
        Settings = settings;
    }

    public bool RequiresMfa { get; }
    public GarminPrivateApiClient.PendingMfaState? PendingMfaState { get; }
    public GarminConnectorAccount? AuthenticatedState { get; }
    public JsonObject? Profile { get; }
    public JsonObject? Settings { get; }

    public static GarminLoginAttemptResult NeedsMfa(GarminPrivateApiClient.PendingMfaState pendingMfaState) => new(true, pendingMfaState, null, null, null);
    public static GarminLoginAttemptResult Completed(GarminConnectorAccount authenticatedState, JsonObject? profile, JsonObject? settings) => new(false, null, authenticatedState, profile, settings);
}

internal static class OAuth1SignatureHelper
{
    public static string CreateAuthorizationHeader(
        string method,
        string baseUri,
        IDictionary<string, string> requestParameters,
        string consumerKey,
        string consumerSecret,
        string? token,
        string? tokenSecret)
    {
        var oauthParameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["oauth_consumer_key"] = consumerKey,
            ["oauth_nonce"] = Guid.NewGuid().ToString("N"),
            ["oauth_signature_method"] = "HMAC-SHA1",
            ["oauth_timestamp"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["oauth_version"] = "1.0"
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            oauthParameters["oauth_token"] = token!;
        }

        foreach (var parameter in requestParameters)
        {
            oauthParameters[parameter.Key] = parameter.Value;
        }

        var normalizedParameters = string.Join("&", oauthParameters
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .ThenBy(x => x.Value, StringComparer.Ordinal)
            .Select(x => $"{PercentEncode(x.Key)}={PercentEncode(x.Value)}"));

        var signatureBase = string.Join("&",
            method.ToUpperInvariant(),
            PercentEncode(baseUri),
            PercentEncode(normalizedParameters));
        var signingKey = $"{PercentEncode(consumerSecret)}&{PercentEncode(tokenSecret ?? string.Empty)}";

        using var hmac = new HMACSHA1(Encoding.ASCII.GetBytes(signingKey));
        var signature = Convert.ToBase64String(hmac.ComputeHash(Encoding.ASCII.GetBytes(signatureBase)));

        var headerParameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["oauth_consumer_key"] = consumerKey,
            ["oauth_nonce"] = oauthParameters["oauth_nonce"],
            ["oauth_signature"] = signature,
            ["oauth_signature_method"] = "HMAC-SHA1",
            ["oauth_timestamp"] = oauthParameters["oauth_timestamp"],
            ["oauth_version"] = "1.0"
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            headerParameters["oauth_token"] = token!;
        }

        return "OAuth " + string.Join(", ", headerParameters.Select(x => $"{PercentEncode(x.Key)}=\"{PercentEncode(x.Value)}\""));
    }

    private static string PercentEncode(string value)
    {
        return Uri.EscapeDataString(value)
            .Replace("+", "%20", StringComparison.Ordinal)
            .Replace("*", "%2A", StringComparison.Ordinal)
            .Replace("%7E", "~", StringComparison.Ordinal);
    }
}
